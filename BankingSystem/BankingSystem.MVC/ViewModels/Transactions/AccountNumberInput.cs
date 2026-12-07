namespace BankingSystem.MVC.ViewModels.Transactions
{
    public static class AccountNumberInput
    {
        private const int Length = 10;

        public static bool TryParse(string? input, out string digits)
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
