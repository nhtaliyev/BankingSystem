using BankingSystem.Business.Interfaces;

namespace BankingSystem.Tests.Infrastructure
{
    public sealed class TestCurrentUser : ICurrentUserService
    {
        public string UserId { get; set; } = string.Empty;
        public bool IsAdmin { get; set; }
        public bool IsSuperAdmin { get; set; }
    }
}
