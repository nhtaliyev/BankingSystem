using BankingSystem.Business.ExternalServices.Interfaces;
using Microsoft.Extensions.Logging;
using System.Threading.Channels;

namespace BankingSystem.Business.ExternalServices.Implementations
{
    public class EmailQueue : IEmailQueue
    {
        private const int Capacity = 1000;

        private readonly Channel<EmailMessage> _channel = Channel.CreateBounded<EmailMessage>(Capacity);
        private readonly ILogger<EmailQueue> _logger;

        public EmailQueue(ILogger<EmailQueue> logger)
        {
            _logger = logger;
        }

        public void Enqueue(EmailMessage message)
        {
            if (!_channel.Writer.TryWrite(message))
                _logger.LogError("Email \"{Subject}\" was dropped: the queue is full", message.Subject);
        }

        public IAsyncEnumerable<EmailMessage> ReadAllAsync(CancellationToken cancellationToken) =>
            _channel.Reader.ReadAllAsync(cancellationToken);
    }
}
