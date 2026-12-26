using System;
using System.Threading.Tasks;
using AwesomeAssertions;
using AwesomeAssertions.Execution;
using ProjectV.Communication;
using ProjectV.Core.Tests.Helpers.Generators.Shells;
using ProjectV.Core.Tests.Helpers.Shells;
using ProjectV.Models.Data;
using ProjectV.Models.Internal;
using Xunit;

namespace ProjectV.Core.Tests.Scenarios
{
    [CollectionDefinition(nameof(GlobalMessageHandler), DisableParallelization = true)]
    public sealed class ShellRunCollection
    {
        public ShellRunCollection()
        {
        }
    }

    [Collection(nameof(GlobalMessageHandler))]
    [Trait("Category", "Integration")]
    public sealed class ShellRunTests
    {
        private const string InputName = "watchlist";
        private const string Query = "Orbit";
        private const double Popularity = 9.75;

        private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(15);

        public ShellRunTests()
        {
        }

        #region Run Tests

        [Fact]
        public async Task Run_WhenTheOmdbConnectionDrops_ReturnsErrorWithoutSaving()
        {
            // Arrange.
            var outage = new OmdbOutage();

            // Act.
            var status = await outage.RunAsync(Query, Timeout);

            // Assert.
            outage.Connections.Should().BePositive();
            status.Should().Be(ServiceStatus.Error);
            outage.Output.Attempts.Should().BeEmpty();
        }

        [Fact]
        public async Task Run_WhenTheOutputAcceptsTheRating_SavesTheAppraisedMovieAndReturnsOk()
        {
            // Arrange.
            var movie = CreateMovie();
            using var fixture = new ShellRunFixture(Query, movie, accept: true);

            // Act.
            var status = await fixture.Shell.Run(InputName).WaitAsync(Timeout);

            // Assert.
            status.Should().Be(ServiceStatus.Ok);
            AssertSaveAttempt(fixture, movie);
        }

        [Theory]
        [InlineData("")]
        [InlineData("  ")]
        public async Task Run_WithABlankStorageName_ReadsTheDefaultInput(string storageName)
        {
            // Arrange.
            using var fixture = new ShellRunFixture(Query, CreateMovie(), accept: true);

            // Act.
            var status = await fixture.Shell.Run(storageName).WaitAsync(Timeout);

            // Assert.
            status.Should().Be(ServiceStatus.Ok);
            fixture.Input.StorageName.Should().Be(ShellDataGenerator.DefaultInputName);
        }

        [Fact]
        public async Task Run_WhenTheOutputRejectsTheRating_ReturnsOutputUnsaved()
        {
            // Arrange.
            var movie = CreateMovie();
            using var fixture = new ShellRunFixture(Query, movie, accept: false);

            // Act.
            var status = await fixture.Shell.Run(InputName).WaitAsync(Timeout);

            // Assert.
            status.Should().Be(ServiceStatus.OutputUnsaved);
            AssertSaveAttempt(fixture, movie);
        }

        [Fact]
        public async Task Run_WhenTheOnlyCrawlerFails_ReturnsErrorWithoutSaving()
        {
            // Arrange.
            using var fixture = new ShellRunFixture(Query, new InvalidOperationException("Search failed."));

            // Act.
            var status = await fixture.Shell.Run(InputName).WaitAsync(Timeout);

            // Assert.
            using var scope = new AssertionScope();
            status.Should().Be(ServiceStatus.Error);
            fixture.Crawler.Queries.Should().Equal(Query);
            fixture.Output.Attempts.Should().BeEmpty();
        }

        [Theory]
        [InlineData(typeof(TaskCanceledException))]
        [InlineData(typeof(OperationCanceledException))]
        public async Task Run_WhenTheOnlyCrawlerIsCanceled_ReturnsErrorWithoutSaving(Type cancellation)
        {
            // Arrange.
            var failure = (Exception) Activator.CreateInstance(cancellation)!;
            using var fixture = new ShellRunFixture(Query, failure);

            // Act.
            var status = await fixture.Shell.Run(InputName).WaitAsync(Timeout);

            // Assert.
            using var scope = new AssertionScope();
            status.Should().Be(ServiceStatus.Error);
            fixture.Crawler.Queries.Should().Equal(Query);
            fixture.Output.Attempts.Should().BeEmpty();
        }

        #endregion

        #region Helper Methods

        private static TmdbMovieInfo CreateMovie()
        {
            return ShellDataGenerator.Instance.CreateMovie(title: "Orbit (2018)", popularity: Popularity);
        }

        private static void AssertSaveAttempt(ShellRunFixture fixture, TmdbMovieInfo movie)
        {
            var attempt = fixture.Output.Attempts.Should().ContainSingle().Which;
            var rating = attempt.Groups.Should().ContainSingle().Which.Should().ContainSingle().Which;
            using var scope = new AssertionScope();
            fixture.Input.StorageName.Should().Be(InputName);
            fixture.Crawler.Queries.Should().Equal(Query);
            attempt.StorageName.Should().Be(ShellDataGenerator.DefaultOutputName);
            rating.DataHandler.Should().BeSameAs(movie);
            rating.RatingValue.Should().Be(Popularity);
        }

        #endregion
    }
}
