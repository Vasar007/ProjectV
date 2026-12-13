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
        #region BasicInfo Tests

        [Theory]
        [InlineData(Formatting.None)]
        [InlineData(Formatting.Indented)]
        public void BasicInfo_RoundTrip_PreservesTheFieldsAndJsonNames(Formatting formatting)
        {
            // Arrange.
            var item = CreateItem();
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
            fields.Value<int>("ThingId").Should().Be(42);
            fields.Value<string>("Title").Should().Be("Arrival \"Ω\"");
            fields.Value<int>("VoteCount").Should().Be(100);
            fields.Value<double>("VoteAverage").Should().Be(8.125);
            restored!.ThingId.Should().Be(item.ThingId);
            restored.Title.Should().Be(item.Title);
            restored.VoteCount.Should().Be(item.VoteCount);
            restored.VoteAverage.Should().Be(item.VoteAverage);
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

            // Act.
            var records = JsonConvert.DeserializeObject<IDataType[]>(json, JsonHelper.DefaultSerializerSettings);
            string serialized = JsonConvert.SerializeObject(records, JsonHelper.DefaultSerializerSettings);

            // Assert.
            records.Should().NotBeNull().And.HaveCount(3);
            var tmdb = records![0].Should().BeOfType<TmdbMovieInfo>().Which;
            var omdb = records[1].Should().BeOfType<OmdbMovieInfo>().Which;
            var steam = records[2].Should().BeOfType<SteamGameInfo>().Which;
            var written = JArray.Parse(serialized);
            using var scope = new AssertionScope();
            written[0].Value<string>("Kind").Should().Be("TmdbMovieInfo");
            written[1].Value<string>("Kind").Should().Be("OmdbMovieInfo");
            written[2].Value<string>("Kind").Should().Be("SteamGameInfo");
            tmdb.Popularity.Should().Be(13.75);
            tmdb.GenreIds.Should().Equal(18, 878);
            omdb.Metascore.Should().Be(81);
            omdb.GenreIds.Should().Equal("Drama");
            steam.Price.Should().Be(9.75m);
        }

        #endregion

        #region Helper Methods

        private static BasicInfo CreateItem()
        {
            return new BasicInfo(thingId: 42, title: "Arrival \"Ω\"", voteCount: 100, voteAverage: 8.125);
        }

        #endregion
    }
}
