namespace BankingSystem.MVC.Services.ApiClients.Models
{
    public record UserResponse(string AppUserId, string FullName, string Email, string PhoneNumber, DateTime Birthday);

    public record PagedResponse<T>(List<T> Items, int Page, int PageSize, int TotalCount, int TotalPages);

    public record DepositRequest(int AccountId, decimal Amount, string? Description);

    public record SetDailyLimitRequest(decimal DailyLimit, uint RowVersion);
}
