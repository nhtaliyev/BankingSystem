using BankingSystem.Business.DTOs.TransactionDTOs;
using BankingSystem.Business.Exceptions;
using BankingSystem.Business.Interfaces;
using BankingSystem.Tests.Infrastructure;

namespace BankingSystem.Tests.Transactions
{
    public class RepeatedRequestTests(BankDatabase database) : TransferTestBase(database)
    {
        private static string NewKey() => Guid.NewGuid().ToString();

        private Task<TransactionGetDto> TransferAsync(string userId, TransactionCreateDto dto, string? key) =>
            Bank.AsUserAsync<ITransactionService, TransactionGetDto>(userId, service => service.TransferAsync(userId, dto, key));

        private Task<TransactionGetDto> DepositAsync(string adminId, DepositDto dto, string? key) =>
            Bank.AsAdminAsync<ITransactionService, TransactionGetDto>(adminId, service => service.DepositAsync(dto, key));

        [Fact]
        public async Task A_repeated_transfer_moves_the_money_once_and_returns_the_first_result()
        {
            var user = await Bank.AddUserAsync();
            var from = await Bank.AddAccountAsync(user, 100m);
            var to = await Bank.AddAccountAsync(user);
            var key = NewKey();

            var first = await TransferAsync(user, Transfer(30m, from, to), key);
            var repeated = await TransferAsync(user, Transfer(30m, from, to), key);

            Assert.Equal(first.Id, repeated.Id);
            Assert.Equal(70m, await Bank.BalanceOfAsync(from));
            Assert.Equal(30m, await Bank.BalanceOfAsync(to));
            Assert.Equal(1, await Bank.CountTransactionsAsync(from));
        }

        [Fact]
        public async Task The_same_amount_can_be_sent_again_on_purpose()
        {
            var user = await Bank.AddUserAsync();
            var from = await Bank.AddAccountAsync(user, 100m);
            var to = await Bank.AddAccountAsync(user);

            await TransferAsync(user, Transfer(30m, from, to), NewKey());
            await TransferAsync(user, Transfer(30m, from, to), NewKey());
            await TransferAsync(user, Transfer(30m, from, to), key: null);

            Assert.Equal(10m, await Bank.BalanceOfAsync(from));
            Assert.Equal(3, await Bank.CountTransactionsAsync(from));
        }

        // The balance and the limit only allow one of them, so the others must recognise the finished transfer instead of
        // reporting "insufficient funds" or "limit exceeded" for a payment that did go through.
        [Fact]
        public async Task Simultaneous_repeats_all_succeed_with_one_transfer()
        {
            var user = await Bank.AddUserAsync();
            var account = await Bank.AddAccountAsync(user);

            for (var round = 0; round < 5; round++)
            {
                var card = await Bank.AddCardAsync(account, 100m, dailyLimit: 100m);
                var recipient = await Bank.AddAccountAsync(user);
                var key = NewKey();

                var results = await Task.WhenAll(Enumerable.Range(0, 10).Select(_ =>
                    Task.Run(() => TransferAsync(user, Transfer(100m, fromCard: card, to: recipient), key))));

                Assert.Single(results.Select(r => r.Id).Distinct());
                Assert.Equal(0m, await Bank.BalanceOfAsync(card));
                Assert.Equal(100m, await Bank.BalanceOfAsync(recipient));
            }
        }

        [Fact]
        public async Task A_repeat_is_recognised_when_the_recipient_was_typed_as_a_number()
        {
            var user = await Bank.AddUserAsync();
            var from = await Bank.AddAccountAsync(user, 100m);
            var recipient = await Bank.AddAccountAsync(await Bank.AddUserAsync());
            var transfer = Transfer(100m, from, toAccountNumber: recipient.AccountNumber);
            var key = NewKey();

            var first = await TransferAsync(user, transfer, key);
            var repeated = await TransferAsync(user, transfer, key);

            Assert.Equal(first.Id, repeated.Id);
            Assert.Equal(100m, await Bank.BalanceOfAsync(recipient));
        }

        [Fact]
        public async Task A_used_key_is_refused_for_a_different_transfer()
        {
            var user = await Bank.AddUserAsync();
            var from = await Bank.AddAccountAsync(user, 100m);
            var to = await Bank.AddAccountAsync(user);
            var key = NewKey();
            await TransferAsync(user, Transfer(30m, from, to), key);

            await Assert.ThrowsAsync<IdempotencyKeyReusedException>(() => TransferAsync(user, Transfer(31m, from, to), key));

            Assert.Equal(70m, await Bank.BalanceOfAsync(from));
        }

        [Fact]
        public async Task A_rejected_transfer_does_not_use_up_its_key()
        {
            var user = await Bank.AddUserAsync();
            var from = await Bank.AddAccountAsync(user, 100m);
            var to = await Bank.AddAccountAsync(user);
            var key = NewKey();

            await Assert.ThrowsAsync<InsufficientFundsException>(() => TransferAsync(user, Transfer(500m, from, to), key));
            await TransferAsync(user, Transfer(50m, from, to), key);

            Assert.Equal(50m, await Bank.BalanceOfAsync(from));
        }

        [Fact]
        public async Task Keys_of_different_customers_do_not_affect_each_other()
        {
            var first = await Bank.AddUserAsync();
            var second = await Bank.AddUserAsync();
            var firstAccount = await Bank.AddAccountAsync(first, 100m);
            var secondAccount = await Bank.AddAccountAsync(second, 100m);
            var key = NewKey();

            var a = await TransferAsync(first, Transfer(10m, firstAccount, secondAccount), key);
            var b = await TransferAsync(second, Transfer(10m, secondAccount, firstAccount), key);

            Assert.NotEqual(a.Id, b.Id);
            Assert.Equal(2, await Bank.CountTransactionsAsync(firstAccount));
        }

        [Fact]
        public async Task A_key_that_is_blank_or_too_long_is_refused()
        {
            var user = await Bank.AddUserAsync();
            var from = await Bank.AddAccountAsync(user, 100m);
            var to = await Bank.AddAccountAsync(user);

            await Assert.ThrowsAsync<BadRequestException>(() => TransferAsync(user, Transfer(1m, from, to), " "));
            await Assert.ThrowsAsync<BadRequestException>(() => TransferAsync(user, Transfer(1m, from, to), new string('x', 65)));
        }

        // ───────────── Deposits ─────────────

        [Fact]
        public async Task Simultaneous_repeats_of_a_deposit_add_the_money_once()
        {
            var admin = await Bank.AddUserAsync();
            var account = await Bank.AddAccountAsync(await Bank.AddUserAsync());
            var key = NewKey();

            var results = await Task.WhenAll(Enumerable.Range(0, 10).Select(_ =>
                Task.Run(() => DepositAsync(admin, new DepositDto(account.Id, 100m, null), key))));

            Assert.Single(results.Select(r => r.Id).Distinct());
            Assert.Equal(100m, await Bank.BalanceOfAsync(account));

            await DepositAsync(admin, new DepositDto(account.Id, 100m, null), NewKey());
            Assert.Equal(200m, await Bank.BalanceOfAsync(account));
        }

        [Fact]
        public async Task Only_an_administrator_can_deposit()
        {
            var user = await Bank.AddUserAsync();
            var account = await Bank.AddAccountAsync(user);

            await Assert.ThrowsAsync<ForbiddenException>(() => Bank.AsUserAsync<ITransactionService, TransactionGetDto>(
                user, service => service.DepositAsync(new DepositDto(account.Id, 100m, null))));

            Assert.Equal(0m, await Bank.BalanceOfAsync(account));
        }
    }
}
