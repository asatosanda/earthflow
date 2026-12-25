using System;
using System.Collections.Generic;

namespace Earthflow.Core
{
    /// <summary>Decides which tiles to download next. A failed tile is tried again after a growing wait.</summary>
    public sealed class DownloadQueue
    {
        const int Limit = 8, FailuresBeforeWarning = 4;
        const double FirstWait = 1, LongestWait = 30;

        readonly struct Failure
        {
            public readonly int Count;
            public readonly double RetryAt;

            public Failure(int count, double retryAt)
            {
                Count = count;
                RetryAt = retryAt;
            }
        }

        readonly HashSet<TileId> active = new HashSet<TileId>();
        readonly Dictionary<TileId, Failure> failed = new Dictionary<TileId, Failure>();
        int failuresInARow;

        public int Active => active.Count;
        /// <summary>True when several downloads in a row have failed.</summary>
        public bool ServiceDown => failuresInARow >= FailuresBeforeWarning;

        /// <summary>Picks the first wanted tile that can start now, and counts it as started.</summary>
        public bool TryStart(List<TileId> wanted, double now, out TileId next)
        {
            next = default;
            // With the service down, one request at a time is enough to notice that it is back.
            if (active.Count >= (ServiceDown ? 1 : Limit))
                return false;
            foreach (TileId id in wanted)
            {
                if (active.Contains(id) || failed.TryGetValue(id, out Failure failure) && now < failure.RetryAt)
                    continue;
                active.Add(id);
                next = id;
                return true;
            }
            return false;
        }

        public void Finished(TileId id)
        {
            active.Remove(id);
            // The service works again, so nothing needs to wait any longer.
            if (ServiceDown)
                failed.Clear();
            failed.Remove(id);
            failuresInARow = 0;
        }

        public void Failed(TileId id, double now)
        {
            active.Remove(id);
            failuresInARow++;
            int count = failed.TryGetValue(id, out Failure before) ? before.Count + 1 : 1;
            failed[id] = new Failure(count, now + Math.Min(LongestWait, FirstWait * Math.Pow(2, count - 1)));
        }
    }
}
