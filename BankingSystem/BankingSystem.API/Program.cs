using BankingSystem.API.Extensions;
using BankingSystem.API.Filters;
using BankingSystem.API.Middlewares;
using BankingSystem.API.OpenApi;
using BankingSystem.API.RateLimiting;
using BankingSystem.API.Services;
using BankingSystem.Business;
using BankingSystem.Business.BankPolicies;
using BankingSystem.Business.ExternalServices;
using BankingSystem.Business.Interfaces;
using BankingSystem.Core.Models;
using BankingSystem.Data;
using Microsoft.AspNetCore.Identity;
using Serilog;
using System.Security.Claims;
using System.Threading.RateLimiting;

namespace BankingSystem.API
{
    public class Program
    {
        public static async Task Main(string[] args)
        {
            Log.Logger = new LoggerConfiguration()
                .WriteTo.Console()
                .CreateBootstrapLogger();

            try
            {
                var builder = WebApplication.CreateBuilder(args);

                builder.Host.UseSerilog((context, services, configuration) => configuration
                    .ReadFrom.Configuration(context.Configuration)
                    .ReadFrom.Services(services)
                    .Enrich.FromLogContext());

                var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
                builder.Services.AddCors(options =>
                {
                    options.AddPolicy("Frontend", policy => policy
                        .WithOrigins(allowedOrigins)
                        .AllowAnyHeader()
                        .AllowAnyMethod());
                });

                builder.Services.AddControllers(options => options.Filters.Add<ValidationFilter>());
                builder.Services.AddOpenApi(options =>
                    options.AddDocumentTransformer<BearerSecuritySchemeTransformer>());

                builder.Services.AddHttpContextAccessor();
                builder.Services.AddScoped<ICurrentUserService, CurrentUserService>();
                builder.Services.AddSingleton(TimeProvider.System);

                builder.Services.AddIdentity<AppUser, IdentityRole>(opt =>
                {
                    opt.Password.RequiredLength = 10;
                    opt.Password.RequireNonAlphanumeric = true;
                    opt.Password.RequiredUniqueChars = 4;
                    opt.Password.RequireUppercase = true;
                    opt.Password.RequireLowercase = true;
                    opt.Password.RequireDigit = true;

                    opt.User.RequireUniqueEmail = true;

                    opt.Lockout.AllowedForNewUsers = true;
                    opt.Lockout.MaxFailedAccessAttempts = 5;
                    opt.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);

                    opt.Tokens.PasswordResetTokenProvider = PasswordResetTokenProvider.ProviderName;
                }).AddEntityFrameworkStores<AppDbContext>().AddDefaultTokenProviders()
                .AddTokenProvider<PasswordResetTokenProvider>(PasswordResetTokenProvider.ProviderName);

                builder.Services.AddJwtAuthentication(builder.Configuration);
                builder.Services.AddAuthorization();

                builder.Services.AddOptions<CardLimitOptions>()
                    .Bind(builder.Configuration.GetSection(CardLimitOptions.SectionName))
                    .ValidateDataAnnotations()
                    .ValidateOnStart();

                builder.Services.AddOptions<CardEncryptionOptions>()
                    .Bind(builder.Configuration.GetSection("CardEncryption"))
                    .ValidateDataAnnotations()
                    .ValidateOnStart();

                builder.Services.AddOptions<EmailOptions>()
                    .Bind(builder.Configuration.GetSection(EmailOptions.SectionName))
                    .PostConfigure<IHostEnvironment>((options, environment) =>
                    {
                        if (!environment.IsDevelopment())
                            return;

                        options.Provider ??= EmailProvider.File;
                        if (string.IsNullOrWhiteSpace(options.WebsiteUrl))
                            options.WebsiteUrl = "https://localhost:7088";
                    })
                    .ValidateOnStart();

                builder.Services.AddBankRateLimiting();
                builder.Services.AddTrustedForwardedHeaders(builder.Configuration);

                var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
                if (string.IsNullOrWhiteSpace(connectionString))
                    throw new InvalidOperationException(
                        "ConnectionStrings:DefaultConnection is not configured. Use user-secrets (Development) or an environment variable (Production).");

                builder.Services.AddRepositories(connectionString);
                builder.Services.AddServices();

                var app = builder.Build();

                app.UseForwardedHeaders();

                app.UseSerilogRequestLogging(options =>
                {
                    options.EnrichDiagnosticContext = (diagnosticContext, httpContext) =>
                    {
                        diagnosticContext.Set("UserId",
                            httpContext.User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "anonymous");
                    };
                });

                app.UseMiddleware<ExceptionHandlingMiddleware>();

                if (app.Environment.IsDevelopment())
                {
                    app.MapOpenApi();
                    app.UseSwaggerUI(options => options.SwaggerEndpoint("/openapi/v1.json", "BankingSystem v1"));
                }
                else
                {
                    app.UseHsts();
                }

                app.UseHttpsRedirection();
                app.UseCors("Frontend");

                app.UseAuthentication();
                app.UseRateLimiter();
                app.UseMiddleware<LogUserContextMiddleware>();
                app.UseAuthorization();

                app.MapControllers();

                await app.InitializeAsync();

                await app.RunAsync();
            }
            catch (Exception ex) when (ex is not HostAbortedException)
            {
                Log.Fatal(ex, "Application terminated unexpectedly");
                Environment.ExitCode = 1;
            }
            finally
            {
                Log.CloseAndFlush();
            }
        }
    }
}