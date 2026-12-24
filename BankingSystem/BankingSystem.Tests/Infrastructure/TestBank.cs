using BankingSystem.Business;
using BankingSystem.Business.ExternalServices;
using BankingSystem.Business.ExternalServices.Interfaces;
using BankingSystem.Business.Interfaces;
using BankingSystem.Core.Enums;
using BankingSystem.Core.Models;
using BankingSystem.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using System.Security.Cryptography;

namespace BankingSystem.Tests.Infrastructure
{
    // The real services on the test database, with a clock the test controls. Every call to AsUserAsync or AsAdminAsync
    // gets its own scope, like an HTTP request does, so calls can also run at the same time.
    public sealed class TestBank : IAsyncDisposable
    {
        private readonly ServiceProvider _services;

        public TestBank(BankDatabase database)
        {
            var services = new ServiceCollection();
            services.AddLogging();
            services.AddRepositories(database.ConnectionString);
            services.AddServices();
            services.AddSingleton<TimeProvider>(Clock);
            services.AddScoped<TestCurrentUser>();
            services.AddScoped<ICurrentUserService>(sp => sp.GetRequiredService<TestCurrentUser>());
            services.Configure<CardEncryptionOptions>(options =>
            {
                options.HashKey = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));
                options.EncryptionKey = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));
            });

            _services = services.BuildServiceProvider();
        }

        public FakeTimeProvider Clock { get; } = new(new DateTimeOffset(2026, 6, 15, 12, 0, 0, TimeSpan.Zero));

        private DateTime Now => Clock.GetUtcNow().UtcDateTime;

        public Task<TResult> AsUserAsync<TService, TResult>(string userId, Func<TService, Task<TResult>> action)
            where TService : notnull => RunAsync(userId, isAdmin: false, action);

        public Task<TResult> AsAdminAsync<TService, TResult>(string userId, Func<TService, Task<TResult>> action)
            where TService : notnull => RunAsync(userId, isAdmin: true, action);

        private async Task<TResult> RunAsync<TService, TResult>(string userId, bool isAdmin, Func<TService, Task<TResult>> action)
            where TService : notnull
        {
            await using var scope = _services.CreateAsyncScope();
            var user = scope.ServiceProvider.GetRequiredService<TestCurrentUser>();
            user.UserId = userId;
            user.IsAdmin = isAdmin;

            return await action(scope.ServiceProvider.GetRequiredService<TService>());
        }

        // ───────────── Arranging data ─────────────

        public async Task<string> AddUserAsync()
        {
            var email = $"{Guid.NewGuid():N}@example.com";
            var user = new AppUser
            {
                UserName = email,
                NormalizedUserName = email.ToUpperInvariant(),
                Email = email,
                NormalizedEmail = email.ToUpperInvariant(),
                FullName = "Test Customer",
                Birthday = new DateTime(1990, 1, 1, 0, 0, 0, DateTimeKind.Utc)
            };

            await SaveAsync(user);
            return user.Id;
        }

        public async Task<Account> AddAccountAsync(
            string userId, decimal balance = 0m, Currency currency = Currency.AZN, AccountStatus status = AccountStatus.Active)
        {
            var account = new Account
            {
                AccountNumber = RandomNumberGenerator.GetString("0123456789", 10),
                AppUserId = userId,
                Balance = balance,
                Currency = currency,
                Status = status,
                CreatedTime = Now,
                UpdatedTime = Now
            };

            await SaveAsync(account);
            return account;
        }

        public async Task<Card> AddCardAsync(
            Account account, decimal balance = 0m, decimal dailyLimit = 1000m,
            CardStatus status = CardStatus.Active, DateTime? expiryDate = null)
        {
            var number = _services.GetRequiredService<ICardEncryptionService>().GenerateCardNumber();
            var card = new Card
            {
                AccountId = account.Id,
                CardNumberLast4 = number.Last4,
                CardNumberHash = number.Hash,
                CardNumberEncrypted = number.Encrypted,
                Balance = balance,
                DailyLimit = dailyLimit,
                Status = status,
                ExpiryDate = expiryDate ?? Now.AddYears(4),
                CreatedTime = Now,
                UpdatedTime = Now
            };

            await SaveAsync(card);
            return card;
        }

        public string NumberOf(Card card) =>
            _services.GetRequiredService<ICardEncryptionService>().Decrypt(card.CardNumberEncrypted);

        private async Task SaveAsync(object entity)
        {
            await using var scope = _services.CreateAsyncScope();
            var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            context.Add(entity);
            await context.SaveChangesAsync();
        }

        // ───────────── Checking results ─────────────

        public Task<decimal> BalanceOfAsync(Account account) =>
            QueryAsync(db => db.Accounts.Where(a => a.Id == account.Id).Select(a => a.Balance).SingleAsync());

        public Task<decimal> BalanceOfAsync(Card card) =>
            QueryAsync(db => db.Cards.Where(c => c.Id == card.Id).Select(c => c.Balance).SingleAsync());

        public Task<int> CountTransactionsAsync(Account account) =>
            QueryAsync(db => db.Transactions.CountAsync(t => t.FromAccountId == account.Id || t.ToAccountId == account.Id));

        private async Task<TResult> QueryAsync<TResult>(Func<AppDbContext, Task<TResult>> query)
        {
            await using var scope = _services.CreateAsyncScope();
            return await query(scope.ServiceProvider.GetRequiredService<AppDbContext>());
        }

        public ValueTask DisposeAsync() => _services.DisposeAsync();
    }
}
