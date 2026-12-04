namespace BankingSystem.MVC.ViewModels.Transactions
{
    public static class CardNumberInput
    {
        public static bool TryParse(string? input, out string digits)
        {
            digits = string.Empty;

            if (string.IsNullOrWhiteSpace(input))
                return false;

            var buffer = new List<char>(input.Length);
            foreach (var c in input)
            {
                if (c is ' ' or '-')
                    continue;
                if (c is < '0' or > '9')
                    return false;
                buffer.Add(c);
            }

            if (buffer.Count is < 13 or > 19)
                return false;

            var candidate = new string(buffer.ToArray());
            if (!PassesLuhn(candidate))
                return false;

            digits = candidate;
            return true;
        }

        private static bool PassesLuhn(string digits)
        {
            var sum = 0;
            var doubleIt = false;

            for (var i = digits.Length - 1; i >= 0; i--)
            {
                var d = digits[i] - '0';
                if (doubleIt)
                {
                    d *= 2;
                    if (d > 9) d -= 9;
                }

                sum += d;
                doubleIt = !doubleIt;
            }

            return sum % 10 == 0;
        }
    }
}
