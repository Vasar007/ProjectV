using System;
using System.Reflection;
using System.Threading.Tasks;
using AwesomeAssertions;
using AwesomeAssertions.Execution;
using ProjectV.Appraisers;
using ProjectV.Appraisers.Appraisals.Movie.Tmdb;
using ProjectV.Communication;
using ProjectV.Core.Tests.Helpers.Generators.Shells;
using ProjectV.Core.Tests.Helpers.Stubs.Communication;
using ProjectV.Core.Tests.Helpers.Stubs.Crawlers;
using ProjectV.Core.Tests.Helpers.Stubs.Outputters;
using ProjectV.IO.Input.WebService;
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
    public sealed class ShellRunTests : IDisposable
    {
        private const string InputName = "watchlist";
        private const string Query = "Orbit";
        private const double Popularity = 9.75;

        private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(15);

        // The public setter cannot restore a missing handler.
        private static readonly PropertyInfo Handler = typeof(GlobalMessageHandler).GetProperty(
            "MessageHandler",
            BindingFlags.Static | BindingFlags.NonPublic
        )!;

        private readonly object? _previousHandler;
        private readonly InputTransmitter _input = new([Query]);

        public ShellRunTests()
        {
            _previousHandler = Handler.GetValue(null);
            GlobalMessageHandler.SetMessageHangler(new StubMessageHandler());
        }

        public void Dispose()
        {
            Handler.SetValue(null, _previousHandler);
        }

        #region Run Tests

        [Fact]
        public async Task Run_WhenTheOutputAcceptsTheRating_SavesTheAppraisedMovieAndReturnsOk()
        {
            // Arrange.
            var movie = CreateMovie();
            var crawler = new StubMovieCrawler(() => movie);
            var output = new StubOutputter(accept: true);
            using var shell = CreateShell(crawler, output);

            // Act.
            var status = await shell.Run(InputName).WaitAsync(Timeout);

            // Assert.
            status.Should().Be(ServiceStatus.Ok);
            AssertSaveAttempt(crawler, output, movie);
        }

        [Fact]
        public async Task Run_WhenTheOutputRejectsTheRating_ReturnsOutputUnsaved()
        {
            // Arrange.
            var movie = CreateMovie();
            var crawler = new StubMovieCrawler(() => movie);
            var output = new StubOutputter(accept: false);
            using var shell = CreateShell(crawler, output);

            // Act.
            var status = await shell.Run(InputName).WaitAsync(Timeout);

            // Assert.
            status.Should().Be(ServiceStatus.OutputUnsaved);
            AssertSaveAttempt(crawler, output, movie);
        }

        [Fact]
        public async Task Run_WhenTheOnlyCrawlerFails_ReturnsErrorWithoutSaving()
        {
            // Arrange.
            var crawler = new StubMovieCrawler(() => throw new InvalidOperationException("Search failed."));
            var output = new StubOutputter(accept: true);
            using var shell = CreateShell(crawler, output);

            // Act.
            var status = await shell.Run(InputName).WaitAsync(Timeout);

            // Assert.
            using var scope = new AssertionScope();
            status.Should().Be(ServiceStatus.Error);
            crawler.Queries.Should().Equal(Query);
            output.Attempts.Should().BeEmpty();
        }

        #endregion

        #region Helper Methods

        private static TmdbMovieInfo CreateMovie()
        {
            return ShellDataGenerator.Instance.CreateMovie(title: "Orbit (2018)", popularity: Popularity);
        }

        private Shell CreateShell(StubMovieCrawler crawler, StubOutputter output)
        {
            var shell = ShellDataGenerator.Instance.CreateShell();
            shell.InputManager.Add(_input);
            shell.CrawlersManager.Add(crawler);
            shell.AppraisersManager.Add(new Appraiser<TmdbMovieInfo>(new TmdbCommonAppraisal()));
            shell.OutputManager.Add(output);
            return shell;
        }

        private void AssertSaveAttempt(StubMovieCrawler crawler, StubOutputter output, TmdbMovieInfo movie)
        {
            var attempt = output.Attempts.Should().ContainSingle().Which;
            var rating = attempt.Groups.Should().ContainSingle().Which.Should().ContainSingle().Which;
            using var scope = new AssertionScope();
            _input.StorageName.Should().Be(InputName);
            crawler.Queries.Should().Equal(Query);
            attempt.StorageName.Should().Be(ShellDataGenerator.DefaultOutputName);
            rating.DataHandler.Should().BeSameAs(movie);
            rating.RatingValue.Should().Be(Popularity);
        }

        #endregion
    }
}
