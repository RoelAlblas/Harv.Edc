using Harv.Edc.Application.Abstractions;
using Microsoft.Extensions.Options;
using SendGrid;
using SendGrid.Helpers.Mail;

namespace Harv.Edc.Infrastructure.Email;

public sealed class SendGridEmailService : IEmailService
{
    private readonly ISendGridClient _client;
    private readonly SendGridEmailOptions _options;
    private readonly ICompanyNameProvider _companyName;

    public SendGridEmailService(ISendGridClient client, IOptions<SendGridEmailOptions> options, ICompanyNameProvider companyName)
    {
        _client = client;
        _options = options.Value;
        _companyName = companyName;
    }

    public async Task SendAsync(
        string recipient,
        string subject,
        string body,
        string htmlBody,
        CancellationToken cancellationToken = default)
    {
        var senderName = await _companyName.GetAsync(cancellationToken);
        var message = new SendGridMessage
        {
            From = new EmailAddress(_options.SenderAddress, senderName),
            Subject = subject,
            PlainTextContent = body,
            HtmlContent = htmlBody,
        };
        message.AddTo(new EmailAddress(recipient));

        var response = await _client.SendEmailAsync(message, cancellationToken);
        if (!response.IsSuccessStatusCode)
            throw new InvalidOperationException(
                $"SendGrid failed to send the email (HTTP {(int)response.StatusCode}).");
    }
}
