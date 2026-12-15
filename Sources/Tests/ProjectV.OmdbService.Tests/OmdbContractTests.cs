using System;
using System.Globalization;
using System.Threading.Tasks;
using AwesomeAssertions;
using AwesomeAssertions.Execution;
using ProjectV.ContractTests;
using ProjectV.Models.Data;
using ProjectV.OmdbService.Tests.TestCases;
using ProjectV.Tests.Cases;
using WireMock.RequestBuilders;
using Xunit;

namespace ProjectV.OmdbService.Tests
{
    [Collection(nameof(ContractServer))]
    [Trait("Category", "Contract")]
    public sealed class OmdbContractTests
    {
        private const string ApiKey = "test-key";

        public OmdbContractTests()
        {
        }

        [Theory]
        [ClassData(typeof(MovieCultureCases))]
        public async Task TryGetItemByTitleAsync_MapsTheMovieAndParsesFormattedVotes(TestCase<MovieCulture> testCase)
        {
            // Arrange.
            var sample = testCase.Value;
            using var client = new OmdbClient(ApiKey);

            // Act.
            var movie = await GetMovieAsync(client, sample.Title, sample.Fixture, sample.Culture);

            // Assert.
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
            using var client = new OmdbClient(ApiKey);
            var valid = MovieCultureCases.Grouped;

            // Act.
            var missing = await GetMovieAsync(client, "Upcoming Movie", fixture.Value, valid.Culture);
            var next = await GetMovieAsync(client, valid.Title, valid.Fixture, valid.Culture);

            // Assert.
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
            using var server = ContractServer.Start(
                Request.Create().UsingGet().WithPath("/").WithParam("t", title),
                "movie-by-title-not-found.json"
            );
            using var client = new OmdbClient(ApiKey);

            // Act.
            var movie = await client.TryGetItemByTitleAsync(title).WaitAsync(ContractServer.Timeout);

            // Assert.
            server.AssertSingleMatch();
            movie.Should().BeNull();
        }

        #region Helper Methods

        private static async Task<OmdbMovieInfo?> GetMovieAsync(
            OmdbClient client,
            string title,
            string fixture,
            string culture)
        {
            using var server = ContractServer.Start(
                Request.Create().UsingGet().WithPath("/").WithParam("t", title),
                fixture
            );
            // The server sets the invariant culture on startup and restores the original on disposal.
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(culture);
            var movie = await client.TryGetItemByTitleAsync(title).WaitAsync(ContractServer.Timeout);
            server.AssertSingleMatch();
            return movie;
        }

        #endregion
    }
}
