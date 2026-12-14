using System.Linq.Expressions;
using Harv.Edc.Domain.Projects;

namespace Harv.Edc.Domain.Specifications;

public sealed class ProjectsByOwnerSpecification(Guid ownerId) : Specification<Project>
{
    public override Expression<Func<Project, bool>> ToExpression() =>
        project => project.OwnerId == ownerId;
}
