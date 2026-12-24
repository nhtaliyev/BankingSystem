namespace BankingSystem.Business.ExternalServices
{
    public enum EmailProvider
    {
        // Nothing is delivered. Used outside Development until a provider is configured.
        None,

        // Every message is saved as an .html file. For local development only.
        File,

        Smtp
    }

    public enum SmtpSecurity
    {
        StartTls,
        SslOnConnect,

        // Unencrypted. Only for a local mail catcher such as Mailpit.
        None
    }

    public class EmailOptions
    {
        public const string SectionName = "Email";

        public EmailProvider? Provider { get; set; }

        // Public address of the website: the links inside the messages point here.
        public string WebsiteUrl { get; set; } = string.Empty;

        public string FromAddress { get; set; } = string.Empty;
        public string FromName { get; set; } = "Banking System";

        public string FileDirectory { get; set; } = "dev-emails";

        public SmtpOptions Smtp { get; set; } = new();
    }

    public class SmtpOptions
    {
        public string Host { get; set; } = string.Empty;
        public int Port { get; set; } = 587;
        public SmtpSecurity Security { get; set; } = SmtpSecurity.StartTls;
        public string? Username { get; set; }
        public string? Password { get; set; }
    }
}
