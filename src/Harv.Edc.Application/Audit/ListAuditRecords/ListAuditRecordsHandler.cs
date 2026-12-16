using Harv.Edc.Application.Abstractions;
using Harv.Edc.Application.Employees;
using Harv.Edc.BuildingBlocks.Requests;
using Harv.Edc.BuildingBlocks.Results;
using Harv.Edc.Contracts.Audit;
using Harv.Edc.Domain.Authorization;
using Harv.Edc.Domain.Compliance;
using Harv.Edc.Domain.Documents;
using Harv.Edc.Domain.Employees;
using Harv.Edc.Domain.Projects;
using Harv.Edc.Domain.Reviews;
using Harv.Edc.Domain.Specifications;
using Harv.Edc.Domain.Users;

namespace Harv.Edc.Application.Audit;

public sealed class ListAuditRecordsHandler(
    IRepository<AuditRecord> repositoryAuditRecords,
    IRepository<Employee> repositoryEmployees,
    IRepository<ControlledDocument> repositoryDocuments,
    IRepository<Revision> repositoryRevisions,
    IRepository<Project> repositoryProjects,
    IRepository<Review> repositoryReviews,
    IRepository<User> repositoryUsers,
    IRepository<Role> repositoryRoles,
    IRepository<Permission> repositoryPermissions)
    : IRequestHandler<ListAuditRecordsInput, Result<ListAuditRecordsResult>>
{
    public async Task<Result<ListAuditRecordsResult>> HandleAsync(
        ListAuditRecordsInput input,
        CancellationToken cancellationToken = default)
    {
        var records = (await repositoryAuditRecords.FindAsync(
                new AuditRecordSearchSpecification(input.SubjectId, input.ActorEmployeeId), cancellationToken))
            .OrderByDescending(record => record.OccurredAt)
            .ToArray();
        var subjectIds = records.Select(record => record.SubjectId).OfType<Guid>().ToHashSet();

        var employees = await EmployeeLookup.FindByIdsAsync(repositoryEmployees,
            subjectIds.Concat(records.Select(record => record.ActorEmployeeId).OfType<Guid>()), cancellationToken);
        var reviews = await repositoryReviews.FindAsync(new AuditSubjectReviewsSpecification(subjectIds), cancellationToken);
        var revisions = await repositoryRevisions.FindAsync(new EntitiesByIdsSpecification<Revision>(
            subjectIds.Concat(reviews.Where(review => review.SubjectType == Domain.Common.SubjectType.Revision)
                .Select(review => review.SubjectId)).ToArray()), cancellationToken);
        var revisionNames = revisions.ToDictionary(
            revision => revision.Id,
            revision => revision.RevisionNumber);
        var documents = await repositoryDocuments.FindAsync(new EntitiesByIdsSpecification<ControlledDocument>(
            subjectIds.Concat(revisions.Select(revision => revision.ControlledDocumentId)).ToArray()), cancellationToken);
        foreach (var document in documents)
            foreach (var revision in document.Revisions)
                if (revisionNames.TryGetValue(revision.Id, out var number))
                    revisionNames[revision.Id] = $"{document.DocumentNumber} - {number}";
        var projects = await repositoryProjects.FindAsync(new EntitiesByIdsSpecification<Project>(subjectIds), cancellationToken);
        var users = await repositoryUsers.FindAsync(new EntitiesByIdsSpecification<User>(subjectIds), cancellationToken);
        var roles = await repositoryRoles.FindAsync(new EntitiesByIdsSpecification<Role>(subjectIds), cancellationToken);
        var permissions = await repositoryPermissions.FindAsync(new EntitiesByIdsSpecification<Permission>(subjectIds), cancellationToken);

        var subjects = new Dictionary<Guid, (string Type, string Name)>();
        foreach (var document in documents)
            subjects[document.Id] = ("Document", $"{document.DocumentNumber} - {document.Title}");
        foreach (var revision in revisions)
            subjects[revision.Id] = ("Revision", revisionNames[revision.Id]);
        foreach (var project in projects)
            subjects[project.Id] = ("Project", $"{project.ProjectNumber} - {project.Name}");
        foreach (var review in reviews)
        {
            var name = revisionNames.GetValueOrDefault(review.SubjectId) ?? "Review";
            subjects[review.Id] = ("Review", name);
            foreach (var comment in review.Comments)
                subjects[comment.Id] = ("Comment", name);
        }
        foreach (var user in users)
            subjects[user.Id] = ("User", user.DisplayName);
        foreach (var employee in employees.Values)
            subjects[employee.Id] = ("Employee", employee.Name);
        foreach (var role in roles)
            subjects[role.Id] = ("Role", role.Name);
        foreach (var permission in permissions)
            subjects[permission.Id] = ("Permission", permission.Key);

        var items = records
            .Select(record =>
            {
                var subject = record.SubjectId is { } subjectId && subjects.TryGetValue(subjectId, out var found) ? found : default;
                return new AuditRecordResult(
                    record.Id,
                    record.EventType,
                    record.SubjectId,
                    subject.Type,
                    subject.Name,
                    record.ActorEmployeeId,
                    record.ActorEmployeeId is { } actorId && employees.TryGetValue(actorId, out var actor) ? actor.Name : null,
                    record.OccurredAt,
                    record.Payload);
            })
            .ToArray();
        return Result<ListAuditRecordsResult>.Ok(new ListAuditRecordsResult(items));
    }
}
