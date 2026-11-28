namespace BankingSystem.MVC.Services.Http
{
    public static class ApiExceptionExtensions
    {
        public static string ToDisplayMessage(this ApiException exception)
        {
            if (exception.Errors.Count == 0)
                return exception.Message;

            return string.Join(" ", exception.Errors.SelectMany(e => e.Value));
        }
    }
}
