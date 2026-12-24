using BankingSystem.Business.DTOs.TransactionDTOs;
using BankingSystem.Business.Interfaces;
using BankingSystem.Core.Enums;
using BankingSystem.Core.Models;
using BankingSystem.Tests.Infrastructure;

namespace BankingSystem.Tests.Transactions
{
    public abstract class TransferTestBase(BankDatabase database) : IAsyncDisposable
    {
        protected TestBank Bank { get; } = new(database);

        protected Task<TransactionGetDto> TransferAsync(string userId, TransactionCreateDto dto) =>
            Bank.AsUserAsync<ITransactionService, TransactionGetDto>(userId, service => service.TransferAsync(userId, dto));

        protected static TransactionCreateDto Transfer(
            decimal amount, Account? from = null, Account? to = null, Card? fromCard = null, Card? toCard = null,
            Currency currency = Currency.AZN, string? toCardNumber = null, string? toAccountNumber = null) =>
            new(from?.Id, to?.Id, fromCard?.Id, toCard?.Id, amount, currency, null, toCardNumber, toAccountNumber);

        public ValueTask DisposeAsync()
        {
            GC.SuppressFinalize(this);
            return Bank.DisposeAsync();
        }
    }
}
