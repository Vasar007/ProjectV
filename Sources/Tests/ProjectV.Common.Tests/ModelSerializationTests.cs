using AwesomeAssertions;
using AwesomeAssertions.Execution;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using ProjectV.Json;
using ProjectV.Models.Data;
using Xunit;

namespace ProjectV.Common.Tests
{
    [Trait("Category", "Unit")]
    public sealed class ModelSerializationTests
    {
        private const int ThingId = 42;
        private const string Title = "Arrival \"Ω\"";
        private const int VoteCount = 100;
        private const double VoteAverage = 8.125;

        public ModelSerializationTests()
        {
        }

        #region BasicInfo Tests

        [Theory]
        [InlineData(Formatting.None, ThingId, Title, VoteCount, VoteAverage)]
        [InlineData(Formatting.Indented, ThingId, Title, VoteCount, VoteAverage)]
        [InlineData(Formatting.Indented, 0, "", 0, 0.0)]
        public void BasicInfo_RoundTrip_PreservesTheFieldsAndJsonNames(
            Formatting formatting,
            int thingId,
            string title,
            int voteCount,
            double voteAverage
        )
        {
            // Arrange.
            var item = CreateItem(thingId, title, voteCount, voteAverage);
            var settings = formatting == Formatting.Indented
                ? JsonHelper.DefaultSerializerSettings
                : new JsonSerializerSettings { Formatting = Formatting.None };

            // Act.
            string json = JsonConvert.SerializeObject(item, settings);
            BasicInfo? restored = JsonConvert.DeserializeObject<BasicInfo>(json, settings);

            // Assert.
            var fields = JObject.Parse(json);
            restored.Should().NotBeNull();
            using var scope = new AssertionScope();
            json.Contains('\n').Should().Be(formatting == Formatting.Indented);
            fields.Value<string>("Kind").Should().Be("BasicInfo");
            fields.Value<int?>("ThingId").Should().Be(thingId);
            fields.Value<string>("Title").Should().Be(title);
            fields.Value<int?>("VoteCount").Should().Be(voteCount);
            fields.Value<double?>("VoteAverage").Should().Be(voteAverage);
            restored!.ThingId.Should().Be(thingId);
            restored.Title.Should().Be(title);
            restored.VoteCount.Should().Be(voteCount);
            restored.VoteAverage.Should().Be(voteAverage);
        }

        #endregion

        #region Provider Tests

        [Fact]
        public void RoundTrip_MixedProviderRecords_PreservesEachKindAndItsFields()
        {
            // Arrange.
            const string json = """
                [
                  { "Kind": "TmdbMovieInfo", "Title": "Arrival", "Popularity": 13.75, "GenreIds": [18, 878] },
                  { "Kind": "OmdbMovieInfo", "Title": "Arrival", "Metascore": 81, "GenreIds": ["Drama"] },
                  { "Kind": "SteamGameInfo", "Title": "Portal", "Price": 9.75, "GenreIds": [1] }
                ]
                """;

            var expected = JArray.Parse(json);

            // Act.
            var records = JsonConvert.DeserializeObject<IDataType[]>(json, JsonHelper.DefaultSerializerSettings);
            string serialized = JsonConvert.SerializeObject(records, JsonHelper.DefaultSerializerSettings);

            // Assert.
            records.Should().NotBeNull().And.HaveCount(expected.Count);
            var tmdb = records![0].Should().BeOfType<TmdbMovieInfo>().Which;
            var omdb = records[1].Should().BeOfType<OmdbMovieInfo>().Which;
            var steam = records[2].Should().BeOfType<SteamGameInfo>().Which;
            var written = JArray.Parse(serialized);
            written.Count.Should().Be(expected.Count);
            using var scope = new AssertionScope();
            for (int i = 0; i < expected.Count; i++)
            {
                written[i].Value<string>("Kind").Should().Be(expected[i].Value<string>("Kind"));
            }

            tmdb.Popularity.Should().Be(expected[0].Value<double>("Popularity"));
            tmdb.GenreIds.Should().Equal(expected[0]["GenreIds"]!.Values<int>());
            omdb.Metascore.Should().Be(expected[1].Value<int>("Metascore"));
            omdb.GenreIds.Should().Equal(expected[1]["GenreIds"]!.Values<string>());
            steam.Price.Should().Be(expected[2].Value<decimal>("Price"));
        }

        #endregion

        #region Helper Methods

        private static BasicInfo CreateItem(int thingId, string title, int voteCount, double voteAverage)
        {
            return new BasicInfo(thingId, title, voteCount, voteAverage);
        }

        #endregion
    }
}
