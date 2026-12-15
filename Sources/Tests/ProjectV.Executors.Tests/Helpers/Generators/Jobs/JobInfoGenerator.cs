using System;
using ProjectV.Models.Internal.Jobs;

namespace ProjectV.Executors.Tests.Helpers.Generators.Jobs
{
    internal sealed class JobInfoGenerator
    {
        public static JobInfoGenerator Instance { get; } = new();

        private JobInfoGenerator()
        {
        }

        public JobInfo CreateJob()
        {
            var id = JobId.Wrap(Guid.Parse("71ebaac3-ff81-42b9-af2f-ef1112c53241"));
            return new JobInfo(id, "Ratings", state: 0, result: 0, config: "<job />");
        }
    }
}
