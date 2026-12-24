using Microsoft.Extensions.Options;
using MimeKit;

namespace BankingSystem.Business.ExternalServices
{
    public class EmailOptionsValidator : IValidateOptions<EmailOptions>
    {
        public ValidateOptionsResult Validate(string? name, EmailOptions options)
        {
            if (options.Provider is null or EmailProvider.None)
                return ValidateOptionsResult.Success;

            var errors = new List<string>();

            if (!Uri.TryCreate(options.WebsiteUrl, UriKind.Absolute, out var url)
                || (url.Scheme != Uri.UriSchemeHttps && url.Scheme != Uri.UriSchemeHttp))
                errors.Add("Email:WebsiteUrl must be the full address of the website, for example https://bank.example.com.");

            if (options.Provider == EmailProvider.File && string.IsNullOrWhiteSpace(options.FileDirectory))
                errors.Add("Email:FileDirectory is required when Email:Provider is File.");

            if (options.Provider == EmailProvider.Smtp)
            {
                if (!MailboxAddress.TryParse(options.FromAddress, out _))
                    errors.Add("Email:FromAddress must be a valid email address when Email:Provider is Smtp.");

                if (string.IsNullOrWhiteSpace(options.Smtp.Host))
                    errors.Add("Email:Smtp:Host is required when Email:Provider is Smtp.");

                if (options.Smtp.Port is < 1 or > 65535)
                    errors.Add("Email:Smtp:Port must be between 1 and 65535.");
            }

            return errors.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(errors);
        }
    }
}
