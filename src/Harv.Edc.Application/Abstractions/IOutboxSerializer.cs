using Harv.Edc.Domain.Common;

namespace Harv.Edc.Application.Abstractions;

public interface IOutboxSerializer
{
    string Serialize(IDomainEvent domainEvent);
    IDomainEvent Deserialize(string type, string content);
}
