using Harv.Edc.Domain.Documents;
using System.Linq.Expressions;

namespace Harv.Edc.Domain.Specifications;

public sealed class DocumentByProjectSpecification : Specification<ControlledDocument>
{
    private readonly Guid _projectId;

    public DocumentByProjectSpecification(Guid projectId)
    {
        _projectId = projectId;
    }

    public override Expression<Func<ControlledDocument, bool>> ToExpression()
    {
        return document => document.ProjectId == _projectId;
    }
}
