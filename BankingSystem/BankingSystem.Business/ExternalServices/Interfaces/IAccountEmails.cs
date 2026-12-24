using BankingSystem.Core.Models;

namespace BankingSystem.Business.ExternalServices.Interfaces
{
    public interface IAccountEmails
    {
        // Both return false when the same kind of link was sent to this user less than a minute ago.
        Task<bool> SendConfirmationLinkAsync(AppUser user);
        Task<bool> SendPasswordResetLinkAsync(AppUser user);

        void SendPasswordChangedNotice(AppUser user);
    }
}
