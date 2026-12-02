using BankingSystem.MVC.Services.ApiClients.Models;

namespace BankingSystem.MVC.PaginatedLists
{
    public static class PagedResponseExtensions
    {
        public static PagedResult<TOut> ToPagedResult<TIn, TOut>(this PagedResponse<TIn> response, Func<TIn, TOut> map) => new()
        {
            Items = response.Items.Select(map).ToList(),
            Page = response.Page,
            PageSize = response.PageSize,
            TotalCount = response.TotalCount
        };
    }
}
