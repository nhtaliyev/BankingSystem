namespace BankingSystem.MVC.Extensions
{
    public static class SecurityHeadersExtensions
    {
        // Adds browser-side protections to every response.
        public static IApplicationBuilder UseBankSecurityHeaders(this IApplicationBuilder app, bool isDevelopment)
        {
            // Hot reload and Browser Link talk to the dev server over a websocket: only allow that in Development.
            var connect = isDevelopment ? "connect-src 'self' ws://localhost:* wss://localhost:*; " : "connect-src 'self'; ";

            // What is allowed to load:
            //  - scripts: our own files, plus inline <script>. The views no longer need inline scripts (their behaviour is in wwwroot/js),
            //    so 'unsafe-inline' can go once no page adds one;
            //  - styles and fonts: only our own files (inline styles are still allowed);
            //  - never: plugins, other sites framing us, forms posting elsewhere, a changed <base>.
            var csp =
                "default-src 'self'; " +
                "script-src 'self' 'unsafe-inline'; " +
                "style-src 'self' 'unsafe-inline'; " +
                "font-src 'self'; " +
                "img-src 'self' data:; " +
                connect +
                "object-src 'none'; base-uri 'self'; form-action 'self'; frame-ancestors 'none'";

            return app.Use(async (context, next) =>
            {
                var headers = context.Response.Headers;

                headers["Content-Security-Policy"] = csp;
                headers["X-Content-Type-Options"] = "nosniff";                 
                headers["X-Frame-Options"] = "DENY";                           
                headers["Referrer-Policy"] = "strict-origin-when-cross-origin";
                headers["Permissions-Policy"] = "camera=(), microphone=(), geolocation=(), payment=()";
                headers["Cross-Origin-Opener-Policy"] = "same-origin";

                await next();
            });
        }
    }
}
