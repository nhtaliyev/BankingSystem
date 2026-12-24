namespace BankingSystem.Business.ExternalServices
{
    public record EmailMessage(string ToAddress, string ToName, string Subject, string TextBody, string HtmlBody);
}
