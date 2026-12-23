using Harv.Edc.Domain.Common;

namespace Harv.Edc.Domain.Approvals;

public sealed class ApprovalRouteStep : Entity
{
    private readonly List<ApprovalRouteAssignee> _assignees = new();

    public Guid RouteId { get; private set; }
    public int Order { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public ApprovalStepKind Kind { get; private set; }
    public ApprovalCompletionRule CompletionRule { get; private set; }
    public ApprovalRejectionAction OnRejection { get; private set; }
    public int? ReturnToStepOrder { get; private set; }
    public IReadOnlyCollection<ApprovalRouteAssignee> Assignees => _assignees;

    private ApprovalRouteStep() { }

    internal ApprovalRouteStep(Guid routeId, int order, ApprovalStepDefinition definition)
    {
        if (string.IsNullOrWhiteSpace(definition.Name))
            throw new DomainException("An approval step name is required.");
        if (definition.OnRejection == ApprovalRejectionAction.ReturnToStep &&
            (definition.ReturnToStepOrder is null || definition.ReturnToStepOrder < 1 || definition.ReturnToStepOrder >= order))
            throw new DomainException("'ReturnToStep' requires the order of an earlier step.");

        RouteId = routeId;
        Order = order;
        Name = definition.Name.Trim();
        Kind = definition.Kind;
        CompletionRule = definition.CompletionRule;
        OnRejection = definition.OnRejection;
        ReturnToStepOrder = definition.OnRejection == ApprovalRejectionAction.ReturnToStep
            ? definition.ReturnToStepOrder
            : null;
        _assignees.AddRange((definition.Assignees ?? []).Select(assignee => new ApprovalRouteAssignee(Id, assignee)));

        if (Assignees.Count == 0)
            throw new DomainException("Each approval step requires at least one assignee.");
        if (Assignees.Select(assignee => (assignee.Kind, assignee.EmployeeId)).Distinct().Count() != Assignees.Count)
            throw new DomainException("An approval step cannot contain duplicate assignees.");
    }
}
