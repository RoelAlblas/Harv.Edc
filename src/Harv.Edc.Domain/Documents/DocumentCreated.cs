using Harv.Edc.Domain.Common;

namespace Harv.Edc.Domain.Documents;

public sealed record DocumentCreated(Guid DocumentId) : IDomainEvent;
