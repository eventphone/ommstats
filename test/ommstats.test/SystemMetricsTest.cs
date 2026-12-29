using System.Linq;
using mitelapi.Types;
using Xunit;

namespace eventphone.ommstats.test
{
    public class SystemMetricsTest
    {
        [Fact]
        public void MapsSeverityAndSkipsUnknown()
        {
            var health = SystemMetrics.GetHealth(new[]
            {
                new HealthType { Component = "sync", Severity = "OK" },
                new HealthType { Component = "sip", Severity = "Error" },
                new HealthType { Component = "future", Severity = "Unknown" },
                new HealthType { Component = "incomplete" },
            }).ToDictionary(x => x.Key, x => x.Value);
            Assert.Equal(2, health.Count);
            Assert.Equal(0, health["sync"]);
            Assert.Equal(3, health["sip"]);
        }

        [Fact]
        public void SendsOnlyCountersWithSum()
        {
            var counter = Assert.Single(SystemMetrics.GetCounters(new[]
            {
                new SysStatNameType { Id = 171, Name = "+STB:Loss of standby OMM", Sum = 0 },
                new SysStatNameType { Id = 118, Name = SystemMetrics.CallDuration },
            }));
            Assert.Equal("STB_Loss_of_standby_OMM", counter.Key);
            Assert.Equal(0, counter.Value);
        }
    }
}
