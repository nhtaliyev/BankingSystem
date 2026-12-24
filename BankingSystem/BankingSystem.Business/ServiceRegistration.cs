using BankingSystem.Business.ExternalServices;
using BankingSystem.Business.ExternalServices.Implementations;
using BankingSystem.Business.ExternalServices.Interfaces;
using BankingSystem.Business.Implementations;
using BankingSystem.Business.Interfaces;
using BankingSystem.Business.Mappings;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace BankingSystem.Business
{
    public static class ServiceRegistration
    {
        public static void AddServices(this IServiceCollection services)
        {
            // AutoMapper 15+ is under a commercial license (free tier available). If you get a license
            // warning in the logs, set cfg.LicenseKey here from configuration.
            services.AddAutoMapper(cfg => cfg.AddProfile<MapProfile>());

            services.AddValidatorsFromAssemblyContaining<MapProfile>();

            services.AddSingleton<ICardEncryptionService, CardEncryptionService>();
            services.AddScoped<IAuthService, AuthService>();
            services.AddScoped<ITransactionService, TransactionService>();
            services.AddScoped<IUserService, UserService>();
            services.AddScoped<IAccountService, AccountService>();
            services.AddScoped<ICardService, CardService>();
            services.AddScoped<IAuditService, AuditService>();

            services.AddEmail();
        }

        private static void AddEmail(this IServiceCollection services)
        {
            services.AddMemoryCache();
            services.AddSingleton<IValidateOptions<EmailOptions>, EmailOptionsValidator>();
            services.AddSingleton<IEmailQueue, EmailQueue>();
            services.AddSingleton<IEmailSender>(sp =>
                sp.GetRequiredService<IOptions<EmailOptions>>().Value.Provider switch
                {
                    EmailProvider.Smtp => ActivatorUtilities.CreateInstance<SmtpEmailSender>(sp),
                    EmailProvider.File => ActivatorUtilities.CreateInstance<FileEmailSender>(sp),
                    _ => ActivatorUtilities.CreateInstance<DisabledEmailSender>(sp)
                });
            services.AddScoped<IAccountEmails, AccountEmails>();
            services.AddHostedService<EmailBackgroundService>();
        }
    }
}
