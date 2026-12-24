namespace BankingSystem.MVC.Services.Http
{
    // Tells the API which visitor a call is made for, so its per-address limits do not treat the whole website as one client.
    public class ClientAddressHandler : DelegatingHandler
    {
        private readonly IHttpContextAccessor _httpContextAccessor;

        public ClientAddressHandler(IHttpContextAccessor httpContextAccessor)
        {
            _httpContextAccessor = httpContextAccessor;
        }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var address = _httpContextAccessor.HttpContext?.Connection.RemoteIpAddress;
            if (address is not null)
                request.Headers.TryAddWithoutValidation("X-Forwarded-For", address.ToString());

            return base.SendAsync(request, cancellationToken);
        }
    }
}
