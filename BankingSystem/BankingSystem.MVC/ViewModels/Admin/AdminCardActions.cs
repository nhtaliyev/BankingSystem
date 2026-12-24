namespace BankingSystem.MVC.ViewModels.Admin
{
    // What the shared card buttons (_CardActions) need, from either of the two admin card view models.
    public record AdminCardActions(
        int Id, string CardNumberLast4, decimal DailyLimit, uint RowVersion, bool CanBlock, bool CanUnblock, bool CanSetLimit)
    {
        public static AdminCardActions From(CardListItemViewModel card) =>
            new(card.Id, card.CardNumberLast4, card.DailyLimit, card.RowVersion, card.CanBlock, card.CanUnblock, card.CanSetLimit);

        public static AdminCardActions From(AdminCardViewModel card) =>
            new(card.Id, card.CardNumberLast4, card.DailyLimit, card.RowVersion, card.CanBlock, card.CanUnblock, card.CanSetLimit);
    }
}
