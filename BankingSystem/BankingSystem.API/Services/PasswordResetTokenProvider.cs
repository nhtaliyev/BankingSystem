using BankingSystem.Core.Models;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

namespace BankingSystem.API.Services
{
    // Same tokens as the default Identity provider, with a shorter lifetime (the default stays at 24 hours for
    // email confirmation).
    public class PasswordResetTokenProvider : DataProtectorTokenProvider<AppUser>
    {
        public const string ProviderName = "PasswordReset";

        public PasswordResetTokenProvider(
            IDataProtectionProvider dataProtectionProvider,
            IOptions<PasswordResetTokenProviderOptions> options,
            ILogger<DataProtectorTokenProvider<AppUser>> logger)
            : base(dataProtectionProvider, options, logger)
        {
        }
    }

    public class PasswordResetTokenProviderOptions : DataProtectionTokenProviderOptions
    {
        public PasswordResetTokenProviderOptions()
        {
            Name = "PasswordResetTokenProvider";
            TokenLifespan = TimeSpan.FromHours(1);
        }
    }
}
