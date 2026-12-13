using System.Linq.Expressions;
using Harv.Edc.Domain.Specifications;

namespace Harv.Edc.Domain.Projects;

public sealed class ProjectNumberSpecification(string projectNumber) : Specification<Project>
{
    public override Expression<Func<Project, bool>> ToExpression() =>
        project => project.ProjectNumber == projectNumber;
}
