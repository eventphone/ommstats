using System.Collections.Generic;
using System.Linq;
using mitelapi.Types;

namespace eventphone.ommstats
{
    /// <summary>
    /// Converts the values which are reported for the whole OMM.
    /// </summary>
    public static class SystemMetrics
    {
        /// <summary>
        /// The only minmax counter which is sent
        /// </summary>
        public const string CallDuration = "DLC: Call duration";

        /// <summary>
        /// The values are stored in graphite, so don't renumber them.
        /// </summary>
        private static readonly Dictionary<string, int> _severities = new Dictionary<string, int>
        {
            {"OK", 0},
            {"Idle", 1},
            {"Warning", 2},
            {"Error", 3},
        };

        public static IEnumerable<KeyValuePair<string, double>> GetHealth(IEnumerable<HealthType> health)
        {
            var escaper = new GraphiteEscaper();
            return health
                .Where(x => x.Component != null && x.Severity != null && _severities.ContainsKey(x.Severity))
                .Select(x => new KeyValuePair<string, double>(escaper.Escape(x.Component), _severities[x.Severity]));
        }

        /// <summary>
        /// Only occurrence counters have a sum, minmax counters have to be requested one by one.
        /// </summary>
        public static IEnumerable<KeyValuePair<string, double>> GetCounters(IEnumerable<SysStatNameType> counters)
        {
            return counters
                .Where(x => x.Sum.HasValue)
                .Select(x => new KeyValuePair<string, double>(GetName(x.Name), x.Sum.Value));
        }

        public static string GetName(string counter)
        {
            //some names start with a +
            return new GraphiteEscaper().Escape(counter).TrimStart('_');
        }
    }
}
