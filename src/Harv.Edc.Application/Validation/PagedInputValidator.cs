using FluentValidation;
using Harv.Edc.Application.Abstractions;

namespace Harv.Edc.Application.Validation;

public class PagedInputValidator<TInput> : AbstractValidator<TInput> where TInput : IPagedInput
{
    public PagedInputValidator()
    {
        RuleFor(input => input.Page).GreaterThanOrEqualTo(1).WithMessage("Page must be at least 1.");
        RuleFor(input => input.PageSize).InclusiveBetween(1, PagingDefaults.MaxPageSize)
            .WithMessage($"Page size must be between 1 and {PagingDefaults.MaxPageSize}.");
    }
}
