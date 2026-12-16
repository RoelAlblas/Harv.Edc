using Harv.Edc.Domain.Common;

namespace Harv.Edc.Domain.Approvals;

public sealed class ApprovalRoute : AggregateRoot
{
    public ApprovalRouteScopeType ScopeType { get; private set; }
    public Guid ScopeId { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public List<ApprovalRouteStep> Steps { get; private set; } = new();

    private ApprovalRoute() { }

    public ApprovalRoute(ApprovalRouteScopeType scopeType, Guid scopeId, string name, IEnumerable<ApprovalStepDefinition> steps, Guid? actorEmployeeId = null)
    {
        if (scopeType != ApprovalRouteScopeType.Global && scopeId == Guid.Empty)
            throw new DomainException("An approval route scope is required.");

        ScopeType = scopeType;
        ScopeId = scopeId;
        Name = Required(name);
        Steps = BuildSteps(steps);
        RaiseDomainEvent(new ApprovalRouteCreated(Id, scopeType, scopeId, actorEmployeeId, Name));
    }

    public void Update(string name, IEnumerable<ApprovalStepDefinition> steps, Guid? actorEmployeeId = null)
    {
        var previous = (Name, StepCount: Steps.Count);
        Name = Required(name);
        Steps = BuildSteps(steps);
        if (previous != (Name, Steps.Count))
            RaiseDomainEvent(new ApprovalRouteUpdated(Id, actorEmployeeId, Name, previous.Name, Steps.Count, previous.StepCount));
    }

    public void MarkDeleted(Guid? actorEmployeeId = null) =>
        RaiseDomainEvent(new ApprovalRouteDeleted(Id, actorEmployeeId, Name));

    private List<ApprovalRouteStep> BuildSteps(IEnumerable<ApprovalStepDefinition> steps)
    {
        var definitions = (steps ?? []).ToList();
        if (definitions.Count == 0)
            throw new DomainException("An approval route requires at least one step.");

        return definitions
            .Select((definition, index) => new ApprovalRouteStep(Id, index + 1, definition))
            .ToList();
    }

    private static string Required(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new DomainException("An approval route name is required.");

        return value.Trim();
    }
}
