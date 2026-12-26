using System;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using AwesomeAssertions;
using AwesomeAssertions.Execution;
using ProjectV.ContractTests;
using ProjectV.OmdbService.Tests.Helpers;
using ProjectV.OmdbService.Tests.TestCases;
using ProjectV.Tests.Cases;
using Xunit;

namespace ProjectV.OmdbService.Tests
{
    [Collection(nameof(ContractServer))]
    [Trait("Category", "Contract")]
    public sealed class OmdbContractTests
    {
        public OmdbContractTests()
        {
        }

        #region TryGetItemByTitleAsync Tests

        [Theory]
        [ClassData(typeof(MovieCultureCases))]
        public async Task TryGetItemByTitleAsync_MapsTheMovieAndParsesFormattedVotes(TestCase<MovieCulture> testCase)
        {
            // Arrange.
            var sample = testCase.Value;
            using var provider = new OmdbFixture(sample.Title, sample.Fixture, sample.Culture);

            // Act.
            var movie = await provider.Client.TryGetItemByTitleAsync(sample.Title).WaitAsync(ContractServer.Timeout);

            // Assert.
            provider.Server.StatusCodes.Should().Equal(200);
            movie.Should().NotBeNull();
            using var scope = new AssertionScope();
            movie!.ThingId.Should().Be(12345);
            movie.Title.Should().Be(sample.Title);
            movie.VoteCount.Should().Be(sample.VoteCount);
            movie.VoteAverage.Should().Be(7.5);
            movie.Metascore.Should().Be(sample.Metascore);
            movie.ReleaseDate.Should().Be(new DateTime(2020, 1, 15));
            movie.GenreIds.Should().Equal("Action", "Adventure");
        }

        [Theory]
        [ClassData(typeof(UnavailableMovieCases))]
        public async Task TryGetItemByTitleAsync_SkipsOnlyTheIncompleteMovie(TestCase<string> fixture)
        {
            // Arrange.
            const string upcoming = "Upcoming Movie";
            var valid = MovieCultureCases.Grouped;
            using var provider = new OmdbFixture(upcoming, fixture.Value, valid.Culture);

            // Act.
            var missing = await provider.Client.TryGetItemByTitleAsync(upcoming).WaitAsync(ContractServer.Timeout);
            provider.Server.StatusCodes.Should().Equal(200);
            provider.RequestsFor(upcoming).Should().Be(1);

            provider.AddMovie(valid.Title, valid.Fixture);
            var next = await provider.Client.TryGetItemByTitleAsync(valid.Title).WaitAsync(ContractServer.Timeout);

            // Assert.
            provider.Server.StatusCodes.Should().Equal(200, 200);
            provider.RequestsFor(upcoming).Should().Be(1);
            provider.RequestsFor(valid.Title).Should().Be(1);
            missing.Should().BeNull();
            next.Should().NotBeNull();
            using var scope = new AssertionScope();
            next!.Title.Should().Be(valid.Title);
            next.VoteCount.Should().Be(valid.VoteCount);
            next.VoteAverage.Should().Be(7.5);
        }

        [Fact]
        public async Task TryGetItemByTitleAsync_NegativeResponseReturnsNull()
        {
            // Arrange.
            const string title = "missing";
            using var provider = new OmdbFixture(title, "movie-by-title-not-found.json");

            // Act.
            var movie = await provider.Client.TryGetItemByTitleAsync(title).WaitAsync(ContractServer.Timeout);

            // Assert.
            provider.Server.StatusCodes.Should().Equal(200);
            movie.Should().BeNull();
        }

        [Theory]
        [ClassData(typeof(ReservedTitleCases))]
        public async Task TryGetItemByTitleAsync_TitleWithReservedCharacter_SendsTheWholeTitle(TestCase<string> testCase)
        {
            // Arrange.
            string title = testCase.Value;
            using var provider = new OmdbFixture(title, "movie-by-title-success.json");

            // Act.
            var movie = await provider.Client.TryGetItemByTitleAsync(title).WaitAsync(ContractServer.Timeout);

            // Assert.
            provider.Server.StatusCodes.Should().Equal(200);
            provider.RequestsFor(title).Should().Be(1);
            movie.Should().NotBeNull();
        }

