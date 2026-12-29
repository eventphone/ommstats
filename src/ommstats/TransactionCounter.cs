using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using mitelapi.Types;

namespace eventphone.ommstats
{
    /// <summary>
    /// Counts the DECT phone transactions per type and RFP since the start of the process.
    /// Transactions without RFP are ignored, the OMM provides the total numbers as system statistic.
    /// </summary>
    public class TransactionCounter
    {
        /// <summary>All types which can have an RFP</summary>
        private static readonly TransactionTypeType[] _types =
        {
            TransactionTypeType.LinkEstablish, TransactionTypeType.Release, TransactionTypeType.Establish,
            TransactionTypeType.ReleaseFromPP,
            TransactionTypeType.PPSetupRejected, TransactionTypeType.ComsRelease, TransactionTypeType.ComsEstablish,
            TransactionTypeType.SsFac, TransactionTypeType.SsRelease, TransactionTypeType.SsEstablish,
            TransactionTypeType.ConnHandover, TransactionTypeType.LocReg, TransactionTypeType.Detach,
        };

        private readonly ConcurrentDictionary<(int RfpId, TransactionTypeType Type), long> _counter =
            new ConcurrentDictionary<(int RfpId, TransactionTypeType Type), long>();

        public void Add(int? rfpId, TransactionTypeType type)
        {
            if (!rfpId.HasValue) return;
            _counter.AddOrUpdate((rfpId.Value, type), 1, (_, count) => count + 1);
        }

        /// <summary>
        /// Includes zeros, otherwise the first transaction would not be visible as an increase.
        /// </summary>
        public IEnumerable<KeyValuePair<string, double>> Get(int rfpId)
        {
            return _types
                .Select(x => new KeyValuePair<string, double>(x.ToString(), _counter.GetValueOrDefault((rfpId, x))));
        }
    }
}
