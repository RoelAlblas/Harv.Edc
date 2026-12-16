using FluentValidation;
using Harv.Edc.Application.Abstractions;
using Harv.Edc.Application.Employees;
using Harv.Edc.Application.Reviews;
using Harv.Edc.BuildingBlocks.Requests;
using Harv.Edc.BuildingBlocks.Results;
using Harv.Edc.Contracts.Approvals;
using Harv.Edc.Domain.Approvals;
using Harv.Edc.Domain.Employees;
using Harv.Edc.Domain.Reviews;
using Harv.Edc.Domain.Specifications;

namespace Harv.Edc.Application.Approvals;

public sealed class StartApprovalWorkflowHandler(
    IRepository<ApprovalRoute> repositoryRoutes,
    IRepository<ApprovalWorkflow> repositoryWorkflows,
    IRepository<Review> repositoryReviews,
    IRepository<Employee> repositoryEmployees,
    IEnumerable<IApprovalSubject> subjects,
    IUnitOfWork unitOfWork,
    IValidator<StartApprovalWorkflowInput> validator)
    : IRequestHandler<StartApprovalWorkflowInput, Result<ApprovalWorkflowResult>>
{
    public Task<Result<ApprovalWorkflowResult>> HandleAsync(
        StartApprovalWorkflowInput input,
        CancellationToken cancellationToken = default) =>
        ResultExceptionBoundary.ExecuteAsync<ApprovalWorkflowResult>(async () =>
        {
            if (await validator.ValidateErrorAsync(input, cancellationToken) is { } error)
                return error;

            var actor = await EmployeeLookup.FindByUserAsync(repositoryEmployees, input.ActorUserId, cancellationToken);
            if (actor is null)
                return new Error.DomainRuleViolation("The current user is not linked to an employee.");

            var subject = subjects.FirstOrDefault(candidate => candidate.SubjectType == ApprovalSubjectType.Revision)
                ?? throw new InvalidOperationException("No approval subject is registered for revisions.");
            if (await subject.LoadAsync(input.RevisionId, cancellationToken) is not { } info || info.ParentId != input.DocumentId)
                return Result<ApprovalWorkflowResult>.NotFound();

            ApprovalRoute? route = null;
            IReadOnlyList<ApprovalStepDefinition> definitions;
            if (input.Steps is { Count: > 0 } customSteps)
            {
                definitions = customSteps;
                if (input.RouteId is { } providedRouteId)
                {
                    route = await repositoryRoutes.GetByIdAsync(providedRouteId, cancellationToken);
                    if (route is null)
                        return Result<ApprovalWorkflowResult>.NotFound();
                }
            }
            else
            {
                var routeId = input.RouteId ?? info.RouteId;
                route = routeId is { } id ? await repositoryRoutes.GetByIdAsync(id, cancellationToken) : null;
                if (route is null)
                    return new Error.DomainRuleViolation("The document has no approval route assigned and no custom steps were provided.");
                definitions = route.Steps
                    .OrderBy(step => step.Order)
                    .Select(step => new ApprovalStepDefinition(
                        step.Name,
                        step.Kind,
                        step.CompletionRule,
                        step.OnRejection,
                        step.ReturnToStepOrder,
                        step.Assignees.Select(assignee => new ApprovalAssigneeDefinition(assignee.Kind, assignee.EmployeeId)).ToArray()))
                    .ToArray();
            }

            if (route is not null && (route.ScopeType != ApprovalRouteScopeType.Project || route.ScopeId != info.ProjectId))
                return new Error.DomainRuleViolation("The approval route does not belong to the document's project.");

            var existingWorkflows = await repositoryWorkflows.FindAsync(
                new ApprovalWorkflowsBySubjectSpecification(ApprovalSubjectType.Revision, input.RevisionId), cancellationToken);
            if (existingWorkflows.Any(workflow => workflow.Status == ApprovalWorkflowStatus.InProgress))
                return new Error.Conflict("The revision already has an active approval workflow.");

            var existingReviews = await repositoryReviews.FindAsync(new ReviewsByRevisionSpecification(input.RevisionId), cancellationToken);
            if (existingReviews.Any(review => review.Status == ReviewStatus.InProgress))
                return new Error.Conflict("The revision already has an active review.");

            var resolved = new List<ResolvedApprovalStep>();
            foreach (var definition in definitions)
            {
                var employeeIds = new List<Guid>();
                foreach (var assignee in definition.Assignees)
                {
                    var employeeId = assignee.Kind == ApprovalAssigneeKind.Employee
                        ? assignee.EmployeeId
                        : await subject.ResolveAssigneeAsync(assignee.Kind, info, actor.Id, cancellationToken);
                    if (employeeId is null || employeeId == Guid.Empty)
                        return new Error.DomainRuleViolation($"Step '{definition.Name}' contains an assignee that cannot be resolved.");
                    employeeIds.Add(employeeId.Value);
                }

                var distinctIds = employeeIds.Distinct().ToArray();
                if (definition.Kind == ApprovalStepKind.Review &&
                    info.RestrictedReviewerId is { } restrictedId && distinctIds.Contains(restrictedId))
                    return new Error.DomainRuleViolation("The document owner cannot review their own document.");

                resolved.Add(new ResolvedApprovalStep(
                    definition.Name, definition.Kind, definition.CompletionRule, definition.OnRejection, definition.ReturnToStepOrder, distinctIds));
            }

            var employees = await EmployeeLookup.FindByIdsAsync(repositoryEmployees,
                resolved.SelectMany(step => step.AssigneeEmployeeIds).Append(actor.Id), cancellationToken);
            if (resolved.SelectMany(step => step.AssigneeEmployeeIds).Any(id => !employees.ContainsKey(id)))
                return Result<ApprovalWorkflowResult>.NotFound();

            await subject.BeginAsync(input.RevisionId, actor.Id, cancellationToken);
            var workflow = new ApprovalWorkflow(ApprovalSubjectType.Revision, input.RevisionId, route?.Id, resolved, actor.Id);
            await repositoryWorkflows.AddAsync(workflow, cancellationToken);
            var review = ApprovalWorkflowSteps.CreateReview(workflow, input.DueDate);
            await repositoryReviews.AddAsync(review, cancellationToken);
            await unitOfWork.SaveChangesAsync(cancellationToken);

            return Result<ApprovalWorkflowResult>.Ok(ApprovalWorkflowResultMapper.Map(workflow, employees, route?.Name));
        });
}
