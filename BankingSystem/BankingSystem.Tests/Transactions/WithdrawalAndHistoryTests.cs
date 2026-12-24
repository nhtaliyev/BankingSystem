using BankingSystem.Business.DTOs.AuditDTOs;
using BankingSystem.Business.DTOs.TransactionDTOs;
using BankingSystem.Business.Exceptions;
using BankingSystem.Business.Interfaces;
using BankingSystem.Business.PaginatedLists;
using BankingSystem.Core.Enums;
using BankingSystem.Tests.Infrastructure;

namespace BankingSystem.Tests.Transactions
{
    public class WithdrawalAndHistoryTests(BankDatabase database) : TransferTestBase(database)
    {
        private Task<PagedResult<AuditEntryDto>> AuditLogOfAsync(string admin, string userId) =>
            Bank.AsAdminAsync<IAuditService, PagedResult<AuditEntryDto>>(admin, service => service.GetAllAsync(1, 100, userId));

        [Fact]
        public async Task An_admin_withdrawal_takes_money_out_and_is_recorded()
        {
            var user = await Bank.AddUserAsync();
            var admin = await Bank.AddUserAsync();
            var account = await Bank.AddAccountAsync(user, 100m);

            var transaction = await Bank.AsAdminAsync<ITransactionService, TransactionGetDto>(
                admin, service => service.WithdrawAsync(new WithdrawalDto(account.Id, 30.5m, null)));

            Assert.Equal(TransactionType.Withdrawal, transaction.Type);
            Assert.Equal(69.5m, await Bank.BalanceOfAsync(account));

            var entry = Assert.Single((await AuditLogOfAsync(admin, user)).Items);
            Assert.Equal(nameof(AuditAction.Withdrawal), entry.Action);
            Assert.Equal(admin, entry.ActorUserId);
        }

        [Fact]
        public async Task Repeating_a_withdrawal_with_the_same_key_moves_and_records_it_once()
        {
            var user = await Bank.AddUserAsync();
            var admin = await Bank.AddUserAsync();
            var account = await Bank.AddAccountAsync(user, 100m);
            var key = Guid.NewGuid().ToString();

            var results = await Task.WhenAll(Enumerable.Range(0, 6).Select(_ => Task.Run(() =>
                Bank.AsAdminAsync<ITransactionService, TransactionGetDto>(
                    admin, service => service.WithdrawAsync(new WithdrawalDto(account.Id, 30m, "Cash"), key)))));

            Assert.Single(results.Select(t => t.Id).Distinct());
            Assert.Equal(70m, await Bank.BalanceOfAsync(account));
            Assert.Single((await AuditLogOfAsync(admin, user)).Items);
        }

        [Fact]
        public async Task A_refused_withdrawal_changes_and_records_nothing()
        {
            var user = await Bank.AddUserAsync();
            var admin = await Bank.AddUserAsync();
            var account = await Bank.AddAccountAsync(user, 10m);
            var dto = new WithdrawalDto(account.Id, 10.01m, null);

            await Assert.ThrowsAsync<InsufficientFundsException>(() =>
                Bank.AsAdminAsync<ITransactionService, TransactionGetDto>(admin, service => service.WithdrawAsync(dto)));
            await Assert.ThrowsAsync<ForbiddenException>(() =>
                Bank.AsUserAsync<ITransactionService, TransactionGetDto>(user, service => service.WithdrawAsync(dto)));

            Assert.Equal(10m, await Bank.BalanceOfAsync(account));
            Assert.Empty((await AuditLogOfAsync(admin, user)).Items);
        }

        [Fact]
        public async Task History_shows_the_last_digits_of_the_other_side_and_survives_any_page_number()
        {
            var sender = await Bank.AddUserAsync();
            var from = await Bank.AddAccountAsync(sender, 100m);
            var to = await Bank.AddAccountAsync(await Bank.AddUserAsync());
            await TransferAsync(sender, Transfer(5m, from, toAccountNumber: to.AccountNumber));

            var page = await Bank.AsUserAsync<ITransactionService, PagedResult<TransactionGetDto>>(
                sender, service => service.GetMyTransactionsAsync(sender, int.MaxValue, 10));

            Assert.Equal(1, page.Page);
            Assert.Equal(to.AccountNumber[^4..], Assert.Single(page.Items).ToAccountLast4);
        }
    }
}
