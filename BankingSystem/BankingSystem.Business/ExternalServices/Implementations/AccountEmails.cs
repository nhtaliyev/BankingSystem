using BankingSystem.Business.ExternalServices.Interfaces;
using BankingSystem.Core.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;
using System.Net;

namespace BankingSystem.Business.ExternalServices.Implementations
{
    public class AccountEmails : IAccountEmails
    {
        private static readonly TimeSpan Cooldown = TimeSpan.FromMinutes(1);

        private readonly UserManager<AppUser> _userManager;
        private readonly IEmailQueue _queue;
        private readonly IMemoryCache _cache;
        private readonly EmailOptions _options;

        public AccountEmails(
            UserManager<AppUser> userManager,
            IEmailQueue queue,
            IMemoryCache cache,
            IOptions<EmailOptions> options)
        {
            _userManager = userManager;
            _queue = queue;
            _cache = cache;
            _options = options.Value;
        }

        public async Task<bool> SendConfirmationLinkAsync(AppUser user)
        {
            if (!TryStartCooldown("confirm", user))
                return false;

            var token = await _userManager.GenerateEmailConfirmationTokenAsync(user);
            var link = Link("Auth/ConfirmEmail", ("userId", user.Id), ("token", token));

            _queue.Enqueue(Compose(user,
                subject: "Confirm your email address",
                paragraphs: ["Please confirm that this email address belongs to you. The link works for 24 hours."],
                button: ("Confirm email address", link),
                footer: "If you did not open an account with us, you can ignore this email."));

            return true;
        }

        public async Task<bool> SendPasswordResetLinkAsync(AppUser user)
        {
            if (!TryStartCooldown("reset", user))
                return false;

            var token = await _userManager.GeneratePasswordResetTokenAsync(user);
            var link = Link("Auth/ResetPassword", ("email", user.Email!), ("token", token));

            _queue.Enqueue(Compose(user,
                subject: "Reset your password",
                paragraphs: ["We received a request to reset your password. The link works for 1 hour and can be used once."],
                button: ("Choose a new password", link),
                footer: "If you did not ask for this, you can ignore this email. Your password has not changed."));

            return true;
        }

        public void SendPasswordChangedNotice(AppUser user) =>
            _queue.Enqueue(Compose(user,
                subject: "Your password was changed",
                paragraphs: ["The password of your account has just been changed, and you have been logged out on every device."],
                button: ("I did not do this: reset my password", Link("Auth/ForgotPassword")),
                footer: "If you made this change, there is nothing else to do."));

        private bool TryStartCooldown(string kind, AppUser user)
        {
            var key = $"account-email:{kind}:{user.Id}";
            if (_cache.TryGetValue(key, out _))
                return false;

            _cache.Set(key, true, Cooldown);
            return true;
        }

        private string Link(string path, params (string Name, string Value)[] query)
        {
            var url = $"{_options.WebsiteUrl.TrimEnd('/')}/{path}";
            return query.Length == 0
                ? url
                : url + "?" + string.Join("&", query.Select(q => $"{q.Name}={Uri.EscapeDataString(q.Value)}"));
        }

        private static EmailMessage Compose(
            AppUser user, string subject, string[] paragraphs, (string Text, string Url) button, string footer)
        {
            var greeting = $"Hello {user.FullName},";

            var text = string.Join("\n\n",
                [greeting, .. paragraphs, $"{button.Text}:\n{button.Url}", footer, "Banking System"]);

            static string E(string value) => WebUtility.HtmlEncode(value);

            var html =
                "<div style=\"font-family:Arial,Helvetica,sans-serif;font-size:15px;line-height:1.5;color:#1f2937;max-width:520px\">" +
                $"<p>{E(greeting)}</p>" +
                string.Concat(paragraphs.Select(p => $"<p>{E(p)}</p>")) +
                $"<p style=\"margin:24px 0\"><a href=\"{E(button.Url)}\" style=\"background:#1d4ed8;color:#ffffff;" +
                $"padding:12px 20px;border-radius:6px;text-decoration:none;display:inline-block\">{E(button.Text)}</a></p>" +
                $"<p style=\"color:#6b7280;font-size:13px\">{E(footer)}</p>" +
                "<p style=\"color:#6b7280;font-size:13px\">Banking System</p></div>";

            return new EmailMessage(user.Email!, user.FullName, subject, text, html);
        }
    }
}
