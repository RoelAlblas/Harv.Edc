using Harv.Edc.Domain.Common;

namespace Harv.Edc.Domain.Distributions;

public sealed class Distribution : AggregateRoot
{
    public Guid RevisionId { get; private set; }
    public Guid DistributedById { get; private set; }
    public DateTimeOffset DistributedDate { get; private set; }
    public string? Note { get; private set; }
    public List<DistributionReceipt> Recipients { get; private set; } = new();

    private Distribution() { }

    public Distribution(Guid revisionId, Guid distributedByEmployeeId, IEnumerable<Guid> recipientEmployeeIds, string? note = null)
    {
        if (revisionId == Guid.Empty)
            throw new DomainException("Revision is required.");
        if (distributedByEmployeeId == Guid.Empty)
            throw new DomainException("The employee distributing the revision is required.");

        var distinctRecipientIds = (recipientEmployeeIds ?? []).Distinct().ToList();
        if (distinctRecipientIds.Count == 0)
            throw new DomainException("At least one recipient is required.");

        RevisionId = revisionId;
        DistributedById = distributedByEmployeeId;
        DistributedDate = DateTimeOffset.UtcNow;
        Note = string.IsNullOrWhiteSpace(note) ? null : note.Trim();
        Recipients = distinctRecipientIds.Select(employeeId => new DistributionReceipt(Id, employeeId)).ToList();

        RaiseDomainEvent(new DistributionCreated(Id, revisionId, distributedByEmployeeId, distinctRecipientIds));
    }

    public void ConfirmReceipt(Guid employeeId)
    {
        var recipient = Recipients.FirstOrDefault(candidate => candidate.EmployeeId == employeeId)
            ?? throw new DomainException("The employee is not a recipient of this distribution.");
        recipient.Confirm();
        RaiseDomainEvent(new ReceiptConfirmed(Id, RevisionId, employeeId, employeeId));
    }
}
