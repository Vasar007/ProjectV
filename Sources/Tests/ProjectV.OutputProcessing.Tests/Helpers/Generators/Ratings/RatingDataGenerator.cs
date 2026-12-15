using System;
using ProjectV.Models.Data;
using ProjectV.Models.Internal;

namespace ProjectV.OutputProcessing.Tests.Helpers.Generators.Ratings
{
    internal sealed class RatingDataGenerator
    {
        public static RatingDataGenerator Instance { get; } = new();

        private RatingDataGenerator()
        {
        }

        public RatingDataContainer CreateRating(int id, double score, Guid ratingId)
        {
            // Reverse the vote order so that sorting by the wrong field changes the result.
            var item = new BasicInfo(id, $"Film {id}", 20, voteAverage: 10 - score);
            return new RatingDataContainer(item, score, ratingId);
        }
    }
}
