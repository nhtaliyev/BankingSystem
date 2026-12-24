using Microsoft.AspNetCore.Authentication;
using System.Globalization;
using System.Net.Http.Headers;

namespace BankingSystem.MVC.Services.Http
{
    public class TokenHandler : DelegatingHandler
    {
        public const string RawClientName = "BankingApi.Raw";

        private const string RefreshedTokenItemKey = "BankingApi.RefreshedAccessToken";
        private static readonly TimeSpan RefreshWindow = TimeSpan.FromSeconds(60);

        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly TokenRefresher _refresher;

        public TokenHandler(
            IHttpContextAccessor httpContextAccessor,
            TokenRefresher refresher)
        {
            _httpContextAccessor = httpContextAccessor;
            _refresher = refresher;
        }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var context = _httpContextAccessor.HttpContext;

            if (context?.User.Identity?.IsAuthenticated == true)
            {
                var accessToken = await GetValidAccessTokenAsync(context, cancellationToken);
                if (!string.IsNullOrEmpty(accessToken))
                    request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
            }

            return await base.SendAsync(request, cancellationToken);
        }

        private async Task<string?> GetValidAccessTokenAsync(HttpContext context, CancellationToken cancellationToken)
        {
            if (context.Items[RefreshedTokenItemKey] is string refreshedToken)
                return refreshedToken;

            var accessToken = await context.GetTokenAsync("access_token");
            var refreshToken = await context.GetTokenAsync("refresh_token");
            var expiresRaw = await context.GetTokenAsync("expires_at");

            if (accessToken is null || refreshToken is null)
                return accessToken;

            var hasValidExpiry = DateTimeOffset.TryParse(
                expiresRaw, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var expiresAt);

            if (hasValidExpiry && expiresAt - DateTimeOffset.UtcNow > RefreshWindow)
                return accessToken;

            return await RefreshAsync(context, accessToken, refreshToken, cancellationToken) ?? accessToken;
        }

        private async Task<string?> RefreshAsync(HttpContext context, string accessToken, string refreshToken, CancellationToken cancellationToken)
        {
            var tokens = await _refresher.RefreshAsync(accessToken, refreshToken, cancellationToken);
            if (tokens is null)
                return null;

            var authResult = await context.AuthenticateAsync();
            if (!authResult.Succeeded || authResult.Properties is null || authResult.Principal is null)
                return null;

            authResult.Properties.UpdateTokenValue("access_token", tokens.AccessToken);
            authResult.Properties.UpdateTokenValue("refresh_token", tokens.RefreshToken);
            authResult.Properties.UpdateTokenValue("expires_at", tokens.ExpireDate.ToUniversalTime().ToString("o", CultureInfo.InvariantCulture));

            await context.SignInAsync(authResult.Principal, authResult.Properties);

            context.Items[RefreshedTokenItemKey] = tokens.AccessToken;
            return tokens.AccessToken;
        }
    }
}
