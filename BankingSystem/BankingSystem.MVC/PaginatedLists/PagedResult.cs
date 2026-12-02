namespace BankingSystem.MVC.PaginatedLists
{
    public interface IPagedInfo
    {
        int Page { get; }
        int TotalPages { get; }
        int TotalCount { get; }
        int FirstItem { get; }
        int LastItem { get; }
        bool HasPrevious { get; }
        bool HasNext { get; }
    }

    public class PagedResult<T> : IPagedInfo
    {
        public IReadOnlyList<T> Items { get; init; } = [];
        public int Page { get; init; } = 1;
        public int PageSize { get; init; }
        public int TotalCount { get; init; }

        public int TotalPages => PageSize > 0 ? (int)Math.Ceiling(TotalCount / (double)PageSize) : 0;
        public bool HasPrevious => Page > 1;
        public bool HasNext => Page < TotalPages;

        public int FirstItem => TotalCount == 0 ? 0 : (Page - 1) * PageSize + 1;
        public int LastItem => TotalCount == 0 ? 0 : FirstItem + Items.Count - 1;
    }
}
