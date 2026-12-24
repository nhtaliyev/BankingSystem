using BankingSystem.Business.Exceptions;
using BankingSystem.Core.Enums;
using BankingSystem.Tests.Infrastructure;

namespace BankingSystem.Tests.Transactions
{
    public class TransferRulesTests(BankDatabase database) : TransferTestBase(database)
    {
        // ───────────── Moving money ─────────────

        [Fact]
        public async Task Moves_the_exact_amount_between_accounts()
        {
            var user = await Bank.AddUserAsync();
            var from = await Bank.AddAccountAsync(user, 100m);
            var to = await Bank.AddAccountAsync(user, 5m);

            var result = await TransferAsync(user, Transfer(30.25m, from, to));

            Assert.Equal(TransactionStatus.Completed, result.Status);
            Assert.Equal(30.25m, result.Amount);
            Assert.Equal(69.75m, await Bank.BalanceOfAsync(from));
            Assert.Equal(35.25m, await Bank.BalanceOfAsync(to));
        }

        [Fact]
        public async Task Pays_another_customer_by_account_number_or_card_number()
        {
            var sender = await Bank.AddUserAsync();
            var from = await Bank.AddAccountAsync(sender, 100m);
            var recipientAccount = await Bank.AddAccountAsync(await Bank.AddUserAsync());
            var recipientCard = await Bank.AddCardAsync(recipientAccount);

            await TransferAsync(sender, Transfer(10m, from, toAccountNumber: recipientAccount.AccountNumber));
            await TransferAsync(sender, Transfer(20m, from, toCardNumber: Bank.NumberOf(recipientCard)));

            Assert.Equal(70m, await Bank.BalanceOfAsync(from));
            Assert.Equal(10m, await Bank.BalanceOfAsync(recipientAccount));
            Assert.Equal(20m, await Bank.BalanceOfAsync(recipientCard));
        }

        [Fact]
        public async Task Allows_spending_the_whole_balance_but_not_a_cent_more()
        {
            var user = await Bank.AddUserAsync();
            var from = await Bank.AddAccountAsync(user, 50m);
            var to = await Bank.AddAccountAsync(user);

            await Assert.ThrowsAsync<InsufficientFundsException>(() => TransferAsync(user, Transfer(50.01m, from, to)));
            Assert.Equal(50m, await Bank.BalanceOfAsync(from));

            await TransferAsync(user, Transfer(50m, from, to));
            Assert.Equal(0m, await Bank.BalanceOfAsync(from));
        }

        [Theory]
        [InlineData("0")]
        [InlineData("-5")]
        [InlineData("1.005")]
        public async Task Rejects_amounts_that_are_not_positive_whole_cents(string amount)
        {
            var user = await Bank.AddUserAsync();
            var from = await Bank.AddAccountAsync(user, 100m);
            var to = await Bank.AddAccountAsync(user, 100m);
            var dto = Transfer(decimal.Parse(amount, System.Globalization.CultureInfo.InvariantCulture), from, to);

            await Assert.ThrowsAsync<BadRequestException>(() => TransferAsync(user, dto));

            Assert.Equal(100m, await Bank.BalanceOfAsync(from));
            Assert.Equal(100m, await Bank.BalanceOfAsync(to));
        }

        [Fact]
        public async Task Rejects_a_transfer_to_the_same_account_even_when_typed_as_a_number()
        {
            var user = await Bank.AddUserAsync();
            var account = await Bank.AddAccountAsync(user, 100m);

            await Assert.ThrowsAsync<InvalidTransactionException>(() => TransferAsync(user, Transfer(10m, account, account)));
            await Assert.ThrowsAsync<InvalidTransactionException>(
                () => TransferAsync(user, Transfer(10m, account, toAccountNumber: account.AccountNumber)));

            Assert.Equal(100m, await Bank.BalanceOfAsync(account));
        }

        // ───────────── Currency ─────────────

        [Fact]
        public async Task Rejects_a_destination_in_another_currency()
        {
            var user = await Bank.AddUserAsync();
            var from = await Bank.AddAccountAsync(user, 100m, Currency.AZN);
            var to = await Bank.AddAccountAsync(user, 0m, Currency.USD);

            await Assert.ThrowsAsync<CurrencyMismatchException>(() => TransferAsync(user, Transfer(10m, from, to)));

            Assert.Equal(100m, await Bank.BalanceOfAsync(from));
            Assert.Equal(0m, await Bank.BalanceOfAsync(to));
        }

        [Fact]
        public async Task Rejects_a_stated_currency_that_is_not_the_source_currency()
        {
            var user = await Bank.AddUserAsync();
            var from = await Bank.AddAccountAsync(user, 100m, Currency.AZN);
            var to = await Bank.AddAccountAsync(user, 0m, Currency.AZN);

            await Assert.ThrowsAsync<CurrencyMismatchException>(
                () => TransferAsync(user, Transfer(10m, from, to, currency: Currency.USD)));

            Assert.Equal(100m, await Bank.BalanceOfAsync(from));
        }

        // ───────────── Ownership ─────────────

