namespace BankingSystem.Business.ExternalServices.Interfaces
{
    public interface IEmailQueue
    {
        // Hands the message to the background sender and returns immediately, so neither the response time nor a mail
        // server failure tells the caller whether an email address is registered.
        void Enqueue(EmailMessage message);

        IAsyncEnumerable<EmailMessage> ReadAllAsync(CancellationToken cancellationToken);
    }
}
