using Harv.Edc.Clients.Blazor.Audit;
using Harv.Edc.Clients.Blazor.Components;
using Harv.Edc.Clients.Blazor.Employees;
using Harv.Edc.Clients.Blazor.Revisions;
using Harv.Edc.Contracts.Approvals;
using Harv.Edc.Contracts.Distributions;
using Harv.Edc.Contracts.Reviews;
using Microsoft.AspNetCore.Components;
using MudBlazor;

namespace Harv.Edc.Clients.Blazor.Pages;

public partial class RevisionDetails : ComponentBase, IDisposable
{
    [Parameter] public Guid Id { get; set; }

    private sealed class CloseStatus
    {
        public string Value = "Closed";
    }

    private RevisionListRow? _revision;
    private List<RelationsMenu.RelationDefinition> _relations = [];
    private IReadOnlyList<ReviewResult>? _reviews;
    private IReadOnlyList<ApprovalWorkflowResult>? _workflows;
    private IReadOnlyList<ApprovalRouteResult> _workflowRoutes = [];
    private Guid? _workflowRouteId;
    private DateTime? _workflowDueDate;
    private bool _startingWorkflow, _routeOptionsLoaded, _hasRouteOption;
    private string? _workflowsError, _workflowRoutesError;
    private string? _error;
    private bool _loading = true;
    private bool _disposed;
    private bool _busy;
    private bool _canViewReviews;
    private bool _canManageReviews;
    private bool _canViewDistributions;
    private bool _canCreateDistributions;
    private bool _documentWithdrawn;
    private Guid? _myEmployeeId;
    private bool _startingReview;
    private bool _distributing;
    private IReadOnlyList<EmployeeRow> _employees = [];
    private IReadOnlyCollection<Guid> _selectedReviewerIds = [];
    private IReadOnlyCollection<Guid> _selectedRecipientIds = [];
    private string? _distributionNote;
    private IReadOnlyList<DistributionResult>? _distributions;
    private string? _distributionsError;
    private string? _distributionsActionError;
    private string? _pendingTransition;
    private string? _transitionReason;
    private DateTime? _effectiveDate;
    private readonly Dictionary<Guid, CloseStatus> _closeStatuses = new();
    private string? _reviewsError;
    private string? _reviewsActionError;
    private string? _employeesError;
    private string? _formError;
    private string? _lifecycleError;
    private string? _commentText, _commentAnchor;
    private ReviewCommentResult? _commentParent;
    private DateTime? _reviewDueDate;
    private bool _signRelease;
    private bool _signDecision;
    private readonly HashSet<Guid> _signedReceipts = [];

    protected override void OnInitialized() => Language.Changed += OnLanguageChanged;

    protected override async Task OnParametersSetAsync()
    {
        if (Session.IsAuthenticated && Session.HasPermission("documents.view")) await LoadAsync();
    }

    private void OnLanguageChanged() => _ = InvokeAsync(() => { if (!_disposed) StateHasChanged(); });

    public void Dispose()
    {
        _disposed = true;
        Language.Changed -= OnLanguageChanged;
    }

