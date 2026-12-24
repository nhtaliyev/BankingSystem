using BankingSystem.Core.Models;
using BankingSystem.Core.Repositories;
using Microsoft.EntityFrameworkCore;

namespace BankingSystem.Data.Repositories
{
    public class AccountRepository : GenericRepository<Account>, IAccountRepository
    {
        private readonly AppDbContext _context;

        public AccountRepository(AppDbContext context) : base(context)
        {
            _context = context;
        }

        public async Task<T> RunExclusiveForUserAsync<T>(string appUserId, Func<Task<T>> action, CancellationToken cancellationToken = default)
        {
            await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);

            // PostgreSQL releases this lock by itself when the transaction ends.
            await _context.Database.ExecuteSqlAsync(
                $"SELECT pg_advisory_xact_lock(hashtextextended({appUserId}, 0))", cancellationToken);

            var result = await action();

            await transaction.CommitAsync(cancellationToken);
            return result;
        }
    }
}
