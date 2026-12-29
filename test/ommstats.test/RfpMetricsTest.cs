using System.Linq;
using mitelapi.Types;
using Xunit;

namespace eventphone.ommstats.test
{
    public class RfpMetricsTest
    {
        [Fact]
        public void SkipsAmbiguousAndMissingNames()
        {
            var names = RfpMetrics.GetNames(new[]
            {
                new RFPType { Id = 0, Name = "DECT 01" },
                new RFPType { Id = 1, Name = "Halle-1" },
                new RFPType { Id = 2, Name = "Halle_1" },
                new RFPType { Id = 3 },
            });
            Assert.Equal("DECT_01", Assert.Single(names).Value);
        }

        [Theory]
        [InlineData(null, true, RFPSyncStateType.Synced, false, RfpStatus.Disconnected)]
        [InlineData(false, true, RFPSyncStateType.Synced, false, RfpStatus.Disconnected)]
        [InlineData(true, true, RFPSyncStateType.Inactive, true, RfpStatus.VersionMismatch)]
        [InlineData(true, false, RFPSyncStateType.Inactive, false, RfpStatus.DectOff)]
        [InlineData(true, true, RFPSyncStateType.Inactive, false, RfpStatus.Inactive)]
        [InlineData(true, true, null, false, RfpStatus.Inactive)]
        [InlineData(true, true, RFPSyncStateType.NotSynced, false, RfpStatus.NotSynced)]
        [InlineData(true, true, RFPSyncStateType.Searching, false, RfpStatus.Searching)]
        [InlineData(true, false, RFPSyncStateType.Synced, false, RfpStatus.Synced)]
        public void CombinesStatus(bool? connected, bool? dectOn, RFPSyncStateType? syncState, bool? versionMismatch, RfpStatus expected)
        {
            var rfp = new RFPType { Connected = connected, DectOn = dectOn, SyncState = syncState, VersionMismatch = versionMismatch };
            Assert.Equal(expected, RfpMetrics.GetStatus(rfp));
        }

        [Fact]
        public void StatusIsOnlyAffectedByItsAttributes()
        {
            Assert.True(RfpMetrics.AffectsStatus(new RFPType { Id = 1, Connected = false }));
            Assert.True(RfpMetrics.AffectsStatus(new RFPType { Id = 1, SyncState = RFPSyncStateType.Searching }));
            Assert.False(RfpMetrics.AffectsStatus(new RFPType { Id = 1, NSyncRels = 3, DectRunning = true }));
            Assert.False(RfpMetrics.AffectsStatus(new RFPType { Id = 1, IpAddr = "192.0.2.1" }));
        }

        [Fact]
        public void CountsOnlyCallControlPerRfp()
        {
            var calls = RfpMetrics.GetCalls(new[]
            {
                new LastPPActionType { Ppn = 1, RfpId = 0, TransactionType = TransactionTypeType.Cc },
                new LastPPActionType { Ppn = 2, RfpId = 0, TransactionType = TransactionTypeType.Cc },
                new LastPPActionType { Ppn = 3, RfpId = 0, TransactionType = TransactionTypeType.Coms },
                new LastPPActionType { Ppn = 4, RfpId = 7, TransactionType = TransactionTypeType.Cc },
            });
            Assert.Equal(2, calls.Count);
            Assert.Equal(2, calls[0]);
            Assert.Equal(1, calls[7]);
        }

        [Fact]
        public void TransactionsAreCountedPerTypeAndRfpWithoutReset()
        {
            var counter = new TransactionCounter();
            counter.Add(0, TransactionTypeType.ConnHandover);
            counter.Add(0, TransactionTypeType.ConnHandover);
            counter.Add(1, TransactionTypeType.LocReg);
            counter.Add(null, TransactionTypeType.LocReg);
            for (var i = 0; i < 2; i++)
            {
                var rfp = counter.Get(0).ToDictionary(x => x.Key, x => x.Value);
                Assert.Equal(2, rfp["ConnHandover"]);
                Assert.Equal(0, rfp["LocReg"]);
                Assert.Equal(1, counter.Get(1).Single(x => x.Key == "LocReg").Value);
            }
        }
    }
}
