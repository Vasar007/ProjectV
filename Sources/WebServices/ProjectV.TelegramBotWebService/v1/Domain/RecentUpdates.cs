using System.Collections.Generic;

namespace ProjectV.TelegramBotWebService.v1.Domain
{
    /// <summary>
    /// Remembers the identifiers of the last updates. Telegram sends an update again if the
    /// webhook does not answer in time.
    /// </summary>
    internal sealed class RecentUpdates
    {
        private const int Capacity = 1000;

        private readonly object _syncRoot = new();
        private readonly HashSet<int> _known = new();
        private readonly Queue<int> _order = new();


        public RecentUpdates()
        {
        }

        /// <summary>
        /// Adds the identifier. Returns <c>false</c> if the update already arrived.
        /// </summary>
        public bool TryAdd(int updateId)
        {
            lock (_syncRoot)
            {
                if (!_known.Add(updateId)) return false;

                _order.Enqueue(updateId);
                if (_order.Count > Capacity)
                {
                    _known.Remove(_order.Dequeue());
                }

                return true;
            }
        }
    }
}
