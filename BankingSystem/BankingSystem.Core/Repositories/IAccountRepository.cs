using BankingSystem.Core.Models;

namespace BankingSystem.Core.Repositories
{
    public interface IAccountRepository : IGenericRepository<Account>
    {
        // Runs the action in a database transaction that no other call for the same user can overlap.
        Task<T> RunExclusiveForUserAsync<T>(string appUserId, Func<Task<T>> action, CancellationToken cancellationToken = default);
    }
}
