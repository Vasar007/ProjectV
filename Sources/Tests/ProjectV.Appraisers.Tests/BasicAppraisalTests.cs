using AwesomeAssertions;
using ProjectV.Appraisers.Tests.Helpers.Generators.Appraisals;
using ProjectV.Models.Data;
using Xunit;

namespace ProjectV.Appraisers.Tests
{
    [Trait("Category", "Unit")]
    public sealed class BasicAppraisalTests
    {
        public BasicAppraisalTests()
        {
        }

        [Fact]
        public void GetRatings_PreservesVoteAverageAndOriginalItem()
        {
            // Arrange.
            const double voteAverage = 8.25;
            var item = CreateBasicInfo(voteAverage);
            var appraiser = CreateAppraiser();

            // Act.
            var rating = appraiser.GetRatings(item, outputResults: false);

            // Assert.
            rating.RatingValue.Should().Be(voteAverage);
            rating.DataHandler.Should().BeSameAs(item);
        }

        private static IAppraiser CreateAppraiser()
        {
            return TestAppraisersCreator.CreateBasicAppraiser();
        }

        private static BasicInfo CreateBasicInfo(double voteAverage)
        {
            return new BasicInfo(thingId: 5, title: "Known", voteCount: 100, voteAverage: voteAverage);
        }
    }
}
