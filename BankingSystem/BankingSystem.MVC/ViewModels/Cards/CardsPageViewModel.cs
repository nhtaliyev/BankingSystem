using BankingSystem.MVC.Enums;

namespace BankingSystem.MVC.ViewModels.Cards
{
    public record AccountCardsViewModel(int Id, string AccountNumber, Currency Currency, List<CardViewModel> Cards);

    public class CardsPageViewModel
    {
        public List<AccountCardsViewModel> Accounts { get; set; } = [];
    }
}
