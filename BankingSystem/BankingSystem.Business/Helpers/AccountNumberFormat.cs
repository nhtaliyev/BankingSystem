namespace BankingSystem.Business.Helpers
{
    public static class AccountNumberFormat
    {
        public const int Length = 10;

        public static bool TryNormalize(string? input, out string digits)
        {
            digits = string.Empty;

            if (string.IsNullOrWhiteSpace(input))
                return false;

            var buffer = new List<char>(Length);
            foreach (var c in input)
            {
                if (c is ' ' or '-')
                    continue;

                if (c is < '0' or > '9')
                    return false;

                buffer.Add(c);
            }

            if (buffer.Count != Length)
                return false;

            digits = new string(buffer.ToArray());
            return true;
        }
    }
}
