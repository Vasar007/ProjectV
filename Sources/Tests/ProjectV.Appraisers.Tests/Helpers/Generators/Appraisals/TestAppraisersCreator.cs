using System;
using ProjectV.Appraisers.Appraisals;
using ProjectV.Appraisers.Appraisals.Game.Steam;
using ProjectV.Appraisers.Appraisals.Movie.Omdb;
using ProjectV.Appraisers.Appraisals.Movie.Tmdb;
using ProjectV.Models.Data;
using ProjectV.Models.Internal;

namespace ProjectV.Appraisers.Tests.Helpers.Generators.Appraisals
{
    internal static class TestAppraisersCreator
    {
        public static AppraisersManager CreateManager()
        {
            return new AppraisersManager(outputResults: false);
        }

        public static IAppraisal<BasicInfo> CreateBasicAppraisal()
        {
            return new BasicAppraisalCommon();
        }

        public static IAppraiser CreateMovieAppraiser()
        {
            return new Appraiser<TmdbMovieInfo>(new TmdbCommonAppraisal());
        }

        public static IAppraiser CreateBasicAppraiser()
        {
            var appraisal = CreateBasicAppraisal();
            return new Appraiser<BasicInfo>(appraisal);
        }

        public static Appraiser<TmdbMovieInfo> CreatePreparedTmdbAppraiser(TmdbMovieInfo[] batch)
        {
            return CreatePreparedAppraiser(
                new TmdbNormalizedAppraisal(new BasicAppraisalNormalized()),
                batch,
                nameof(TmdbMovieInfo.Popularity),
                item => item.Popularity
            );
        }

        public static Appraiser<OmdbMovieInfo> CreatePreparedOmdbAppraiser(OmdbMovieInfo[] batch)
        {
            return CreatePreparedAppraiser(
                new OmdbNormalizedAppraisal(new BasicAppraisalNormalized()),
                batch,
                nameof(OmdbMovieInfo.Metascore),
                item => item.Metascore
            );
        }

        public static Appraiser<SteamGameInfo> CreatePreparedSteamAppraiser(SteamGameInfo[] batch)
        {
            return CreatePreparedAppraiser(
                new SteamNormalizedAppraisal(new BasicAppraisalNormalized()),
                batch,
                nameof(SteamGameInfo.Price),
                item => decimal.ToDouble(item.Price)
            );
        }

        private static Appraiser<T> CreatePreparedAppraiser<T>(
            IAppraisal<T> appraisal,
            T[] batch,
            string parameter,
            Func<T, double> selector
        ) where T : BasicInfo
        {
            var data = AppraisalDataGenerator.Instance.CreateVoteData(batch);
            data.AddParameter(parameter, MinMaxDenominator.CreateForCollection(batch, selector));
            appraisal.PrepareCalculation(data);
            return new Appraiser<T>(appraisal);
        }
    }
}
