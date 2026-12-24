using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using System.Security.Cryptography;

namespace BankingSystem.Tests.Infrastructure
{
    // The whole API in memory, on the test database, with one administrator.
    public sealed class BankApi(BankDatabase database) : WebApplicationFactory<API.Program>
    {
        public string AdminEmail { get; } = $"{Guid.NewGuid():N}@example.com";
        public string AdminPassword { get; } = $"Aa1!{Guid.NewGuid():N}";

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseSetting("ConnectionStrings:DefaultConnection", database.ConnectionString);
            builder.UseSetting("JWT:secretKey", NewSecret());
            builder.UseSetting("JWT:issuer", "BankingSystem.Tests");
            builder.UseSetting("JWT:audience", "BankingSystem.Tests");
            builder.UseSetting("CardEncryption:HashKey", NewSecret());
            builder.UseSetting("CardEncryption:EncryptionKey", NewSecret());
            builder.UseSetting("Seed:AdminEmail", AdminEmail);
            builder.UseSetting("Seed:AdminPassword", AdminPassword);
        }

        private static string NewSecret() => Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));
    }
}
