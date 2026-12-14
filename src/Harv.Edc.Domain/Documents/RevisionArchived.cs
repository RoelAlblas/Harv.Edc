using Harv.Edc.Domain.Common;

namespace Harv.Edc.Domain.Documents;

public sealed record RevisionArchived(Guid RevisionId, Guid DocumentId) : IDomainEvent;
