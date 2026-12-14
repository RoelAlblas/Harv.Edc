using Harv.Edc.Domain.Common;

namespace Harv.Edc.Domain.Reviews;

public sealed class Reviewer : Entity
{
    public Guid ReviewId { get; private set; }
    public Guid EmployeeId { get; private set; }
    public ReviewDecision Decision { get; private set; }
    public DateTimeOffset? DecidedDate { get; private set; }

    private Reviewer() { }

    internal Reviewer(Guid reviewId, Guid employeeId)
    {
        if (employeeId == Guid.Empty)
            throw new DomainException("Reviewer employee is required.");

        ReviewId = reviewId;
        EmployeeId = employeeId;
        Decision = ReviewDecision.Pending;
    }

    internal void RecordDecision(ReviewDecision decision)
    {
        if (Decision != ReviewDecision.Pending)
            throw new DomainException("The reviewer has already submitted a decision; decisions cannot be changed.");

        Decision = decision;
        DecidedDate = DateTimeOffset.UtcNow;
    }
}
