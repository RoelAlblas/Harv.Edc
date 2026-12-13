namespace Harv.Edc.Infrastructure.Email;

public sealed class SendGridEmailOptions
{
    public const string SectionName = "Email:SendGrid";

    public string ApiKey { get; set; } = string.Empty;
    public string SenderAddress { get; set; } = string.Empty;
}
