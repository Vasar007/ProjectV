using System;
using System.Collections.Generic;
using ProjectV.Models.Data;
using ProjectV.Models.Internal;

namespace ProjectV.Appraisers.Tests.Helpers.Generators.Appraisals
{
    internal sealed class AppraisalDataGenerator
    {
        public static AppraisalDataGenerator Instance { get; } = new();

        private AppraisalDataGenerator()
        {
        }

        public BasicInfo CreateItem(int voteCount, double voteAverage)
        {
            return new BasicInfo(thingId: 1, title: "Item", voteCount: voteCount, voteAverage: voteAverage);
        }

        public IReadOnlyList<BasicInfo> GenerateItems(int count)
        {
            var random = new Random(42);
            var items = new List<BasicInfo>(count);
            for (int id = 1; id <= count; id++)
            {
                var item = new BasicInfo(
                    thingId: id,
                    title: $"Item {id}",
                    voteCount: random.Next(1, 100000),
                    voteAverage: random.NextDouble() * 10
                );
                items.Add(item);
            }

            return items;
        }

        public TmdbMovieInfo CreateTmdbMovie(int voteCount, double voteAverage, double popularity)
        {
            return new TmdbMovieInfo(
                thingId: 2,
                title: "TMDb movie",
                voteCount: voteCount,
                voteAverage: voteAverage,
                overview: "A mystery",
                releaseDate: new DateTime(2010, 7, 16),
                popularity: popularity,
                adult: false,
                genreIds: new[] { 28 },
                posterPath: "/movie.jpg"
            );
        }

        public OmdbMovieInfo CreateOmdbMovie(int voteCount, double voteAverage, int metascore)
        {
            return new OmdbMovieInfo(
                thingId: 3,
                title: "OMDb movie",
                voteCount: voteCount,
                voteAverage: voteAverage,
                overview: "A comedy",
                releaseDate: new DateTime(2005, 4, 28),
                metascore: metascore,
                rated: "PG",
                genreIds: new[] { "Comedy" },
                posterPath: "/poster.jpg"
            );
        }

        public SteamGameInfo CreateSteamGame(int discountPercent, double initialPrice, decimal finalPrice)
        {
            // The Steam mapper stores the discount and original price in the vote fields.
            return new SteamGameInfo(
                thingId: 4,
                title: "Steam game",
                voteCount: discountPercent,
                voteAverage: initialPrice,
                overview: "A puzzle",
                releaseDate: new DateTime(2015, 3, 10),
                price: finalPrice,
                requiredAge: 0,
                genreIds: new[] { 2 },
                posterPath: "/game.jpg"
            );
        }

        public RawDataContainer CreateVoteCountData(IReadOnlyList<BasicInfo> items)
        {
            var data = new RawDataContainer(items);
            data.AddParameter(
                nameof(BasicInfo.VoteCount),
                MinMaxDenominator.CreateForCollection(items, item => item.VoteCount)
            );
            return data;
        }

        public RawDataContainer CreateVoteData(IReadOnlyList<BasicInfo> items)
        {
            var data = CreateVoteCountData(items);
            data.AddParameter(
                nameof(BasicInfo.VoteAverage),
                MinMaxDenominator.CreateForCollection(items, item => item.VoteAverage)
            );
            return data;
        }
    }
}
