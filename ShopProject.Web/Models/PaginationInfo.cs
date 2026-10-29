namespace ShopProject.Web.Models
{
    /// <summary>
    /// Represents pagination information for paged datasets
    /// </summary>
    public class PaginationInfo
    {
        public int PageNumber { get; set; } = 1;
        public int PageSize { get; set; } = 20;
        public int TotalItems { get; set; }
        public int TotalPages => (int)Math.Ceiling((decimal)TotalItems / PageSize);

        public bool HasPreviousPage => PageNumber > 1;
        public bool HasNextPage => PageNumber < TotalPages;

        public int StartItemNumber => (PageNumber - 1) * PageSize + 1;
        public int EndItemNumber => Math.Min(PageNumber * PageSize, TotalItems);
    }
}
