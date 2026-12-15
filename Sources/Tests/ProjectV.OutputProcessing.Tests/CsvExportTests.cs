using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using AwesomeAssertions;
using ProjectV.IO.Output.File;
using ProjectV.Models.Data;
using ProjectV.Models.Internal;
using ProjectV.Tests.Files;
using Xunit;

namespace ProjectV.OutputProcessing.Tests
{
    [Trait("Category", "Integration")]
    public sealed class CsvExportTests
    {
        public CsvExportTests()
        {
        }

        #region SaveResults Tests

        [Fact]
        public void SaveResults_EscapesQuotedTitlesAndPreservesTheSuppliedScoreOrder()
        {
            // Arrange.
            const string quotedTitle = "\"Crocodile\" Dundee, Part II";
            const string plainTitle = "Arrival";
            using var csv = new CsvTestScope(CultureInfo.GetCultureInfo("de-DE"));
            var writer = new LocalFileWriter();
            RatingDataContainer[][] ratings =
            [
                [CreateRating(1, quotedTitle, 8.5), CreateRating(2, plainTitle, 4.75)],
                [CreateRating(1, quotedTitle, 7.125)],
                [CreateRating(1, quotedTitle, 9.25)],
            ];

            // Act.
            bool saved = writer.SaveResults(ratings, csv.FilePath);

            // Assert.
            saved.Should().BeTrue();
            File.ReadAllLines(csv.FilePath).Should().Equal(
                "Thing Name,Rating Value",
                "\"\"\"Crocodile\"\" Dundee, Part II\",8.5| 7.125| 9.25",
                $"\"{plainTitle}\",4.75"
            );
        }

        #endregion

        #region StringToField Tests

        [Fact]
        public void StringToField_ReadsDecimalPointsWhenTheRegionUsesDecimalCommas()
        {
            // Arrange.
            using var csv = new CsvTestScope(CultureInfo.GetCultureInfo("de-DE"));
            var converter = new RatingValueConverter();

            // Act.
            var scores = converter.StringToField("6.25| 8.5");

            // Assert.
            scores.Should().BeAssignableTo<IList<double>>().Which.Should().Equal(6.25, 8.5);
        }

        #endregion

        #region Helper Methods

        private static RatingDataContainer CreateRating(int id, string title, double score)
        {
            var item = new BasicInfo(id, title, voteCount: 20, voteAverage: 5);
            return new RatingDataContainer(item, score, Guid.Empty);
        }

        #endregion
    }
}
