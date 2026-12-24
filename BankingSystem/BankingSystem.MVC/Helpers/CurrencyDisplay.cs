using BankingSystem.MVC.Enums;

namespace BankingSystem.MVC.Helpers
{
    public static class CurrencyDisplay
    {
        // The CSS class that gives a note or a card the colour of its currency (see bank.css).
        public static string InkClass(this Currency currency) => $"ink-{currency.ToString().ToLowerInvariant()}";

        public static string InkClass(this Currency? currency) => currency?.InkClass() ?? string.Empty;

        public static string FullName(this Currency currency) => currency switch
        {
            Currency.AZN => "Azerbaijani manat",
            Currency.USD => "US dollar",
            Currency.EUR => "Euro",
            _ => currency.ToString()
        };
    }
}
