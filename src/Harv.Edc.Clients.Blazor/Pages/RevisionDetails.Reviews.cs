using Harv.Edc.Clients.Blazor.Approvals;
using Harv.Edc.Contracts.Approvals;
using Harv.Edc.Contracts.Reviews;

namespace Harv.Edc.Clients.Blazor.Pages;

public partial class RevisionDetails
{
    private async Task LoadReviewsAsync()
    {
        if (_revision is null) return;
        _reviewsError = null;
        try
        {
            _reviews = await ReviewsClient.ListAsync(_revision.DocumentId, _revision.Id);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            _reviews = null;
            _reviewsError = "ReviewLoadFailed";
        }
    }

    private async Task LoadWorkflowsAsync()
    {
        if (_revision is null) return;
        _workflowsError = null;
        try
        {
            _workflows = await ApprovalsClient.ListWorkflowsAsync(_revision.DocumentId, _revision.Id);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            _workflows = null;
            _workflowsError = "WorkflowLoadFailed";
        }
    }

    private async Task BeginStartWorkflowAsync()
    {
        _startingWorkflow = true;
        _workflowRouteId = null;
        _workflowDueDate = null;
        _formError = null;
        await LoadWorkflowRoutesAsync();
    }

    private async Task LoadWorkflowRoutesAsync()
    {
        if (_revision is null) return;
        _workflowRoutesError = null;
        try
        {
            var document = await DocumentsClient.GetAsync(_revision.DocumentId);
            _workflowRoutes = await ApprovalsClient.ListRoutesAsync(document.ProjectId);
            _workflowRouteId = document.ApprovalRouteId is { } routeId && _workflowRoutes.Any(route => route.Id == routeId) ? routeId : null;
            _hasRouteOption = document.ApprovalRouteId is not null || _workflowRoutes.Count > 0;
            _routeOptionsLoaded = true;
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            _workflowRoutes = [];
            _workflowRoutesError = "ApprovalRouteLoadFailed";
        }
    }

    private Task StartWorkflowAsync()
    {
        if (_revision is null || _workflowRouteId is null)
        {
            _formError = "RouteRequired";
            return Task.CompletedTask;
        }
        return RunBusyAsync(async () =>
        {
            await ApprovalsClient.StartWorkflowAsync(_revision.DocumentId, _revision.Id,
                new StartWorkflowRequest(_workflowRouteId, DueDate: _workflowDueDate is { } due ? new DateTimeOffset(due) : null));
            _startingWorkflow = false;
        }, error => _formError = error, "WorkflowStartFailed");
    }

    private async Task BeginStartReviewAsync()
    {
        _startingReview = true;
        _selectedReviewerIds = [];
        _reviewDueDate = null;
        _formError = null;
        await LoadEmployeesAsync();
    }

    private Task StartReviewAsync()
    {
        var reviewerIds = _selectedReviewerIds.ToList();
        if (reviewerIds.Count == 0 || _revision is null)
        {
            _formError = "ReviewersRequired";
            return Task.CompletedTask;
        }
        return RunActionAsync(async () =>
        {
            await ReviewsClient.StartAsync(_revision.DocumentId, _revision.Id, reviewerIds,
                _reviewDueDate is { } due ? new DateTimeOffset(due) : null);
            _startingReview = false;
        });
    }

    private void ReplyTo(ReviewCommentResult comment) => _commentParent = comment;

    private Task SubmitDecisionAsync(ReviewResult review, string decision)
    {
        _signDecision = false;
        return RunActionAsync(() => ReviewsClient.SubmitDecisionAsync(_revision!.DocumentId, review.SubjectId, review.Id, decision));
    }

    private Task AddCommentAsync(ReviewResult review)
    {
        var text = _commentText;
        var anchor = string.IsNullOrWhiteSpace(_commentAnchor) ? null : _commentAnchor;
        var parentId = _commentParent?.Id;
        return RunActionAsync(async () =>
        {
            await ReviewsClient.AddCommentAsync(_revision!.DocumentId, review.SubjectId, review.Id, text!, anchor, parentId);
            _commentText = null;
            _commentAnchor = null;
            _commentParent = null;
        });
    }

    private Task CloseCommentAsync(ReviewResult review, ReviewCommentResult comment) =>
        RunActionAsync(() => ReviewsClient.CloseCommentAsync(_revision!.DocumentId, review.SubjectId, review.Id, comment.Id, _closeStatuses[comment.Id].Value));

    private Task RunActionAsync(Func<Task> action) =>
        RunBusyAsync(action, error => _reviewsActionError = error, "ReviewActionFailed");

    private bool CanDecide(ReviewResult review) =>
        _canManageReviews && _myEmployeeId is { } me && review.Status == "InProgress"
            && review.Reviewers.Any(reviewer => reviewer.EmployeeId == me && reviewer.Decision == "Pending");

    private bool CanComment(ReviewResult review) =>
        _canManageReviews && _myEmployeeId is { } me && review.Status == "InProgress"
            && (_revision?.DocumentOwnerId == me || review.Reviewers.Any(reviewer => reviewer.EmployeeId == me));

    private bool CanCloseComment(ReviewResult review, ReviewCommentResult comment) =>
        _canManageReviews && _myEmployeeId is { } me && review.Status == "InProgress" && comment.Status == "Open"
            && (_revision?.DocumentOwnerId == me || comment.AuthorId == me);
}
