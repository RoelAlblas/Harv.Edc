namespace Harv.Edc.Application.Abstractions;

public interface IEmailService
{
    Task SendAsync(string recipient, string subject, string body, string htmlBody, CancellationToken cancellationToken = default);
}
