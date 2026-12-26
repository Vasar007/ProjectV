using System.Collections.Generic;
using System.Threading.Tasks;
using ProjectV.DataAccessLayer.Services.Basic;
using ProjectV.DataAccessLayer.Services.Jobs;
using ProjectV.Models.Internal.Jobs;

namespace ProjectV.ProcessingWebService.Tests.Helpers.Stubs.Jobs
{
    internal sealed class StubJobInfoService : InMemoryDataService<JobId, JobInfo>, IJobInfoService
    {
        public List<JobInfo> Added { get; } = [];
        public int Reads { get; private set; }

        public StubJobInfoService()
        {
        }

        public override Task<JobInfo?> FindByIdAsync(JobId id)
        {
            ++Reads;
            return base.FindByIdAsync(id);
        }

        public override Task<int> AddAsync(JobInfo info)
        {
            Added.Add(info);
            return base.AddAsync(info);
        }
    }
}
