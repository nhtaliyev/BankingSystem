using Microsoft.AspNetCore.HttpOverrides;

namespace BankingSystem.API.Extensions
{
    public static class ForwardedHeadersExtensions
    {
        // The website sends its visitor's address in X-Forwarded-For. The header is only believed when the request comes
        // from this machine or from a network listed in ForwardedHeaders:TrustedNetworks (for example "172.16.0.0/12").
        public static IServiceCollection AddTrustedForwardedHeaders(this IServiceCollection services, IConfiguration configuration)
        {
            var networks = configuration.GetSection("ForwardedHeaders:TrustedNetworks").Get<string[]>() ?? [];

            return services.Configure<ForwardedHeadersOptions>(options =>
            {
                options.ForwardedHeaders = ForwardedHeaders.XForwardedFor;

                foreach (var network in networks)
                    options.KnownIPNetworks.Add(System.Net.IPNetwork.Parse(network));
            });
        }
    }
}
