namespace BankingSystem.Business.PaginatedLists
{
    public static class Paging
    {
        private const int MaxPageSize = 100;

        public static int NormalizeSize(int pageSize, int defaultSize) =>
            pageSize is < 1 or > MaxPageSize ? defaultSize : pageSize;

        // A page past the end becomes the last page, which also keeps the row offset from overflowing.
        public static int NormalizePage(int page, int pageSize, int totalCount)
        {
            var lastPage = Math.Max(1, (int)Math.Ceiling(totalCount / (double)pageSize));
            return Math.Clamp(page, 1, lastPage);
        }
    }
}
