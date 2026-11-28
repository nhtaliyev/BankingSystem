using System.Globalization;

namespace BankingSystem.MVC.Services.Portfolio
{
    public enum EndpointKind
    {
        Account,
        Card
    }

    public readonly record struct TransferEndpoint(EndpointKind Kind, int Id)
    {
        public string ToValue() => $"{(Kind == EndpointKind.Account ? 'A' : 'C')}:{Id}";

        public static bool TryParse(string? value, out TransferEndpoint endpoint)
        {
            endpoint = default;

            if (string.IsNullOrEmpty(value) || value.Length < 3 || value[1] != ':')
                return false;

            if (!int.TryParse(value.AsSpan(2), NumberStyles.None, CultureInfo.InvariantCulture, out var id) || id <= 0)
                return false;

            switch (value[0])
            {
                case 'A':
                    endpoint = new TransferEndpoint(EndpointKind.Account, id);
                    return true;
                case 'C':
                    endpoint = new TransferEndpoint(EndpointKind.Card, id);
                    return true;
                default:
                    return false;
            }
        }
    }
}