        [Fact]
        public async Task Cannot_spend_from_another_customers_account_or_card()
        {
            var victim = await Bank.AddUserAsync();
            var victimAccount = await Bank.AddAccountAsync(victim, 100m);
            var victimCard = await Bank.AddCardAsync(victimAccount, 100m);
            var thief = await Bank.AddUserAsync();
            var thiefAccount = await Bank.AddAccountAsync(thief);

            await Assert.ThrowsAsync<NotFoundException>(() => TransferAsync(thief, Transfer(10m, victimAccount, thiefAccount)));
            await Assert.ThrowsAsync<NotFoundException>(
                () => TransferAsync(thief, Transfer(10m, fromCard: victimCard, to: thiefAccount)));

            Assert.Equal(100m, await Bank.BalanceOfAsync(victimAccount));
            Assert.Equal(100m, await Bank.BalanceOfAsync(victimCard));
            Assert.Equal(0m, await Bank.BalanceOfAsync(thiefAccount));
        }

        // ───────────── Account and card state ─────────────

        [Theory]
        [InlineData(AccountStatus.Frozen)]
        [InlineData(AccountStatus.Blocked)]
        [InlineData(AccountStatus.Closed)]
        public async Task An_account_that_is_not_active_neither_sends_nor_receives(AccountStatus status)
        {
            var user = await Bank.AddUserAsync();
            var active = await Bank.AddAccountAsync(user, 100m);
            var inactive = await Bank.AddAccountAsync(user, 100m, status: status);

            await Assert.ThrowsAnyAsync<AppException>(() => TransferAsync(user, Transfer(10m, inactive, active)));
            await Assert.ThrowsAsync<InvalidTransactionException>(() => TransferAsync(user, Transfer(10m, active, inactive)));

            Assert.Equal(100m, await Bank.BalanceOfAsync(active));
            Assert.Equal(100m, await Bank.BalanceOfAsync(inactive));
        }

        [Theory]
        [InlineData(CardStatus.Frozen)]
        [InlineData(CardStatus.Blocked)]
        [InlineData(CardStatus.Closed)]
        public async Task A_card_that_is_not_active_neither_sends_nor_receives(CardStatus status)
        {
            var user = await Bank.AddUserAsync();
            var account = await Bank.AddAccountAsync(user, 100m);
            var card = await Bank.AddCardAsync(account, 100m, status: status);

            await Assert.ThrowsAsync<InvalidTransactionException>(() => TransferAsync(user, Transfer(10m, fromCard: card, to: account)));
            await Assert.ThrowsAsync<InvalidTransactionException>(() => TransferAsync(user, Transfer(10m, account, toCard: card)));

            Assert.Equal(100m, await Bank.BalanceOfAsync(account));
            Assert.Equal(100m, await Bank.BalanceOfAsync(card));
        }

        [Fact]
        public async Task A_card_stops_working_at_its_expiry_date()
        {
            var user = await Bank.AddUserAsync();
            var account = await Bank.AddAccountAsync(user);
            var card = await Bank.AddCardAsync(account, 100m, expiryDate: Bank.Clock.GetUtcNow().UtcDateTime.AddHours(1));

            await TransferAsync(user, Transfer(10m, fromCard: card, to: account));
            Bank.Clock.Advance(TimeSpan.FromHours(1));

            await Assert.ThrowsAsync<InvalidTransactionException>(() => TransferAsync(user, Transfer(10m, fromCard: card, to: account)));
            Assert.Equal(90m, await Bank.BalanceOfAsync(card));
        }

        // ───────────── Daily card limit ─────────────

        [Fact]
        public async Task Daily_limit_counts_everything_the_card_sent_today()
        {
            var user = await Bank.AddUserAsync();
            var account = await Bank.AddAccountAsync(user);
            var card = await Bank.AddCardAsync(account, 500m, dailyLimit: 100m);

            await TransferAsync(user, Transfer(60m, fromCard: card, to: account));
            await Assert.ThrowsAsync<DailyLimitExceededException>(
                () => TransferAsync(user, Transfer(40.01m, fromCard: card, to: account)));
            await TransferAsync(user, Transfer(40m, fromCard: card, to: account));

            Assert.Equal(400m, await Bank.BalanceOfAsync(card));
        }

        [Fact]
        public async Task Daily_limit_starts_again_at_midnight_utc()
        {
            var user = await Bank.AddUserAsync();
            var account = await Bank.AddAccountAsync(user);
            var card = await Bank.AddCardAsync(account, 500m, dailyLimit: 100m);
            await TransferAsync(user, Transfer(100m, fromCard: card, to: account));

            Bank.Clock.Advance(TimeSpan.FromHours(12) - TimeSpan.FromSeconds(1));
            await Assert.ThrowsAsync<DailyLimitExceededException>(
                () => TransferAsync(user, Transfer(1m, fromCard: card, to: account)));

            Bank.Clock.Advance(TimeSpan.FromSeconds(1));
            await TransferAsync(user, Transfer(100m, fromCard: card, to: account));

            Assert.Equal(300m, await Bank.BalanceOfAsync(card));
        }

        [Fact]
        public async Task Money_received_by_a_card_does_not_use_its_daily_limit()
        {
            var user = await Bank.AddUserAsync();
            var account = await Bank.AddAccountAsync(user, 500m);
            var card = await Bank.AddCardAsync(account, dailyLimit: 100m);

            await TransferAsync(user, Transfer(500m, account, toCard: card));
            await TransferAsync(user, Transfer(100m, fromCard: card, to: account));

            Assert.Equal(400m, await Bank.BalanceOfAsync(card));
        }
    }
}
