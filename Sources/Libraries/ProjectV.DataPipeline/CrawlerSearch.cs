using System;
using System.Collections.Generic;
using ProjectV.Models.Data;

namespace ProjectV.DataPipeline
{
    /// <summary>
    /// Search function, concurrency limit and optional filter applied in input order.
    /// </summary>
    internal sealed record CrawlerSearch(
        Func<string, IAsyncEnumerable<BasicInfo>> Start,
        int MaxParallelSearches = 1,
        Predicate<BasicInfo>? AcceptResult = null
    );
}
