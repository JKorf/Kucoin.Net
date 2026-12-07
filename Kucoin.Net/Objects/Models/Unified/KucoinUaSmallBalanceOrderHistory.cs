namespace Kucoin.Net.Objects.Models.Unified
{
    /// <summary>
    /// Page of small-balance conversion orders
    /// </summary>
    public record KucoinUaSmallBalanceOrderHistory
    {
        /// <summary>
        /// ["<c>currentPage</c>"] Current page number
        /// </summary>
        [JsonPropertyName("currentPage")]
        public int CurrentPage { get; set; }
        /// <summary>
        /// ["<c>pageSize</c>"] Number of results per page
        /// </summary>
        [JsonPropertyName("pageSize")]
        public int PageSize { get; set; }
        /// <summary>
        /// ["<c>totalNum</c>"] Total number of orders
        /// </summary>
        [JsonPropertyName("totalNum")]
        public long TotalResults { get; set; }
        /// <summary>
        /// ["<c>totalPage</c>"] Total number of pages
        /// </summary>
        [JsonPropertyName("totalPage")]
        public int TotalPages { get; set; }
        /// <summary>
        /// ["<c>items</c>"] Orders on this page
        /// </summary>
        [JsonPropertyName("items")]
        public KucoinUaSmallBalanceOrder[] Items { get; set; } = [];
    }
}
