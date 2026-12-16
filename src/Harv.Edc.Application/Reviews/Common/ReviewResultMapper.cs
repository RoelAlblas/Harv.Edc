using Harv.Edc.Contracts.Reviews;
using Harv.Edc.Domain.Employees;
using Harv.Edc.Domain.Reviews;

namespace Harv.Edc.Application.Reviews;

internal static class ReviewResultMapper
{
    public static ReviewResult Map(Review review, IReadOnlyDictionary<Guid, Employee> employees) =>
        new(
            review.Id,
            review.SubjectType.ToString(),
            review.SubjectId,
            review.Status.ToString(),
            review.StartedById,
            Name(review.StartedById, employees),
            review.StartedDate,
            review.CompletedDate,
            review.DueDate,
            review.Reviewers
                .Select(reviewer => new ReviewerResult(
                    reviewer.EmployeeId,
                    Name(reviewer.EmployeeId, employees),
                    reviewer.Decision.ToString(),
                    reviewer.DecidedDate))
                .ToArray(),
            review.Comments
                .Select(comment => new ReviewCommentResult(
                    comment.Id,
                    comment.AuthorId,
                    Name(comment.AuthorId, employees),
                    comment.Text,
                    comment.Status.ToString(),
                    comment.CreatedDate,
                    comment.ClosedDate,
                    comment.ClosedById,
                    comment.ClosedById is { } closedById ? Name(closedById, employees) : null,
                    comment.Anchor,
                    comment.ParentCommentId))
                .ToArray());

    public static ReviewCommentResult Map(ReviewComment comment, IReadOnlyDictionary<Guid, Employee> employees) =>
        new(
            comment.Id,
            comment.AuthorId,
            Name(comment.AuthorId, employees),
            comment.Text,
            comment.Status.ToString(),
            comment.CreatedDate,
            comment.ClosedDate,
            comment.ClosedById,
            comment.ClosedById is { } closedById ? Name(closedById, employees) : null,
            comment.Anchor,
            comment.ParentCommentId);

    public static IEnumerable<Guid> EmployeeIds(Review review) =>
        review.Reviewers.Select(reviewer => reviewer.EmployeeId)
            .Concat(review.Comments.SelectMany(CommentEmployeeIds))
            .Append(review.StartedById);

    public static IEnumerable<Guid> CommentEmployeeIds(ReviewComment comment)
    {
        yield return comment.AuthorId;
        if (comment.ClosedById is { } closedById)
            yield return closedById;
    }

    private static string? Name(Guid employeeId, IReadOnlyDictionary<Guid, Employee> employees) =>
        employees.TryGetValue(employeeId, out var employee) ? employee.Name : null;
}