    private async Task LoadAsync()
    {
        _loading = true;
        _error = null;
        try
        {
            _revision = await Client.GetAsync(Id);
            _canViewReviews = Session.HasPermission("reviews.view");
            _canManageReviews = Session.HasPermission("reviews.manage");
            _canViewDistributions = Session.HasPermission("distributions.view");
            _canCreateDistributions = Session.HasPermission("distributions.create");
            if (_canViewReviews || _canManageReviews || _canViewDistributions || _canCreateDistributions)
            {
                try { _myEmployeeId = (await UsersClient.GetMeAsync()).EmployeeId; }
                catch (Exception exception) when (exception is not OperationCanceledException) { _myEmployeeId = null; }
            }
            if (_canViewReviews || _canManageReviews)
            {
                await LoadReviewsAsync();
                await LoadWorkflowsAsync();
            }
            _routeOptionsLoaded = false;
            _hasRouteOption = false;
            if (_canManageReviews && IsDraftLike)
            {
                await LoadWorkflowRoutesAsync();
            }
            _documentWithdrawn = false;
            if (_canCreateDistributions && _revision.Status == "Released")
            {
                try { _documentWithdrawn = (await DocumentsClient.GetAsync(_revision.DocumentId)).Status == "Withdrawn"; }
                catch (Exception exception) when (exception is not OperationCanceledException) { }
            }
            if (_canViewDistributions)
            {
                await LoadDistributionsAsync();
            }
            _startingReview = false;
            _startingWorkflow = false;
            _distributing = false;
            _pendingTransition = null;
            _reviewsActionError = null;
            _relations = [];
            if (Session.IsAdministrator)
            {
                try
                {
                    var auditRows = await AuditClient.ListAsync(Id);
                    _relations.Add(new RelationsMenu.RelationDefinition
                    {
                        Label = Language["Audit"],
                        Icon = Icons.Material.Filled.FactCheck,
                        Count = auditRows.Count,
                        Items = auditRows.Cast<object>().ToList(),
                        Columns =
                        [
                            new() { Title = Language["OccurredAt"], Value = item => ((AuditRow)item).OccurredAt.LocalDateTime.ToString("g") },
                            new() { Title = Language["EventType"], Value = item => ((AuditRow)item).EventType },
                            new() { Title = Language["InitiatedBy"], Value = item => ((AuditRow)item).ActorName ?? "—" },
                            new() { Title = Language["Payload"], Value = item =>
                            {
                                var payload = ((AuditRow)item).Payload ?? "";
                                return payload.Length > 90 ? payload.Substring(0, 90) + "…" : payload;
                            } }
                        ]
                    });
                }
                catch (Exception exception) when (exception is not OperationCanceledException) { }
            }
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            _revision = null;
            _error = ApiErrors.IsNotFound(exception) ? "NotFound" : "RevisionLoadFailed";
        }
        finally
        {
            _loading = false;
        }
    }

    private async Task LoadEmployeesAsync()
    {
        _employeesError = null;
        try
        {
            _employees = (await EmployeesClient.LookupAsync()).ToList();
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            _employees = [];
            _employeesError = "EmployeeLoadFailed";
        }
    }

    /// <summary>
    /// Shared busy-guard for mutation actions: sets the busy flag, clears and (re)assigns the section
    /// error, reloads the page on success and surfaces the API problem detail when one is available.
    /// </summary>
    private async Task RunBusyAsync(Func<Task> action, Action<string?> assignError, string errorKey)
    {
        _busy = true;
        assignError(null);
        try
        {
            await action();
            await LoadAsync();
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            assignError(ApiErrors.DetailOr(exception, errorKey));
        }
        finally
        {
            _busy = false;
        }
    }

    private void BeginTransition(string transition)
    {
        _pendingTransition = transition;
        _transitionReason = null;
        _effectiveDate = null;
        _signRelease = false;
        _lifecycleError = null;
    }

    private Task ConfirmTransitionAsync()
    {
        if (_pendingTransition is null || string.IsNullOrWhiteSpace(_transitionReason)) return Task.CompletedTask;
        return RunBusyAsync(async () =>
        {
            DateTimeOffset? effectiveDate = _pendingTransition == "release" && _effectiveDate is { } date
                ? new DateTimeOffset(DateOnly.FromDateTime(date), TimeOnly.MinValue, TimeSpan.Zero)
                : null;
            await Client.TransitionAsync(Id, _pendingTransition, _transitionReason, effectiveDate);
            _pendingTransition = null;
            _transitionReason = null;
            _effectiveDate = null;
            _signRelease = false;
        }, error => _lifecycleError = error, "RevisionActionFailed");
    }

    private string EmployeeLabel(Guid id) =>
        _employees.FirstOrDefault(employee => employee.Id == id) is { } employee
            ? $"{employee.Name} ({employee.EmployeeNumber})"
            : id.ToString();

    private string RouteLabel(Guid? id) =>
        _workflowRoutes.FirstOrDefault(route => route.Id == id) is { } route
            ? $"{route.Name} ({route.Steps.Count} {Language["Steps"]})"
            : id?.ToString() ?? string.Empty;

    private bool IsDraftLike => _revision?.Status is "Draft" or "Rejected";

    private CloseStatus GetCloseStatus(Guid commentId) =>
        _closeStatuses.TryGetValue(commentId, out var status) ? status : _closeStatuses[commentId] = new CloseStatus();

    private static Color StatusColor(string status) => status switch
    {
        "InReview" or "InProgress" => Color.Info,
        "Approved" or "Accepted" or "Completed" => Color.Success,
        "Released" => Color.Primary,
        "Rejected" => Color.Error,
        "Obsolete" or "Archived" => Color.Dark,
        _ => Color.Default
    };
}
