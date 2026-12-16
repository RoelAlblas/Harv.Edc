using System.Linq.Expressions;
using Harv.Edc.Domain.Compliance;

namespace Harv.Edc.Domain.Specifications;

public sealed class AuditRecordSearchSpecification(Guid? subjectId, Guid? actorEmployeeId) : Specification<AuditRecord>
{
    public override Expression<Func<AuditRecord, bool>> ToExpression() =>
        record => (subjectId == null || record.SubjectId == subjectId)
            && (actorEmployeeId == null || record.ActorEmployeeId == actorEmployeeId);
}
