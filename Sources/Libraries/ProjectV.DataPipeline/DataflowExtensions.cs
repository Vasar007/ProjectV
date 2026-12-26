using System.Linq;
using System.Threading.Tasks.Dataflow;
using Gridsum.DataflowEx;

namespace ProjectV.DataPipeline
{
    internal static class DataflowExtensions
    {
        /// <summary>
        /// Lets a failed flow end. A block ignores a fault after its input is complete,
        /// so it waits for ever if a failed neighbor no longer reads its items.
        /// </summary>
        public static void DiscardWaitingItems(this Dataflow flow)
        {
            foreach (var source in flow.Blocks.OfType<ISourceBlock<object>>())
            {
                source.LinkTo(DataflowBlock.NullTarget<object>());
            }
        }
    }
}
