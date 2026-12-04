namespace BankingSystem.Business.Helpers
{
    // Rules for a card number typed by a person (e.g. as the destination of a transfer).
    public static class CardNumberFormat
    {
        private const int MinLength = 13;
        private const int MaxLength = 19;

        public static bool TryNormalize(string? input, out string digits)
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

            if (buffer.Count is < MinLength or > MaxLength)
                return false;

            digits = new string(buffer.ToArray());
            return true;
        }

        public static bool IsLuhnValid(string digits)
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
