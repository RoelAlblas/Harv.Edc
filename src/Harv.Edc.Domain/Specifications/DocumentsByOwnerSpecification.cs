using System.Linq.Expressions;
using Harv.Edc.Domain.Documents;

namespace Harv.Edc.Domain.Specifications;

public sealed class DocumentsByOwnerSpecification(Guid ownerId) : Specification<ControlledDocument>
{
    public override Expression<Func<ControlledDocument, bool>> ToExpression() =>
        document => document.OwnerId == ownerId;
}
