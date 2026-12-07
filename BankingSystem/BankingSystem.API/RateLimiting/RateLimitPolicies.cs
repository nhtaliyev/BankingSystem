namespace BankingSystem.API.RateLimiting
{
    public static class RateLimitPolicies
    {
        public const string Auth = "auth";
        public const string Sensitive = "sensitive";
        public const string Transfer = "transfer";
    }
}
