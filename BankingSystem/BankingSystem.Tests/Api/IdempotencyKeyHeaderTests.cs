using BankingSystem.Business.DTOs.AccountDTOs;
using BankingSystem.Business.DTOs.AuthDTOs;
using BankingSystem.Business.DTOs.TokenDtos;
using BankingSystem.Business.DTOs.TransactionDTOs;
using BankingSystem.Tests.Infrastructure;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace BankingSystem.Tests.Api
{
    public class IdempotencyKeyHeaderTests(BankDatabase database)
    {
        private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

        private static async Task<HttpResponseMessage> PostAsync(HttpClient client, string url, object body, string key)
        {
            var request = new HttpRequestMessage(HttpMethod.Post, url) { Content = JsonContent.Create(body) };
            request.Headers.Add("Idempotency-Key", key);
            return await client.SendAsync(request, Cancellation);
        }

        private static async Task<int> OpenAccountAsync(HttpClient client)
        {
            var response = await client.PostAsJsonAsync("/api/accounts", new { currency = 0 }, Cancellation);
            response.EnsureSuccessStatusCode();
            return (await response.Content.ReadFromJsonAsync<AccountGetDto>(Cancellation))!.Id;
        }

        [Fact]
        public async Task The_header_protects_deposits_and_transfers()
        {
            await using var api = new BankApi(database);
            var client = api.CreateClient();
            var login = await client.PostAsJsonAsync("/api/auth/login", new UserLoginDto(api.AdminEmail, api.AdminPassword, false), Cancellation);
            login.EnsureSuccessStatusCode();
            var token = (await login.Content.ReadFromJsonAsync<TokenResponseDto>(Cancellation))!.AccessToken;
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

            var from = await OpenAccountAsync(client);
            var to = await OpenAccountAsync(client);

            for (var i = 0; i < 2; i++)
            {
                var deposit = await PostAsync(client, "/api/transactions/deposit", new { accountId = from, amount = 100m }, "deposit-1");
                Assert.Equal(HttpStatusCode.Created, deposit.StatusCode);
            }

            object Transfer(decimal amount) => new { fromAccountId = from, toAccountId = to, amount, currency = 0 };

            var ids = new List<int>();
            for (var i = 0; i < 2; i++)
            {
                var transfer = await PostAsync(client, "/api/transactions/transfer", Transfer(60m), "transfer-1");
                Assert.Equal(HttpStatusCode.Created, transfer.StatusCode);
                ids.Add((await transfer.Content.ReadFromJsonAsync<TransactionGetDto>(Cancellation))!.Id);
            }
            Assert.Equal(ids[0], ids[1]);

            var different = await PostAsync(client, "/api/transactions/transfer", Transfer(5m), "transfer-1");
            Assert.Equal(HttpStatusCode.UnprocessableEntity, different.StatusCode);
            var problem = await different.Content.ReadFromJsonAsync<JsonElement>(Cancellation);
            Assert.Equal("idempotency_key_reused", problem.GetProperty("code").GetString());

            var account = await client.GetFromJsonAsync<AccountGetDto>($"/api/accounts/{from}", Cancellation);
            Assert.Equal(40m, account!.Balance);
        }
    }
}
