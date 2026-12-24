using BankingSystem.Business.DTOs.TransactionDTOs;
using BankingSystem.Business.Exceptions;
using BankingSystem.Tests.Infrastructure;

namespace BankingSystem.Tests.Transactions
{
    public class SimultaneousTransferTests(BankDatabase database) : TransferTestBase(database)
    {
        private const int Attempts = 12;

        // How many of the transfers went through. A refusal is fine under contention; any other error is not.
        private async Task<int> CountSuccessesAsync(string userId, IEnumerable<TransactionCreateDto> transfers)
        {
            var outcomes = await Task.WhenAll(transfers.Select(dto => Task.Run(async () =>
            {
                try
                {
                    await TransferAsync(userId, dto);
                    return true;
                }
                catch (AppException)
                {
                    return false;
                }
            })));

            return outcomes.Count(succeeded => succeeded);
        }

        [Fact]
        public async Task Never_overdraw_an_account()
        {
            var user = await Bank.AddUserAsync();
            var from = await Bank.AddAccountAsync(user, 100m);
            var to = await Bank.AddAccountAsync(user);

            var succeeded = await CountSuccessesAsync(user, Enumerable.Repeat(Transfer(60m, from, to), Attempts));

            Assert.Equal(1, succeeded);
            Assert.Equal(40m, await Bank.BalanceOfAsync(from));
            Assert.Equal(60m, await Bank.BalanceOfAsync(to));
        }

        [Fact]
        public async Task Never_exceed_the_daily_card_limit()
        {
            var user = await Bank.AddUserAsync();
            var account = await Bank.AddAccountAsync(user);
            var card = await Bank.AddCardAsync(account, 1000m, dailyLimit: 100m);

            var succeeded = await CountSuccessesAsync(user, Enumerable.Repeat(Transfer(60m, fromCard: card, to: account), Attempts));

            Assert.Equal(1, succeeded);
            Assert.Equal(940m, await Bank.BalanceOfAsync(card));
        }

        [Fact]
        public async Task Opposite_directions_neither_create_nor_lose_money()
        {
            var user = await Bank.AddUserAsync();
            var first = await Bank.AddAccountAsync(user, 100m);
            var second = await Bank.AddAccountAsync(user, 100m);

            var transfers = Enumerable.Range(0, Attempts)
                .Select(i => i % 2 == 0 ? Transfer(1m, first, second) : Transfer(3m, second, first));
            var succeeded = await CountSuccessesAsync(user, transfers);

            Assert.InRange(succeeded, 1, Attempts);
            Assert.Equal(200m, await Bank.BalanceOfAsync(first) + await Bank.BalanceOfAsync(second));
            Assert.Equal(succeeded, await Bank.CountTransactionsAsync(first));
        }
    }
}
