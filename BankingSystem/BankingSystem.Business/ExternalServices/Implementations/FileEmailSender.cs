using BankingSystem.Business.ExternalServices.Interfaces;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System.Net;

namespace BankingSystem.Business.ExternalServices.Implementations
{
    // Local development only: the saved files contain working links.
    public class FileEmailSender : IEmailSender
    {
        private readonly string _directory;
        private readonly TimeProvider _timeProvider;
        private readonly ILogger<FileEmailSender> _logger;

        public FileEmailSender(
            IOptions<EmailOptions> options,
            IHostEnvironment environment,
            TimeProvider timeProvider,
            ILogger<FileEmailSender> logger)
        {
            _directory = Path.Combine(environment.ContentRootPath, options.Value.FileDirectory);
            _timeProvider = timeProvider;
            _logger = logger;
        }

        public async Task SendAsync(EmailMessage message, CancellationToken cancellationToken = default)
        {
            Directory.CreateDirectory(_directory);

            var slug = string.Concat(message.Subject.ToLowerInvariant().Select(c => char.IsAsciiLetterOrDigit(c) ? c : '-'));
            var path = Path.Combine(_directory, $"{_timeProvider.GetUtcNow():yyyyMMdd-HHmmss-fff}-{slug}.html");

            var header = $"<p><strong>To:</strong> {WebUtility.HtmlEncode(message.ToAddress)}<br>" +
                         $"<strong>Subject:</strong> {WebUtility.HtmlEncode(message.Subject)}</p><hr>";

            await File.WriteAllTextAsync(path, header + message.HtmlBody, cancellationToken);

            _logger.LogInformation("Email saved to {Path}", path);
        }
    }
}
