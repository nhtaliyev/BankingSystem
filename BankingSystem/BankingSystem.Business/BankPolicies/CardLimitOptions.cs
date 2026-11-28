using System.ComponentModel.DataAnnotations;

namespace BankingSystem.Business.BankPolicies
{
    public class CardLimitOptions
    {
        public const string SectionName = "Cards";

        [Range(0.01, 10_000, ErrorMessage = "Cards:DefaultDailyLimit must be between 0.01 and 10000.")]
        public decimal DefaultDailyLimit { get; set; }
    }
}
