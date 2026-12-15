using Harv.Edc.Application.Abstractions;
using Harv.Edc.BuildingBlocks.Requests;
using Harv.Edc.BuildingBlocks.Results;
using Harv.Edc.Contracts.Audit;
using Harv.Edc.Domain.Compliance;
using Harv.Edc.Domain.Documents;
using Harv.Edc.Domain.Employees;
using Harv.Edc.Domain.Projects;
using Harv.Edc.Domain.Reviews;

namespace Harv.Edc.Application.Audit;

public sealed class ListAuditRecordsHandler(
    IRepository<AuditRecord> repositoryAuditRecords,
    IRepository<Employee> repositoryEmployees,
    IRepository<ControlledDocument> repositoryDocuments,
    IRepository<Project> repositoryProjects,
    IRepository<Review> repositoryReviews)
    : IRequestHandler<ListAuditRecordsInput, Result<ListAuditRecordsResult>>
{
    public async Task<Result<ListAuditRecordsResult>> HandleAsync(
        ListAuditRecordsInput input,
        CancellationToken cancellationToken = default)
    {
        var records = await repositoryAuditRecords.GetAllAsync(cancellationToken);
        var employees = (await repositoryEmployees.GetAllAsync(cancellationToken))
            .ToDictionary(employee => employee.Id);
        var documents = await repositoryDocuments.GetAllAsync(cancellationToken);
        var projects = await repositoryProjects.GetAllAsync(cancellationToken);
        var reviews = await repositoryReviews.GetAllAsync(cancellationToken);

        var subjects = new Dictionary<Guid, (string Type, string Name)>();
        foreach (var document in documents)
        {
            subjects[document.Id] = ("Document", $"{document.DocumentNumber} - {document.Title}");
            foreach (var revision in document.Revisions)
            {
                subjects[revision.Id] = ("Revision", $"{document.DocumentNumber} - {revision.RevisionNumber}");
            }
        }
        foreach (var project in projects)
        {
            subjects[project.Id] = ("Project", $"{project.ProjectNumber} - {project.Name}");
        }
        foreach (var review in reviews)
        {
            if (!subjects.TryGetValue(review.RevisionId, out var revision)) continue;
            subjects.TryAdd(review.Id, ("Review", revision.Name));
            foreach (var comment in review.Comments)
            {
                subjects.TryAdd(comment.Id, ("Comment", revision.Name));
            }
        }

        var items = records
            .Where(record => (input.SubjectId is null || record.SubjectId == input.SubjectId)
                && (input.ActorEmployeeId is null || record.ActorEmployeeId == input.ActorEmployeeId))
            .OrderByDescending(record => record.OccurredAt)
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
