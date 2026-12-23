using System.Linq.Expressions;
using Harv.Edc.Domain.Specifications;

namespace Harv.Edc.Domain.Documents;

public sealed class DocumentsSearchSpecification(string term) : Specification<ControlledDocument>
{
    public override Expression<Func<ControlledDocument, bool>> ToExpression() =>
        document => document.DocumentNumber.Contains(term) || document.Title.Contains(term);
}
