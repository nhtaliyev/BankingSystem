using BankingSystem.MVC.Services.ApiClients.Models;
using Microsoft.Extensions.Caching.Memory;
using System.Security.Cryptography;
using System.Text;

namespace BankingSystem.MVC.Services.Http
{
    // A refresh token works once. Tabs opened together all send the same cookie, so they share one refresh call and its
    // result; otherwise the first tab would use the token up and the others would be logged out.
    public class TokenRefresher
    {
        // Long enough for requests that left the browser before it received the new cookie.
        private static readonly TimeSpan ShareWindow = TimeSpan.FromSeconds(60);

        private readonly IHttpClientFactory _clientFactory;
        private readonly IMemoryCache _cache;
        private readonly ILogger<TokenRefresher> _logger;
        private readonly Lock _lock = new();

        public TokenRefresher(IHttpClientFactory clientFactory, IMemoryCache cache, ILogger<TokenRefresher> logger)
        {
            _clientFactory = clientFactory;
            _cache = cache;
            _logger = logger;
        }

        public async Task<TokenResponse?> RefreshAsync(string accessToken, string refreshToken, CancellationToken cancellationToken)
        {
            var key = "token-refresh:" + Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(refreshToken)));

            Task<TokenResponse?> refresh;
            lock (_lock)
            {
                if (!_cache.TryGetValue(key, out Task<TokenResponse?>? running) || running is null)
                {
                    // Not tied to the caller's cancellation token: other requests may be waiting for the same result.
                    running = CallApiAsync(accessToken, refreshToken);
                    _cache.Set(key, running, ShareWindow);
                }

                refresh = running;
            }

            var tokens = await refresh.WaitAsync(cancellationToken);
            if (tokens is null)
                _cache.Remove(key);

            return tokens;
        }

        private async Task<TokenResponse?> CallApiAsync(string accessToken, string refreshToken)
        {
            try
            {
                var client = _clientFactory.CreateClient(TokenHandler.RawClientName);
                using var response = await client.PostAsJsonAsync(
                    "api/auth/refresh", new RefreshRequest(accessToken, refreshToken));

                if (!response.IsSuccessStatusCode)
                {
                    _logger.LogInformation("Token refresh was rejected with status {StatusCode}", (int)response.StatusCode);
                    return null;
                }

                return await response.Content.ReadFromJsonAsync<TokenResponse>();
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
            {
                _logger.LogWarning(ex, "Token refresh failed because the API could not be reached");
                return null;
            }
        }
    }
}
