namespace Harv.Edc.Contracts.Reviews;

public sealed record ReviewerResult(
    Guid EmployeeId,
    string? EmployeeName,
    string Decision,
    DateTimeOffset? DecidedDate);

public sealed record ReviewCommentResult(
    Guid Id,
    Guid AuthorId,
    string? AuthorName,
    string Text,
    string Status,
    DateTimeOffset CreatedDate,
    DateTimeOffset? ClosedDate,
    Guid? ClosedById,
    string? ClosedByName,
    string? Anchor,
    Guid? ParentCommentId);

public sealed record ReviewResult(
    Guid Id,
    string SubjectType,
    Guid SubjectId,
    string Status,
    Guid StartedById,
    string? StartedByName,
    DateTimeOffset StartedDate,
    DateTimeOffset? CompletedDate,
    DateTimeOffset? DueDate,
    IReadOnlyList<ReviewerResult> Reviewers,
    IReadOnlyList<ReviewCommentResult> Comments);

public sealed record ListReviewsResult(IReadOnlyList<ReviewResult> Reviews);
