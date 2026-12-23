using Harv.Edc.Domain.Common;
using Harv.Edc.Domain.Documents;

namespace Harv.Edc.Domain.Distributions;

/// <summary>
/// Cross-aggregate distribution rules. Withdrawal cascades logically (document-lifecycle.md): a withdrawn
/// document stops distribution of its revisions even though they keep their released status for traceability.
/// </summary>
public static class DistributionPolicy
{
    public static void EnsureDistributable(ControlledDocument document, Revision revision)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(revision);
        if (revision.ControlledDocumentId != document.Id)
            throw new DomainException("The revision does not belong to the document.");
        if (revision.Status != RevisionStatus.Released)
            throw new DomainException("Only a released revision can be distributed.");
        if (document.Status == DocumentStatus.Withdrawn)
            throw new DomainException("A withdrawn document's revisions cannot be distributed.");
    }
}
