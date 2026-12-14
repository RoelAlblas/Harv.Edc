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
    string? ClosedByName);

public sealed record ReviewResult(
    Guid Id,
    Guid RevisionId,
    string Status,
    Guid StartedById,
    string? StartedByName,
    DateTimeOffset StartedDate,
    DateTimeOffset? CompletedDate,
    IReadOnlyList<ReviewerResult> Reviewers,
    IReadOnlyList<ReviewCommentResult> Comments);

public sealed record ListReviewsResult(IReadOnlyList<ReviewResult> Reviews);
