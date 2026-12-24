using BankingSystem.Business.ExternalServices.Interfaces;
using Microsoft.Extensions.Logging;

namespace BankingSystem.Business.ExternalServices.Implementations
{
    public class DisabledEmailSender : IEmailSender
    {
        private readonly ILogger<DisabledEmailSender> _logger;

        public DisabledEmailSender(ILogger<DisabledEmailSender> logger)
        {
            _logger = logger;
        }

        public Task SendAsync(EmailMessage message, CancellationToken cancellationToken = default)
        {
            _logger.LogError("Email \"{Subject}\" was not sent: no email provider is configured", message.Subject);
            return Task.CompletedTask;
        }
    }
}
