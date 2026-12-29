using System.Collections.Generic;
using System.Linq;
using mitelapi.Types;

namespace eventphone.ommstats
{
    /// <summary>
    /// Combined status of an RFP. The values are stored in graphite, so don't renumber them.
    /// </summary>
    public enum RfpStatus
    {
        Disconnected = 0,
        /// <summary>connected, but not active because the software version doesn't match the OMM</summary>
        VersionMismatch = 1,
        /// <summary>connected, but not active because DECT is switched off in the configuration</summary>
        DectOff = 2,
        /// <summary>connected and DECT is switched on, but not active</summary>
        Inactive = 3,
        NotSynced = 4,
        Searching = 5,
        Synced = 6,
    }

    /// <summary>
    /// Converts the values reported by the OMM to metrics.
    /// </summary>
    public static class RfpMetrics
    {
        /// <summary>
        /// Maps the RFP id to the escaped name. RFPs without a name or with an ambiguous name are not included.
        /// </summary>
        public static Dictionary<int, string> GetNames(IEnumerable<RFPType> rfps)
        {
            var escaper = new GraphiteEscaper();
            return rfps
                .Where(x => x.Id.HasValue && !string.IsNullOrEmpty(x.Name))
                .GroupBy(x => escaper.Escape(x.Name)) //different names may be equal after escaping
                .Where(x => x.Count() == 1)
                .ToDictionary(x => x.Single().Id.Value, x => x.Key);
        }

        public static RfpStatus GetStatus(RFPType rfp)
        {
            if (!rfp.Connected.GetValueOrDefault()) return RfpStatus.Disconnected;
            switch (rfp.SyncState)
            {
                case RFPSyncStateType.Synced:
                    return RfpStatus.Synced;
                case RFPSyncStateType.Searching:
                    return RfpStatus.Searching;
                case RFPSyncStateType.NotSynced:
                    return RfpStatus.NotSynced;
            }
            //an RFP can be synced while dectOn is false, so only look for the reason if it is inactive
            if (rfp.VersionMismatch.GetValueOrDefault()) return RfpStatus.VersionMismatch;
            return rfp.DectOn.GetValueOrDefault() ? RfpStatus.Inactive : RfpStatus.DectOff;
        }

        /// <summary>
        /// Whether the changed attributes of an event can affect <see cref="GetStatus"/>
        /// </summary>
        public static bool AffectsStatus(RFPType changes)
        {
            return changes.Connected.HasValue || changes.DectOn.HasValue || changes.SyncState.HasValue || changes.VersionMismatch.HasValue;
        }

        /// <summary>
        /// Number of DECT phones with active call control per RFP
        /// </summary>
        public static Dictionary<int, int> GetCalls(IEnumerable<LastPPActionType> active)
        {
            return active
                .Where(x => x.TransactionType == TransactionTypeType.Cc && x.RfpId.HasValue)
                .GroupBy(x => x.RfpId.Value)
                .ToDictionary(x => x.Key, x => x.Count());
        }
    }
}
