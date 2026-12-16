using FluentValidation;
using Harv.Edc.Domain.Approvals;

namespace Harv.Edc.Application.Approvals;

public sealed class ApprovalStepDefinitionValidator : AbstractValidator<ApprovalStepDefinition>
{
    public ApprovalStepDefinitionValidator()
    {
        RuleFor(step => step.Name).NotEmpty();
        RuleFor(step => step.Assignees).NotEmpty();
        RuleForEach(step => step.Assignees).ChildRules(assignee =>
        {
            assignee.RuleFor(candidate => candidate.EmployeeId)
                .NotEmpty()
                .When(candidate => candidate.Kind == ApprovalAssigneeKind.Employee)
                .WithMessage("An employee assignee requires an employee.");
            assignee.RuleFor(candidate => candidate.EmployeeId)
                .Null()
                .When(candidate => candidate.Kind != ApprovalAssigneeKind.Employee)
                .WithMessage("A symbolic assignee cannot reference a specific employee.");
        });
        RuleFor(step => step.ReturnToStepOrder)
            .NotNull()
            .When(step => step.OnRejection == ApprovalRejectionAction.ReturnToStep)
            .WithMessage("'ReturnToStep' requires the order of an earlier step.");
    }
}
