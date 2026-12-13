using System.Globalization;
using System.Threading.Tasks;
using AwesomeAssertions;
using AwesomeAssertions.Execution;
using ProjectV.ContractTests;
using WireMock.RequestBuilders;
using Xunit;

namespace ProjectV.TmdbService.Tests
{
    [Collection(nameof(ContractServer))]
    [Trait("Category", "Contract")]
    public sealed class TmdbContractTests
    {
        private const string SearchPath = "/3/search/movie";

        public TmdbContractTests()
        {
        }

        [Fact]
        public async Task TrySearchMovieAsync_MapsTheRequestedPageAndMovie()
        {
            // Arrange.
            const string title = "Synthetic Movie";
            const int pageNumber = 2;
            const int year = 2020;
            using var server = ContractServer.Start(
                Request.Create().UsingGet().WithPath(SearchPath)
                    .WithParam("query", title)
                    .WithParam("page", pageNumber.ToString(CultureInfo.InvariantCulture))
                    .WithParam("year", year.ToString(CultureInfo.InvariantCulture)),
                "search-movie-success.json"
            );
            using var client = CreateClient(server);

            // Act.
            var page = await client.TrySearchMovieAsync(title, page: pageNumber, year: year)
                .WaitAsync(ContractServer.Timeout);

            // Assert.
            server.AssertSingleMatch();
            page.Should().NotBeNull();
            var movie = page!.Results.Should().ContainSingle().Which;
            using var scope = new AssertionScope();
            page.Page.Should().Be(pageNumber);
            page.TotalPages.Should().Be(2);
            page.TotalResults.Should().Be(21);
            movie.ThingId.Should().Be(12345);
            movie.Title.Should().Be(title);
            movie.Popularity.Should().Be(12.5);
            movie.VoteCount.Should().Be(9876);
            movie.VoteAverage.Should().Be(7.5);
            movie.GenreIds.Should().Equal(28, 12);
            movie.PosterPath.Should().Be("/synthetic-poster.jpg");
        }

        [Fact]
        public async Task TrySearchMovieAsync_NoMatchesReturnsAnEmptyPage()
        {
            // Arrange.
            const string title = "missing";
            using var server = ContractServer.Start(
                Request.Create().UsingGet().WithPath(SearchPath).WithParam("query", title),
                "search-movie-empty.json"
            );
            using var client = CreateClient(server);

            // Act.
            var page = await client.TrySearchMovieAsync(title).WaitAsync(ContractServer.Timeout);

            // Assert.
            server.AssertSingleMatch();
            page.Should().NotBeNull();
            using var scope = new AssertionScope();
            page!.Results.Should().BeEmpty();
            page.Page.Should().Be(1);
            page.TotalPages.Should().Be(0);
            page.TotalResults.Should().Be(0);
        }

        [Fact]
        public async Task GetConfigAsync_MapsImageHostsAndDistinctSizeLists()
        {
            // Arrange.
            using var server = ContractServer.Start(
                Request.Create().UsingGet().WithPath("/3/configuration"),
                "configuration-success.json"
            );
            using var client = CreateClient(server);

            // Act.
            var images = await client.GetConfigAsync().WaitAsync(ContractServer.Timeout);

            // Assert.
            server.AssertSingleMatch();
            using var scope = new AssertionScope();
            images.BaseUrl.Should().Be("http://image.example.test/t/p/");
            images.SecureBaseUrl.Should().Be("https://image.example.test/t/p/");
            images.PosterSizes.Should().Equal("w92", "w154", "w185", "w342", "original");
            images.BackdropSizes.Should().Equal("w300", "w780", "original");
        }

        #region Helper Methods

        private static TmdbClient CreateClient(ContractServer server)
        {
            return new TmdbClient(
                apiKey: "test-key",
                useSsl: false,
                baseUrl: server.Address.Authority
            );
        }

        #endregion
    }
}
