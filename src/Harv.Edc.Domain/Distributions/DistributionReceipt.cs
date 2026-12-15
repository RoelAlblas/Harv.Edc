using Harv.Edc.Domain.Common;

namespace Harv.Edc.Domain.Distributions;

public sealed class DistributionReceipt : Entity
{
    public Guid DistributionId { get; private set; }
    public Guid EmployeeId { get; private set; }
    public DateTimeOffset? ConfirmedDate { get; private set; }

    private DistributionReceipt() { }

    internal DistributionReceipt(Guid distributionId, Guid employeeId)
    {
        if (employeeId == Guid.Empty)
            throw new DomainException("Recipient employee is required.");

        DistributionId = distributionId;
        EmployeeId = employeeId;
    }

    internal void Confirm()
    {
        if (ConfirmedDate is not null)
            throw new DomainException("The receipt has already been confirmed.");

        ConfirmedDate = DateTimeOffset.UtcNow;
    }
}
