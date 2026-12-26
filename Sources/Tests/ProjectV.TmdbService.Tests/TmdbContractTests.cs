using System;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using AwesomeAssertions;
using AwesomeAssertions.Execution;
using ProjectV.ContractTests;
using ProjectV.TmdbService.Tests.Helpers;
using TMDbLib.Objects.Exceptions;
using Xunit;

namespace ProjectV.TmdbService.Tests
{
    [Collection(nameof(ContractServer))]
    [Trait("Category", "Contract")]
    public sealed class TmdbContractTests
    {
        public TmdbContractTests()
        {
        }

        #region TrySearchMovieAsync Tests

        [Fact]
        public async Task TrySearchMovieAsync_CanceledByCaller_PropagatesCancellation()
        {
            // Arrange.
            const string title = "Synthetic Movie";
            using var provider = TmdbFixture.ForSearch(title, "search-movie-success.json");
            var token = new CancellationToken(canceled: true);

            // Act.
            var search = () => provider.Client.TrySearchMovieAsync(title, cancellationToken: token);

            // Assert.
            await search.Should().ThrowAsync<OperationCanceledException>();
            provider.Server.StatusCodes.Should().BeEmpty();
        }

        [Fact]
        public async Task TrySearchMovieAsync_ServiceUnavailable_ReportsFailure()
        {
            // Arrange.
            const string title = "Synthetic Movie";
            using var provider = TmdbFixture.WithUnavailableSearch(title);

            // Act.
            var search = () => provider.Client.TrySearchMovieAsync(title).WaitAsync(ContractServer.Timeout);

            // Assert.
            await search.Should().ThrowAsync<TMDbServiceUnavailableException>();
            provider.Server.StatusCodes.Should().Equal(503);
        }

        [Fact]
        public async Task TrySearchMovieAsync_MapsTheRequestedPageAndMovie()
        {
            // Arrange.
            const string title = "Synthetic Movie";
            const int pageNumber = 2;
            const int year = 2020;
            using var provider = TmdbFixture.ForSearch(title, "search-movie-success.json", pageNumber, year);

            // Act.
            var page = await provider.Client.TrySearchMovieAsync(title, page: pageNumber, year: year)
                .WaitAsync(ContractServer.Timeout);

            // Assert.
            provider.Server.StatusCodes.Should().Equal(200);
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
            using var provider = TmdbFixture.ForSearch(title, "search-movie-empty.json");

            // Act.
            var page = await provider.Client.TrySearchMovieAsync(title).WaitAsync(ContractServer.Timeout);

            // Assert.
            provider.Server.StatusCodes.Should().Equal(200);
            page.Should().NotBeNull();
            using var scope = new AssertionScope();
            page!.Results.Should().BeEmpty();
            page.Page.Should().Be(1);
            page.TotalPages.Should().Be(0);
            page.TotalResults.Should().Be(0);
        }

        #endregion

        #region CreateClient Tests

        [Fact]
        public async Task CreateClient_SendsTheKeyOnlyOverHttps()
        {
            // Arrange.
            const string title = "Synthetic Movie";
            using var provider = TmdbFixture.ForSearch(title, "search-movie-success.json");
            using var client = TmdbClientFactory.CreateClient(TmdbFixture.ApiKey, maxRetryCount: 0);

            // Act.
            var search = () => client.TrySearchMovieAsync(title).WaitAsync(ContractServer.Timeout);

            // Assert.
            await search.Should().ThrowAsync<HttpRequestException>();
            provider.Server.Destinations.Should().NotBeEmpty();
            provider.Server.Destinations.Should().OnlyContain(
                address => address.GetLeftPart(UriPartial.Path) == "https://api.themoviedb.org/3/search/movie"
            );
        }

        #endregion

        #region GetConfigAsync Tests

        [Fact]
        public async Task GetConfigAsync_MapsImageHostsAndDistinctSizeLists()
        {
            // Arrange.
            using var provider = TmdbFixture.ForConfiguration();

            // Act.
            var images = await provider.Client.GetConfigAsync().WaitAsync(ContractServer.Timeout);

            // Assert.
            provider.Server.StatusCodes.Should().Equal(200);
            using var scope = new AssertionScope();
            images.BaseUrl.Should().Be("http://image.example.test/t/p/");
            images.SecureBaseUrl.Should().Be("https://image.example.test/t/p/");
            images.PosterSizes.Should().Equal("w92", "w154", "w185", "w342", "original");
            images.BackdropSizes.Should().Equal("w300", "w780", "original");
        }

        #endregion
    }
}
