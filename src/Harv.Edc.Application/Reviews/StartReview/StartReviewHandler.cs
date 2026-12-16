using FluentValidation;
using Harv.Edc.Application.Abstractions;
using Harv.Edc.Application.Employees;
using Harv.Edc.BuildingBlocks.Requests;
using Harv.Edc.BuildingBlocks.Results;
using Harv.Edc.Contracts.Reviews;
using Harv.Edc.Domain.Approvals;
using Harv.Edc.Domain.Employees;
using Harv.Edc.Domain.Reviews;
using Harv.Edc.Domain.Specifications;

namespace Harv.Edc.Application.Reviews;

public sealed class StartReviewHandler(
    IRepository<Review> repositoryReviews,
    IRepository<ApprovalRoute> repositoryRoutes,
    IRepository<Employee> repositoryEmployees,
    IEnumerable<IReviewSubject> subjects,
    IUnitOfWork unitOfWork,
    IValidator<StartReviewInput> validator)
    : IRequestHandler<StartReviewInput, Result<ReviewResult>>
{
    public Task<Result<ReviewResult>> HandleAsync(
        StartReviewInput input,
        CancellationToken cancellationToken = default) =>
        ResultExceptionBoundary.ExecuteAsync<ReviewResult>(async () =>
        {
            if (await validator.ValidateErrorAsync(input, cancellationToken) is { } error)
                return error;

            var subject = subjects.Required(input.SubjectType);
            if (await subject.LoadAsync(input.SubjectId, cancellationToken) is not { } info)
                return Result<ReviewResult>.NotFound();
            if (input.ParentId is { } parentId && info.ParentId != parentId)
                return Result<ReviewResult>.NotFound();

            if (info.RouteId is not null || (info.ProjectId is { } projectId &&
                (await repositoryRoutes.FindAsync(
                    new ApprovalRoutesByScopeSpecification(ApprovalRouteScopeType.Project, projectId), cancellationToken)).Count != 0))
                return new Error.DomainRuleViolation("An approval route applies to this subject; start the approval workflow instead.");

            var actor = await EmployeeLookup.FindByUserAsync(repositoryEmployees, input.ActorUserId, cancellationToken);
            if (actor is null)
                return new Error.DomainRuleViolation("The current user is not linked to an employee.");

            var reviewerIds = input.ReviewerEmployeeIds.Distinct().ToArray();
            if (info.RestrictedReviewerId is { } restrictedId && reviewerIds.Contains(restrictedId))
                return new Error.DomainRuleViolation("The subject owner cannot review their own subject.");

            var employees = await EmployeeLookup.FindByIdsAsync(repositoryEmployees,
                reviewerIds.Append(actor.Id), cancellationToken);
            if (reviewerIds.Any(id => !employees.ContainsKey(id)))
                return Result<ReviewResult>.NotFound();

            var existing = await repositoryReviews.FindAsync(
                new ReviewsBySubjectSpecification(input.SubjectType, input.SubjectId), cancellationToken);
            if (existing.Any(review => review.Status == ReviewStatus.InProgress))
                return new Error.Conflict("The subject already has an active review.");

            await subject.OnReviewStartedAsync(input.SubjectId, actor.Id, cancellationToken);
            var review = new Review(input.SubjectType, input.SubjectId, reviewerIds, actor.Id, input.DueDate);
            await repositoryReviews.AddAsync(review, cancellationToken);
            await unitOfWork.SaveChangesAsync(cancellationToken);

            return Result<ReviewResult>.Ok(ReviewResultMapper.Map(review, employees));
        });
}
