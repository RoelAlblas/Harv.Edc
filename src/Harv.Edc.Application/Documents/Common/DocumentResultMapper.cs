using Harv.Edc.Contracts.Documents;
using Harv.Edc.Domain.Documents;
using Harv.Edc.Domain.Employees;
using Harv.Edc.Domain.Projects;

namespace Harv.Edc.Application.Documents;

internal static class DocumentResultMapper
{
    public static DocumentResult Map(ControlledDocument document, Project? project, Employee? owner, IReadOnlyDictionary<Guid, Employee> employees) =>
        new(
            document.Id,
            document.DocumentNumber,
            document.Title,
            document.Classification,
            document.Origin,
            document.ProjectId,
            project?.ProjectNumber ?? document.Project?.ProjectNumber ?? string.Empty,
            project?.Name ?? document.Project?.Name ?? string.Empty,
            document.Revisions.Count,
            document.OwnerId,
            owner?.Name,
            owner?.UserId,
            document.Revisions
                .Select(revision => new RevisionItem(revision.Id, revision.RevisionNumber, revision.Status.ToString(), revision.CreatedDate, revision.ReleasedDate,
                    revision.OwnerId,
                    revision.OwnerId is { } revisionOwnerId && employees.TryGetValue(revisionOwnerId, out var revisionOwner) ? revisionOwner.Name : null))
                .ToArray(),
            document.Status.ToString(),
            document.NextReviewDate,
            document.RetentionDays,
            document.ApprovalRouteId);

    public static IEnumerable<Guid> EmployeeIds(ControlledDocument document) =>
        document.Revisions.Select(revision => revision.OwnerId)
            .Append(document.OwnerId)
            .OfType<Guid>();
}
