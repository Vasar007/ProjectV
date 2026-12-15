using ProjectV.Appraisers.Appraisals;
using ProjectV.Appraisers.Appraisals.Game.Steam;
using ProjectV.Appraisers.Appraisals.Movie.Omdb;
using ProjectV.Appraisers.Appraisals.Movie.Tmdb;
using ProjectV.Models.Data;

namespace ProjectV.Appraisers.Tests.Helpers
{
    internal sealed class UnpreparedAppraisals
    {
        public TmdbNormalizedAppraisal Tmdb { get; }
        public OmdbNormalizedAppraisal Omdb { get; }
        public SteamNormalizedAppraisal Steam { get; }
        public Appraiser<TmdbMovieInfo> TmdbAppraiser { get; }
        public Appraiser<OmdbMovieInfo> OmdbAppraiser { get; }
        public Appraiser<SteamGameInfo> SteamAppraiser { get; }

        public UnpreparedAppraisals()
        {
            var basic = new BasicAppraisalCommon();
            Tmdb = new TmdbNormalizedAppraisal(basic);
            Omdb = new OmdbNormalizedAppraisal(basic);
            Steam = new SteamNormalizedAppraisal(basic);
            TmdbAppraiser = new Appraiser<TmdbMovieInfo>(Tmdb);
            OmdbAppraiser = new Appraiser<OmdbMovieInfo>(Omdb);
            SteamAppraiser = new Appraiser<SteamGameInfo>(Steam);
        }
    }
}
