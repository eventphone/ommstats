using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net.Security;
using System.Net.Sockets;
using System.Security.Cryptography.X509Certificates;
using System.Threading;
using System.Threading.Channels;
using System.Threading.Tasks;
using mitelapi;
using mitelapi.Events;
using mitelapi.Messages;
using mitelapi.Types;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace eventphone.ommstats
{
    class Program:IDisposable
    {
        private readonly OmmClient _client;
        private RFPStatNameType[] _statNames;
        private IRfpSummary _rfpSummary;
        private IPPDevSummary _ppSummary;
        private IPPUserSummary _userSummary;
        private Dictionary<int, string> _rfpNames;
        private readonly Channel<BaseEvent> _events = Channel.CreateUnbounded<BaseEvent>();
        private readonly TransactionCounter _transactions = new TransactionCounter();
        private readonly string _graphiteHost;
        private readonly int _graphitePort;
        private readonly string _username;
        private readonly string _password;
        private readonly long _interval;
        private static ILoggerFactory _loggerFactory;
        private readonly ILogger<OmmClient> _ommLogger;
        private readonly ILogger _logger;

        static async Task Main(string[] args)
        {
            var configuration = new ConfigurationBuilder()
                .AddJsonFile("appsettings.json", optional: false)
                .AddJsonFile($"appsettings.{Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT")}.json", optional: true)
                .Build();

            var serviceCollection = new ServiceCollection()
                .AddLogging(o => o.AddConfiguration(configuration.GetSection("Logging"))
                    .AddConsole()
                    .AddDebug());
            var provider = serviceCollection.BuildServiceProvider();
            _loggerFactory = provider.GetRequiredService<ILoggerFactory>();

            var ommHost = configuration.GetValue<string>("Hostname");
            var ommPort = configuration.GetValue<int>("Port");
            var username = configuration.GetValue<string>("Username");
            var password = configuration.GetValue<string>("Password");
            var graphiteHost = configuration.GetValue<string>("GraphiteHost");
            var graphitePort = configuration.GetValue<int>("GraphitePort");
            var interval = configuration.GetValue<long>("Interval");

            using (var instance = new Program(ommHost, ommPort, username, password, graphiteHost, graphitePort, interval))
            {
                using (var cts = new CancellationTokenSource())
                {
                    var logger = _loggerFactory.CreateLogger("OmmStats");
                    Console.CancelKeyPress += Cancelled;
                    try
                    {
                        await instance.RunAsync(cts.Token);
                    }
                    catch (TaskCanceledException)
                    {
                    }
                    catch (OperationCanceledException)
                    {
                    }
                    catch (SocketException ex)
                    {
                        logger.LogError(ex, "Connection error while executing OmmStats");
                    }
                    catch (Exception ex)
                    {
                        logger.LogError(ex, "Error while executing OmmStats");
                        throw;
                    }
                    Console.CancelKeyPress -= Cancelled;
                    if (!cts.IsCancellationRequested)
                    {
                        try
                        {
                            cts.Cancel();
                        }
                        catch
                        {
                            //don't care, something else failed before
                        }
                    }
                    void Cancelled(object s, ConsoleCancelEventArgs e)
                    {
                        logger.LogInformation("stopping...");
                        e.Cancel = true;
                        cts.Cancel();
                    }
                }
            }
        }

        private Program(string ommHost, int ommPort, string username, string password, string graphiteHost, int graphitePort, long interval)
        {
            _client = new MitelClient(ommHost, ommPort);
            _username = username;
            _password = password;
            _graphiteHost = graphiteHost;
            _graphitePort = graphitePort;
            _interval = interval;

            _logger = _loggerFactory.CreateLogger("OmmStats");
            _ommLogger = _loggerFactory.CreateLogger<OmmClient>();
            _client.MessageLog += Log;
        }

        private void Log(object sender, LogMessageEventArgs e)
        {
            var prefix = e.Direction == MessageDirection.In ? "<OMM: " : ">OMM:";
            _ommLogger.LogDebug(prefix + e.Message);
        }

        private async Task RunAsync(CancellationToken cancellationToken)
        {
            await _client.LoginAsync(_username, _password, cancellationToken: cancellationToken);
            var statNamesTask = _client.GetRFPStatisticConfigAsync(cancellationToken);
            await _client.SubscribeAsync(new[]
            {
                new SubscribeCmdType(EventType.RFPSummary), 
                new SubscribeCmdType(EventType.PPDevSummary),
                new SubscribeCmdType(EventType.PPUserSummary),
                new SubscribeCmdType(EventType.RFPState) {RfpId = -1},
                new SubscribeCmdType(EventType.RFPIpQuality) {RfpId = -1},
                new SubscribeCmdType(EventType.PPTransaction) {Ppn = -1},
            }, cancellationToken);
            _client.RfpSummary += (s, e) => { _rfpSummary = e.Event; };
            _client.PPDevSummary += (s, e) => { _ppSummary = e.Event; };
            _client.PPUserSummary += (s, e) => { _userSummary = e.Event; };
            _client.RFPState += (s, e) => { _events.Writer.TryWrite(e.Event); };
            _client.RFPIpQuality += (s, e) => { _events.Writer.TryWrite(e.Event); };
            _client.PPTransaction += (s, e) => { _transactions.Add(e.Event.RfpId, e.Event.TransactionType); };
            _rfpSummary = await _client.GetRFPSummaryAsync(cancellationToken);
            _ppSummary = await _client.GetPPDevSummaryAsync(cancellationToken);
            _userSummary = await _client.GetPPUserSummaryAsync(cancellationToken);
            _statNames = (await statNamesTask).Name;
            Task events = null;
            while (!cancellationToken.IsCancellationRequested)
            {
                await SendMetricsAsync(cancellationToken);
                events ??= SendEventsAsync(cancellationToken); //requires the names of the RFPs
                await await Task.WhenAny(Task.Delay(TimeSpan.FromSeconds(_interval), cancellationToken), events);
            }
        }
        
        private async Task SendMetricsAsync(CancellationToken cancellationToken)
        {
            var values = new Dictionary<string, double>
            {
                {"omm.rfp.total", _rfpSummary.TotalCount},
                {"omm.rfp.connected", _rfpSummary.ConnectedCount},
                {"omm.rfp.active", _rfpSummary.DectActiveCount},
                {"omm.rfp.activated", _rfpSummary.DectActivatedCount},
                {"omm.pp.total", _ppSummary.TotalCount},
                {"omm.pp.subscribed", _ppSummary.SubscribedCount},
                {"omm.user.total", _userSummary.TotalCount},
                {"omm.user.locatable", _userSummary.LocatableCount},
                {"omm.user.sipregistrations", _userSummary.SipRegistrationCount},
                {"omm.mgr.rtt", _client.Rtt.TotalSeconds},
            };
            await AddRfpStateAsync(values, cancellationToken); //has to be first, updates the names of the RFPs
            await AddRfpStatsAsync(values, cancellationToken);
            await AddSystemStatsAsync(values, cancellationToken);
            await SendMetricValuesAsync(values, cancellationToken);
            _logger.LogDebug("Sent metrics");
        }

        private async Task SendMetricValuesAsync(IDictionary<string, double> values, CancellationToken cancellationToken)
        {
            using (var client = new TcpClient(AddressFamily.InterNetworkV6))
            {
                client.Client.DualMode = true;
                await client.ConnectAsync(_graphiteHost, _graphitePort);
                cancellationToken.ThrowIfCancellationRequested();
                using (var stream = client.GetStream())
                {
                    using (var writer = new StreamWriter(stream) {NewLine = "\n"})
                    {
                        var timestamp = DateTimeOffset.Now.ToUnixTimeSeconds();
                        foreach (var datapoint in values)
                        {
                            cancellationToken.ThrowIfCancellationRequested();
                            var line = $"{datapoint.Key} {datapoint.Value.ToString(CultureInfo.InvariantCulture)} {timestamp}";
                            _logger.LogDebug(">graphite: " + line);
                            await writer.WriteLineAsync(line);
                        }
                        cancellationToken.ThrowIfCancellationRequested();
                        await writer.FlushAsync();
                    }
                }
            }
        }

        /// <summary>
        /// Sends changes of the RFPs immediately, everything else is sent by <see cref="SendMetricsAsync"/>
        /// </summary>
        private async Task SendEventsAsync(CancellationToken cancellationToken)
        {
            while (await _events.Reader.WaitToReadAsync(cancellationToken))
            {
                var values = new Dictionary<string, double>();
                var changedRfps = new HashSet<int>();
                while (_events.Reader.TryRead(out var ommEvent))
                {
                    if (ommEvent is EventRFPIpQuality ipQuality && ipQuality.IpQuality != null)
                    {
                        foreach (var quality in ipQuality.IpQuality)
                        {
                            var rfpName = GetRfpName(quality.Id);
                            values[$"omm.rfpstate.{rfpName}.rtt_us"] = quality.CurrentRTT;
                            values[$"omm.rfpstate.{rfpName}.connected_seconds"] = quality.ConnectedTime;
                        }
                    }
                    else if (ommEvent is EventRFPState state && state.rfp?.Id != null)
                    {
                        AddSyncRelations(values, state.rfp);
                        if (RfpMetrics.AffectsStatus(state.rfp))
                            changedRfps.Add(state.rfp.Id.Value);
                    }
                }
                foreach (var id in changedRfps)
                {
                    await AddChangedStatusAsync(values, id, cancellationToken);
                }
                if (values.Count > 0)
                    await SendMetricValuesAsync(values, cancellationToken);
                //collect some events, instead of opening a connection for each one
                await Task.Delay(TimeSpan.FromSeconds(1), cancellationToken);
            }
        }

        /// <summary>
        /// The status depends on more than one attribute, but events only contain the changed ones.
        /// </summary>
        private async Task AddChangedStatusAsync(Dictionary<string, double> target, int id, CancellationToken cancellationToken)
        {
            try
            {
                var rfp = await _client.GetRFPAsync(id, false, true, cancellationToken);
                if (rfp.Id == id) //the OMM returns the next one, if it was deleted
                    AddStatus(target, rfp);
            }
            catch (OmmNoEntryException)
            {
                //deleted and there is no next one
            }
        }

        private async Task AddRfpStateAsync(Dictionary<string, double> target, CancellationToken cancellationToken)
        {
            var rfps = await _client.GetRFPAllAsync(false, true, cancellationToken);
            _rfpNames = RfpMetrics.GetNames(rfps);
            var calls = RfpMetrics.GetCalls(await _client.GetActivePPAllDevAsync(cancellationToken));
            foreach (var rfp in rfps.Where(x => x.Id.HasValue))
            {
                var rfpName = GetRfpName(rfp.Id.Value);
                AddStatus(target, rfp);
                AddSyncRelations(target, rfp);
                target[$"omm.rfpstate.{rfpName}.calls"] = calls.GetValueOrDefault(rfp.Id.Value);
                foreach (var metric in _transactions.Get(rfp.Id.Value))
                {
                    target[$"omm.rfpevents.{rfpName}.{metric.Key}"] = metric.Value;
                }
            }
        }

        private void AddStatus(Dictionary<string, double> target, RFPType rfp)
        {
            target[$"omm.rfpstate.{GetRfpName(rfp.Id.Value)}.status"] = (int)RfpMetrics.GetStatus(rfp);
        }

        private void AddSyncRelations(Dictionary<string, double> target, RFPType rfp)
        {
            if (rfp.NSyncRels.HasValue) //missing in events if it has not changed
                target[$"omm.rfpstate.{GetRfpName(rfp.Id.Value)}.sync_relations"] = rfp.NSyncRels.Value;
        }

        private string GetRfpName(int id)
        {
            return _rfpNames.TryGetValue(id, out var name) ? name : id.ToString();
        }

        private async Task AddRfpStatsAsync(Dictionary<string, double> target, CancellationToken cancellationToken)
        {
            var id = 0;
            const int count = 20;
            GetRFPStatisticResp rfpStats;
            do
            {
                rfpStats = await _client.GetRFPStatisticAsync(id, count, 0, cancellationToken);
                var escaper = new GraphiteEscaper();
                foreach (var statName in _statNames)
                {
                    var group = escaper.Escape(statName.Group);
                    var metric = escaper.Escape(statName.Name);
                    if (rfpStats.Data == null) continue;
                    foreach (var rfp in rfpStats.Data)
                    {
                        var value = rfp.Values[statName.Id];
                        var rfpName = GetRfpName(rfp.Id);
                        target.Add($"omm.rfpstats.{rfpName}.{group}.{metric}", value);
                    }
                }
                if (rfpStats.Data != null)
                  id = rfpStats.Data.Max(x => x.Id) + 1;
            } while (rfpStats.Data != null && rfpStats.Data.Length == count);
        }

        private async Task AddSystemStatsAsync(Dictionary<string, double> target, CancellationToken cancellationToken)
        {
            //EventHealthState requires a subscription for SystemState, which includes events not supported by OmmClient
            var health = await _client.GetHealthStateAsync(cancellationToken);
            foreach (var metric in SystemMetrics.GetHealth(health.Health))
            {
                target[$"omm.health.{metric.Key}"] = metric.Value;
            }

            var statistic = await _client.GetSysStatisticConfigAsync(cancellationToken);
            foreach (var metric in SystemMetrics.GetCounters(statistic.Counters))
            {
                target[$"omm.sysstats.{metric.Key}"] = metric.Value;
            }
            var callDuration = statistic.Counters.FirstOrDefault(x => x.Name == SystemMetrics.CallDuration);
            if (callDuration != null)
            {
                var summary = await _client.GetSysStatisticMinMaxSummaryAsync(callDuration.Id, cancellationToken);
                var name = SystemMetrics.GetName(callDuration.Name);
                target[$"omm.sysstats.{name}.sum"] = summary.Sum;
                target[$"omm.sysstats.{name}.occurrence"] = summary.Occurrence;
            }
        }
        
        protected virtual void Dispose(bool disposing)
        {
            if (disposing)
            {
                _client.Dispose();
                _loggerFactory.Dispose();
            }
        }

        public void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }

        class MitelClient : OmmClient
        {
            public MitelClient(string hostname, int port = 12622) : base(hostname, port)
            {
            }

            protected override bool CertificateValidationCallback(object sender, X509Certificate certificate, X509Chain chain, SslPolicyErrors sslPolicyErrors)
            {
                return true;
            }
        }
    }
}
