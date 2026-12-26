using Gridsum.DataflowEx;

namespace ProjectV.DataPipeline
{
    internal static class PipelineOptions
    {
        /// <summary>
        /// Limits of <see cref="DataflowOptions.Default" /> without its flow monitor.
        /// The monitor polls and logs each flow on a timer.
        /// </summary>
        public static DataflowOptions Default { get; } = new()
        {
            RecommendedCapacity = DataflowOptions.Default.RecommendedCapacity,
            RecommendedParallelismIfMultiThreaded = DataflowOptions.Default.RecommendedParallelismIfMultiThreaded,
        };
    }
}
