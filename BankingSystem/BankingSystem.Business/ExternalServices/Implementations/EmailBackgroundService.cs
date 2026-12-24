using BankingSystem.Business.ExternalServices.Interfaces;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace BankingSystem.Business.ExternalServices.Implementations
{
    public class EmailBackgroundService : BackgroundService
    {
        private static readonly TimeSpan[] RetryDelays = [TimeSpan.FromSeconds(2), TimeSpan.FromSeconds(10)];

        private readonly IEmailQueue _queue;
        private readonly IEmailSender _sender;
        private readonly ILogger<EmailBackgroundService> _logger;

        public EmailBackgroundService(IEmailQueue queue, IEmailSender sender, ILogger<EmailBackgroundService> logger)
        {
            _queue = queue;
            _sender = sender;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            if (_sender is DisabledEmailSender)
                _logger.LogError(
                    "No email provider is configured (Email:Provider). Password reset and confirmation emails will NOT be delivered");

            try
            {
                await foreach (var message in _queue.ReadAllAsync(stoppingToken))
                    await DeliverAsync(message, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
            }
        }

        private async Task DeliverAsync(EmailMessage message, CancellationToken stoppingToken)
        {
            for (var attempt = 0; ; attempt++)
            {
                try
                {
                    await _sender.SendAsync(message, stoppingToken);
                    return;
                }
                catch (Exception ex) when (ex is not OperationCanceledException || !stoppingToken.IsCancellationRequested)
                {
                    if (attempt >= RetryDelays.Length)
                    {
                        _logger.LogError(ex, "Email \"{Subject}\" could not be delivered after {Attempts} attempts",
                            message.Subject, attempt + 1);
                        return;
                    }

                    _logger.LogWarning("Sending email \"{Subject}\" failed ({Reason}); retrying",
                        message.Subject, ex.GetType().Name);
                    await Task.Delay(RetryDelays[attempt], stoppingToken);
                }
            }
        }
    }
}
