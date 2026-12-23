using Harv.Edc.Domain.Approvals;
using Harv.Edc.Domain.Common;

namespace Harv.Edc.Domain.Tests;

public sealed class ApprovalRouteTests
{
    private static readonly Guid ProjectId = Guid.NewGuid();
    private static readonly Guid EmployeeOne = Guid.NewGuid();
    private static readonly Guid EmployeeTwo = Guid.NewGuid();

    private static ApprovalAssigneeDefinition Employee(Guid id) => new(ApprovalAssigneeKind.Employee, id);

    private static ApprovalStepDefinition Step(
        string name = "QA review",
        ApprovalRejectionAction onRejection = ApprovalRejectionAction.ReturnForRevision,
        int? returnToStepOrder = null,
        params ApprovalAssigneeDefinition[] assignees) =>
        new(name, ApprovalStepKind.Review, ApprovalCompletionRule.All, onRejection, returnToStepOrder,
            assignees.Length > 0 ? assignees : [Employee(EmployeeOne)]);

    private static ApprovalRoute NewRoute(params ApprovalStepDefinition[] steps) =>
        new(ApprovalRouteScopeType.Project, ProjectId, "Standard route", steps);

    [Fact]
    public void Constructor_RequiresScope()
    {
        Assert.Throws<DomainException>(() =>
            new ApprovalRoute(ApprovalRouteScopeType.Project, Guid.Empty, "Route", [Step()]));
    }

    [Fact]
    public void Constructor_RequiresName() =>
        Assert.Throws<DomainException>(() =>
            new ApprovalRoute(ApprovalRouteScopeType.Project, ProjectId, " ", [Step()]));

    [Fact]
    public void Update_RequiresName() =>
        Assert.Throws<DomainException>(() => NewRoute(Step()).Update(" ", [Step()]));

    [Fact]
    public void Constructor_RequiresAtLeastOneStep() =>
        Assert.Throws<DomainException>(() =>
            new ApprovalRoute(ApprovalRouteScopeType.Project, ProjectId, "Route", []));

    [Fact]
    public void Constructor_OrdersStepsAndRaisesCreated()
    {
        var route = NewRoute(Step("First"), Step("Second"), Step("Third"));

        Assert.Equal(3, route.Steps.Count);
        Assert.Equal([1, 2, 3], route.Steps.Select(step => step.Order));
        var created = Assert.IsType<ApprovalRouteCreated>(Assert.Single(route.DomainEvents));
        Assert.Equal(ApprovalRouteScopeType.Project, created.ScopeType);
        Assert.Equal(ProjectId, created.ScopeId);
    }

    [Fact]
    public void Step_RequiresAssignee() =>
        Assert.Throws<DomainException>(() => new ApprovalRoute(ApprovalRouteScopeType.Project, ProjectId, "Route",
            [new ApprovalStepDefinition("Step", ApprovalStepKind.Review, ApprovalCompletionRule.All, ApprovalRejectionAction.ReturnForRevision, null, [])]));

    [Fact]
    public void Step_RequiresEmployeeForEmployeeAssignee() =>
        Assert.Throws<DomainException>(() => new ApprovalRoute(ApprovalRouteScopeType.Project, ProjectId, "Route",
            [Step(assignees: [new ApprovalAssigneeDefinition(ApprovalAssigneeKind.Employee, null)])]));

    [Fact]
    public void Step_RejectsSymbolicAssigneeWithEmployee() =>
        Assert.Throws<DomainException>(() => new ApprovalRoute(ApprovalRouteScopeType.Project, ProjectId, "Route",
            [Step(assignees: [new ApprovalAssigneeDefinition(ApprovalAssigneeKind.Initiator, EmployeeOne)])]));

    [Fact]
    public void Step_RejectsDuplicateAssignees() =>
        Assert.Throws<DomainException>(() => new ApprovalRoute(ApprovalRouteScopeType.Project, ProjectId, "Route",
            [Step(assignees: [Employee(EmployeeOne), Employee(EmployeeOne)])]));

    [Fact]
    public void Step_AcceptsDuplicateEmployeeAcrossSymbolicAndConcrete() =>
        Assert.Equal(2, NewRoute(Step(assignees: [Employee(EmployeeOne), new ApprovalAssigneeDefinition(ApprovalAssigneeKind.Initiator)])).Steps[0].Assignees.Count);

    [Fact]
    public void Step_ReturnToStepRequiresEarlierOrder()
    {
        Assert.Throws<DomainException>(() => NewRoute(
            Step("First"),
            Step("Second", ApprovalRejectionAction.ReturnToStep, null)));

        Assert.Throws<DomainException>(() => NewRoute(
            Step("First"),
            Step("Second", ApprovalRejectionAction.ReturnToStep, 2)));

        var route = NewRoute(Step("First"), Step("Second", ApprovalRejectionAction.ReturnToStep, 1));
        Assert.Equal(1, route.Steps[1].ReturnToStepOrder);
    }

    [Fact]
    public void Update_ReplacesStepsAndRaisesUpdated()
    {
        var route = NewRoute(Step("First"));

        route.Update("Renamed", [Step("Only")], actorEmployeeId: EmployeeTwo);

        Assert.Equal("Renamed", route.Name);
        Assert.Single(route.Steps);
        var updated = Assert.IsType<ApprovalRouteUpdated>(
            Assert.Single(route.DomainEvents, e => e is ApprovalRouteUpdated));
        Assert.Equal("Standard route", updated.PreviousName);
        Assert.Equal(EmployeeTwo, updated.ActorEmployeeId);
    }

    [Fact]
    public void Update_WithoutChanges_RaisesNoEvent()
    {
        var route = NewRoute(Step("First"));

        route.Update("Standard route", [Step("Other")]);

        Assert.DoesNotContain(route.DomainEvents, e => e is ApprovalRouteUpdated);
    }

    [Fact]
    public void MarkDeleted_RaisesDeleted()
    {
        var route = NewRoute(Step());

        route.MarkDeleted(EmployeeTwo);

        Assert.IsType<ApprovalRouteDeleted>(Assert.Single(route.DomainEvents, e => e is ApprovalRouteDeleted));
    }
}