        [Fact]
        public async Task TryGetItemByTitleAsync_RateLimited_ReportsFailureAndAllowsTheNextSearch()
        {
            // Arrange.
            const string title = "Limited";
            var next = MovieCultureCases.Grouped;
            using var provider = OmdbFixture.WithResponse(title, "{}", HttpStatusCode.TooManyRequests);
            provider.AddMovie(next.Title, next.Fixture);

            // Act.
            var search = () => provider.Client.TryGetItemByTitleAsync(title).WaitAsync(ContractServer.Timeout);

            // Assert.
            var failure = await search.Should().ThrowAsync<HttpRequestException>();
            failure.Which.StatusCode.Should().Be(HttpStatusCode.TooManyRequests);
            var movie = await provider.Client.TryGetItemByTitleAsync(next.Title).WaitAsync(ContractServer.Timeout);
            movie!.Title.Should().Be(next.Title);
            provider.Server.StatusCodes.Should().Equal(429, 200);
        }

        [Fact]
        public async Task TryGetItemByTitleAsync_QuotaErrorWithHttpSuccess_ReportsFailure()
        {
            // Arrange.
            const string title = "Limited";
            const string body = """{"Response":"False","Error":"Request limit reached!"}""";
            using var provider = OmdbFixture.WithResponse(title, body);

            // Act.
            var search = () => provider.Client.TryGetItemByTitleAsync(title).WaitAsync(ContractServer.Timeout);

            // Assert.
            await search.Should().ThrowAsync<HttpRequestException>();
            provider.Server.StatusCodes.Should().Equal(200);
        }

        [Fact]
        public async Task TryGetItemByTitleAsync_TruncatedReply_ReportsFailure()
        {
            // Arrange.
            const string title = "Incomplete";
            using var provider = OmdbFixture.WithResponse(title, "{\"Response\":\"True\",");

            // Act.
            var search = () => provider.Client.TryGetItemByTitleAsync(title).WaitAsync(ContractServer.Timeout);

            // Assert.
            await search.Should().ThrowAsync<HttpRequestException>();
            provider.Server.StatusCodes.Should().Equal(200);
        }

        [Fact]
        public async Task TryGetItemByTitleAsync_RejectedKey_LogsTheStatusWithoutTheKey()
        {
            // Arrange.
            const string title = "Synthetic Movie";
            using var provider = OmdbFixture.WithRejectedKey(title);
            using var log = new LogCapture();

            // Act.
            var search = () => provider.Client.TryGetItemByTitleAsync(title).WaitAsync(ContractServer.Timeout);

            // Assert.
            var failure = await search.Should().ThrowAsync<HttpRequestException>();
            failure.Which.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
            failure.Which.ToString().Should().NotContain(OmdbFixture.ApiKey);
            provider.Server.StatusCodes.Should().Equal(401);
            log.Lines.Should().Contain(line => line.StartsWith("Warn") && line.Contains("401"));
            log.Lines.Should().NotContain(line => line.Contains(OmdbFixture.ApiKey));
        }

        #endregion

        #region CreateClient Tests

        [Fact]
        public async Task CreateClient_SendsTheKeyOnlyOverHttps()
        {
            // Arrange.
            const string title = "Synthetic Movie";
            using var provider = new OmdbFixture(title, "movie-by-title-success.json");
            using var client = OmdbClientFactory.CreateClient(OmdbFixture.ApiKey);

            // Act.
            var search = () => client.TryGetItemByTitleAsync(title).WaitAsync(ContractServer.Timeout);

            // Assert.
            await search.Should().ThrowAsync<HttpRequestException>();
            provider.Server.Destinations.Should().NotBeEmpty();
            provider.Server.Destinations.Should().OnlyContain(
                address => address.GetLeftPart(UriPartial.Path) == "https://www.omdbapi.com/"
            );
        }

        #endregion
    }
}
