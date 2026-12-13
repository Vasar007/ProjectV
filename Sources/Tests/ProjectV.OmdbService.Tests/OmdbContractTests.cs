using System;
using System.Threading.Tasks;
using AwesomeAssertions;
using AwesomeAssertions.Execution;
using ProjectV.ContractTests;
using WireMock.RequestBuilders;
using Xunit;

namespace ProjectV.OmdbService.Tests
{
    [Collection(nameof(ContractServer))]
    [Trait("Category", "Contract")]
    public sealed class OmdbContractTests
    {
        [Fact]
        public async Task TryGetItemByTitleAsync_MapsTheMovieAndParsesFormattedVotes()
        {
            // Arrange.
            using var server = ContractServer.Start(
                Request.Create().UsingGet().WithPath("/").WithParam("t", "Synthetic Movie"),
                "movie-by-title-success.json"
            );
            using var client = new OmdbClient("test-key");

            // Act.
            var movie = await client.TryGetItemByTitleAsync("Synthetic Movie").WaitAsync(ContractServer.Timeout);

            // Assert.
            server.AssertSingleMatch();
            movie.Should().NotBeNull();
            using var scope = new AssertionScope();
            movie!.ThingId.Should().Be(12345);
            movie.Title.Should().Be("Synthetic Movie");
            movie.VoteCount.Should().Be(9876);
            movie.VoteAverage.Should().Be(7.5);
            movie.Metascore.Should().Be(75);
            movie.ReleaseDate.Should().Be(new DateTime(2020, 1, 15));
            movie.GenreIds.Should().Equal("Action", "Adventure");
        }

        [Fact]
        public async Task TryGetItemByTitleAsync_NegativeResponseReturnsNull()
        {
            // Arrange.
            using var server = ContractServer.Start(
                Request.Create().UsingGet().WithPath("/").WithParam("t", "missing"),
                "movie-by-title-not-found.json"
            );
            using var client = new OmdbClient("test-key");

            // Act.
            var movie = await client.TryGetItemByTitleAsync("missing").WaitAsync(ContractServer.Timeout);

            // Assert.
            server.AssertSingleMatch();
            movie.Should().BeNull();
        }
    }
}
