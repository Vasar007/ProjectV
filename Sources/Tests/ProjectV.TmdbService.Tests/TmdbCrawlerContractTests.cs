using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using Acolyte.Linq;
using AwesomeAssertions;
using ProjectV.ContractTests;
using ProjectV.Crawlers.Movie.Tmdb;
using WireMock.RequestBuilders;
using WireMock.ResponseBuilders;
using WireMock.Server;
using Xunit;

namespace ProjectV.TmdbService.Tests
{
    [Collection(nameof(ContractServer))]
    [Trait("Category", "Contract")]
    public sealed class TmdbCrawlerContractTests : IDisposable
    {
        private const string ConfigurationPath = "/3/configuration";
        private const string SearchPath = "/3/search/movie";

        private readonly FieldInfo _configuration = typeof(TmdbServiceConfiguration).GetField(
            "_configuration",
            BindingFlags.Static | BindingFlags.NonPublic
        ) ?? throw new MissingFieldException(nameof(TmdbServiceConfiguration), "_configuration");

        private readonly object? _previousConfiguration;

        public TmdbCrawlerContractTests()
        {
            _previousConfiguration = _configuration.GetValue(null);
            _configuration.SetValue(null, null);
        }

        public void Dispose()
        {
            _configuration.SetValue(null, _previousConfiguration);
        }

        #region GetResponse Tests

        [Fact]
        public async Task GetResponse_ReusesConfigurationAndSearchesEveryTitle()
        {
            // Arrange.
            const string title = "Synthetic Movie";
            const string partialTitle = "Synthetic";
            using var server = WireMockServer.Start("http://127.0.0.1:0");
            server.Given(Request.Create().UsingGet().WithPath(ConfigurationPath))
                .RespondWith(CreateResponse("configuration-success.json"));
            var fullSearch = Request.Create().UsingGet().WithPath(SearchPath).WithParam("query", title);
            var partialSearch = Request.Create().UsingGet().WithPath(SearchPath).WithParam("query", partialTitle);
            server.Given(fullSearch).RespondWith(CreateResponse("search-movie-success.json"));
            server.Given(partialSearch).RespondWith(CreateResponse("search-movie-success.json"));
            using var crawler = CreateCrawler(server);
            using var nextCrawler = CreateCrawler(server);

            // Act.
            var first = await crawler.GetResponse(title, false).AsEnumerableAsync().WaitAsync(ContractServer.Timeout);
            var duplicate = await crawler.GetResponse(partialTitle, false).AsEnumerableAsync().WaitAsync(ContractServer.Timeout);
            var next = await nextCrawler.GetResponse(title, false).AsEnumerableAsync().WaitAsync(ContractServer.Timeout);

            // Assert.
            server.LogEntries.Should().OnlyContain(entry => (int?) entry.ResponseMessage!.StatusCode == 200);
            server.FindLogEntries(fullSearch).Should().HaveCount(2);
            server.FindLogEntries(partialSearch).Should().ContainSingle();
            server.LogEntries.Count(entry => entry.RequestMessage!.Path == ConfigurationPath).Should().Be(1);
            TmdbServiceConfiguration.Configuration.SecureBaseUrl.Should().Be("https://image.example.test/t/p/");
            first.Should().ContainSingle().Which.Title.Should().Be(title);
            duplicate.Should().BeEmpty();
            next.Should().ContainSingle().Which.Title.Should().Be(title);
        }

        #endregion

        #region Helper Methods

        private static IResponseBuilder CreateResponse(string fixture)
        {
            var body = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", fixture));
            return Response.Create().WithStatusCode(200).WithHeader("Content-Type", "application/json").WithBody(body);
        }

        private static TmdbCrawler CreateCrawler(WireMockServer server)
        {
            // The crawler exposes no base URL. Replace its client before the first request.
            const string apiKey = "test-key";
            const string clientField = "_tmdbClient";
            var field = typeof(TmdbCrawler).GetField(
                clientField,
                BindingFlags.Instance | BindingFlags.NonPublic
            ) ?? throw new MissingFieldException(nameof(TmdbCrawler), clientField);

            var crawler = new TmdbCrawler(apiKey, maxRetryCount: 0);
            using var original = (ITmdbClient) field.GetValue(crawler)!;
            field.SetValue(crawler, new TmdbClient(apiKey, baseUrl: new Uri(server.Url!).Authority));
            return crawler;
        }

        #endregion
    }
}
