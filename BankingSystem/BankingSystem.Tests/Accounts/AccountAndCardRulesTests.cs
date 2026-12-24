using BankingSystem.Business.BankPolicies;
using BankingSystem.Business.DTOs.AccountDTOs;
using BankingSystem.Business.DTOs.CardDTOs;
using BankingSystem.Business.Exceptions;
using BankingSystem.Business.Interfaces;
using BankingSystem.Business.PaginatedLists;
using BankingSystem.Core.Enums;
using BankingSystem.Core.Models;
using BankingSystem.Tests.Infrastructure;

namespace BankingSystem.Tests.Accounts
{
    public class AccountAndCardRulesTests(BankDatabase database) : IAsyncDisposable
    {
        private const int Attempts = 12;

        private readonly TestBank _bank = new(database);

        private DateTime Yesterday => _bank.Clock.GetUtcNow().UtcDateTime.AddDays(-1);

        private Task CloseCardAsync(string userId, Card card, bool asAdmin = false)
        {
            async Task<bool> Close(ICardService service)
            {
                await service.CloseCardAsync(card.Id);
                return true;
            }

            return asAdmin
                ? _bank.AsAdminAsync<ICardService, bool>(userId, Close)
                : _bank.AsUserAsync<ICardService, bool>(userId, Close);
        }

        private Task CloseAccountAsync(string userId, Account account) =>
            _bank.AsUserAsync<IAccountService, bool>(userId, async service =>
            {
                await service.CloseAccountAsync(account.Id);
                return true;
            });

        private Task<CardGetDto> GetCardAsync(string userId, Card card) =>
            _bank.AsUserAsync<ICardService, CardGetDto>(userId, service => service.GetByIdAsync(card.Id));

        private static Task RunTogetherAsync(Func<Task> action) =>
            Task.WhenAll(Enumerable.Range(0, Attempts).Select(_ => Task.Run(async () =>
            {
                try
                {
                    await action();
                }
                catch (AppException)
                {
                    // Being refused is the expected outcome for most of them.
                }
            })));

        [Fact]
        public async Task Simultaneous_requests_cannot_exceed_the_account_limit()
        {
            var user = await _bank.AddUserAsync();

            await RunTogetherAsync(() => _bank.AsUserAsync<IAccountService, AccountGetDto>(
                user, service => service.CreateAccountAsync(new AccountCreateDto(Currency.AZN))));

            var accounts = await _bank.AsUserAsync<IAccountService, ICollection<AccountGetDto>>(
                user, service => service.GetByUserIdAsync(user));
            Assert.Equal(BankLimits.MaxOpenAccountsPerUser, accounts.Count);
        }

        [Fact]
        public async Task Simultaneous_requests_cannot_exceed_the_card_limit()
        {
            var user = await _bank.AddUserAsync();
            var account = await _bank.AddAccountAsync(user);

            await RunTogetherAsync(() => _bank.AsUserAsync<ICardService, CardGetDto>(
                user, service => service.CreateCardAsync(new CardCreateDto(account.Id))));

            var cards = await _bank.AsUserAsync<ICardService, ICollection<CardGetDto>>(
                user, service => service.GetByAccountIdAsync(account.Id));
            Assert.Equal(BankLimits.MaxActiveCardsPerAccount, cards.Count);
        }

        [Fact]
        public async Task Only_an_admin_can_close_a_blocked_card()
        {
            var user = await _bank.AddUserAsync();
            var admin = await _bank.AddUserAsync();
            var card = await _bank.AddCardAsync(await _bank.AddAccountAsync(user), status: CardStatus.Blocked);

            await Assert.ThrowsAsync<BusinessValidationException>(() => CloseCardAsync(user, card));
            await CloseCardAsync(admin, card, asAdmin: true);

            Assert.Equal(CardStatus.Closed, (await GetCardAsync(user, card)).Status);
        }

        [Fact]
        public async Task A_customer_cannot_close_a_blocked_account()
        {
            var user = await _bank.AddUserAsync();
            var account = await _bank.AddAccountAsync(user, status: AccountStatus.Blocked);

            await Assert.ThrowsAsync<BusinessValidationException>(() => CloseAccountAsync(user, account));
        }

        [Fact]
        public async Task Closing_an_expired_card_returns_its_balance_to_the_account()
        {
            var user = await _bank.AddUserAsync();
            var account = await _bank.AddAccountAsync(user, 10m);
            var card = await _bank.AddCardAsync(account, balance: 25m, expiryDate: Yesterday);

            await CloseCardAsync(user, card);

            Assert.Equal(35m, await _bank.BalanceOfAsync(account));
            Assert.Equal(0m, await _bank.BalanceOfAsync(card));
            Assert.Equal(1, await _bank.CountTransactionsAsync(account));
        }

        [Fact]
        public async Task A_valid_card_with_money_cannot_be_closed()
        {
            var user = await _bank.AddUserAsync();
            var card = await _bank.AddCardAsync(await _bank.AddAccountAsync(user), balance: 25m);

            await Assert.ThrowsAsync<BusinessValidationException>(() => CloseCardAsync(user, card));
        }

        [Theory]
        [InlineData(CardStatus.Active, CardStatus.Expired)]
        [InlineData(CardStatus.Frozen, CardStatus.Expired)]
        [InlineData(CardStatus.Blocked, CardStatus.Blocked)]
        [InlineData(CardStatus.Closed, CardStatus.Closed)]
        public async Task A_card_past_its_date_is_reported_and_filtered_as(CardStatus stored, CardStatus reported)
        {
            var user = await _bank.AddUserAsync();
            var admin = await _bank.AddUserAsync();
            var card = await _bank.AddCardAsync(await _bank.AddAccountAsync(user), status: stored, expiryDate: Yesterday);

            Assert.Equal(reported, (await GetCardAsync(user, card)).Status);

            foreach (var filter in Enum.GetValues<CardStatus>())
            {
                var page = await _bank.AsAdminAsync<ICardService, PagedResult<CardAdminListDto>>(
                    admin, service => service.GetAllAsync(1, 100, filter));

                Assert.Equal(filter == reported, page.Items.Any(c => c.Id == card.Id && c.Status == reported));
            }
        }

        public ValueTask DisposeAsync()
        {
            GC.SuppressFinalize(this);
            return _bank.DisposeAsync();
        }
    }
}
