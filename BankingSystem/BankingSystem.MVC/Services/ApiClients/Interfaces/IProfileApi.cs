using BankingSystem.MVC.Services.ApiClients.Models;

namespace BankingSystem.MVC.Services.ApiClients.Interfaces
{
    public interface IProfileApi
    {
        Task<UserResponse> GetMeAsync(CancellationToken cancellationToken = default);
        Task UpdateAsync(string userId, UpdateProfileRequest request, CancellationToken cancellationToken = default);
        Task ChangePasswordAsync(ChangePasswordRequest request, CancellationToken cancellationToken = default);
    }
}
