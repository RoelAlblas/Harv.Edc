using FluentValidation;
using Harv.Edc.Application.Abstractions;
using Harv.Edc.Application.Approvals;
using Harv.Edc.Application.Employees;
using Harv.Edc.BuildingBlocks.Requests;
using Harv.Edc.BuildingBlocks.Results;
using Harv.Edc.Contracts.Reviews;
using Harv.Edc.Domain.Approvals;
using Harv.Edc.Domain.Compliance;
using Harv.Edc.Domain.Documents;
using Harv.Edc.Domain.Employees;
using Harv.Edc.Domain.Reviews;
using Harv.Edc.Domain.Specifications;

namespace Harv.Edc.Application.Reviews;

public sealed class SubmitReviewDecisionHandler(
    IRepository<ControlledDocument> repositoryDocuments,
    IRepository<Review> repositoryReviews,
    IRepository<ApprovalWorkflow> repositoryWorkflows,
    IRepository<Employee> repositoryEmployees,
    IUnitOfWork unitOfWork,
    IValidator<SubmitReviewDecisionInput> validator)
    : IRequestHandler<SubmitReviewDecisionInput, Result<ReviewResult>>
{
    public Task<Result<ReviewResult>> HandleAsync(
        SubmitReviewDecisionInput input,
        CancellationToken cancellationToken = default) =>
        ResultExceptionBoundary.ExecuteAsync<ReviewResult>(async () =>
        {
            if (await validator.ValidateErrorAsync(input, cancellationToken) is { } error)
                return error;

            if (await ReviewGraph.LoadAsync(repositoryDocuments, repositoryReviews, input.DocumentId, input.RevisionId, input.ReviewId, cancellationToken) is not { } graph)
                return Result<ReviewResult>.NotFound();

            var actor = await EmployeeLookup.FindByUserAsync(repositoryEmployees, input.ActorUserId, cancellationToken);
            if (actor is null)
                return new Error.DomainRuleViolation("The current user is not linked to an employee.");

            graph.Review.SubmitDecision(actor.Id, input.Decision);

            var workflowId = (await repositoryWorkflows.FindAsync(
                new ApprovalWorkflowByReviewSpecification(graph.Review.Id), cancellationToken)).FirstOrDefault()?.Id;
            var workflow = workflowId is { } id
                ? await repositoryWorkflows.GetByIdAsync(id, cancellationToken)
                : null;
            var step = workflow?.StepForReview(graph.Review.Id);
            var meaning = (step?.Kind ?? ApprovalStepKind.Review, input.Decision) switch
            {
                (ApprovalStepKind.Approval, ReviewDecision.Accepted) => SignatureMeaning.ApprovalAcceptance,
                (ApprovalStepKind.Approval, _) => SignatureMeaning.ApprovalRejection,
                (_, ReviewDecision.Accepted) => SignatureMeaning.ReviewAcceptance,
                _ => SignatureMeaning.ReviewRejection
            };
            graph.Revision.Sign(actor.Id, meaning);

            if (workflow is null || step is null)
            {
                if (graph.Review.Status == ReviewStatus.Completed)
                    graph.Revision.Approve(actor.Id);
                else if (graph.Review.Status == ReviewStatus.Rejected)
                    graph.Revision.Reject(actor.Id);
            }
            else if (input.Decision == ReviewDecision.Rejected)
            {
                switch (workflow.AdvanceOnReviewRejected(graph.Review.Id, actor.Id))
                {
                    case ApprovalAdvancement.ReturnedToDraft:
                        graph.Revision.Reject(actor.Id);
                        break;
                    case ApprovalAdvancement.Terminated:
                        graph.Revision.Cancel(input.Reason ?? $"Rejected during approval step '{step.Name}'.", actor.Id);
                        break;
                    case ApprovalAdvancement.Restarted:
                    case ApprovalAdvancement.ReturnedToStep:
                        await repositoryReviews.AddAsync(ApprovalWorkflowSteps.CreateReview(workflow), cancellationToken);
                        break;
                }
            }
            else
            {
                if (graph.Review.Status == ReviewStatus.InProgress && step.CompletionRule == ApprovalCompletionRule.Any)
                    graph.Review.Conclude(actor.Id);
                if (graph.Review.Status == ReviewStatus.Completed)
                {
                    switch (workflow.AdvanceOnReviewCompleted(graph.Review.Id, actor.Id))
                    {
                        case ApprovalAdvancement.NextStepStarted:
                            await repositoryReviews.AddAsync(ApprovalWorkflowSteps.CreateReview(workflow), cancellationToken);
                            break;
                        case ApprovalAdvancement.WorkflowCompleted:
                            graph.Revision.Approve(actor.Id);
                            break;
                    }
                }
            }

            await unitOfWork.SaveChangesAsync(cancellationToken);

            var employees = await EmployeeLookup.FindByIdsAsync(repositoryEmployees,
                ReviewResultMapper.EmployeeIds(graph.Review), cancellationToken);
            return Result<ReviewResult>.Ok(ReviewResultMapper.Map(graph.Review, employees));
        });
}
