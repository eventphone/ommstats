[![Build status](https://ci.appveyor.com/api/projects/status/dorcn4d1cvgh683m/branch/master?svg=true)](https://ci.appveyor.com/project/eventphone/ommstats/branch/master)

## What?
Fetch all RFP, User and PP statistics from OMM (Open Mobility Manager) and send them to a graphite endpoint.

## Why?
The OMP table view is not really helpful. And we like fancy grafana dashboards. 
![OMP Statistics](./doc/omp.png)

## Can I take a look?
![Users](./doc/Users.png)
![BMC Frame Error](./doc/BMC_Frame_Error.png)
More screenshots will be added after the next event.

## How

#### checkout & run
``` sh
$ git clone --recurse-submodules https://github.com/eventphone/ommstats.git
$ cd ommstats/src/ommstats
$ dotnet run
```

#### configuration
All options can be configured in [appsettings.json](src/ommstats/appsettings.json)

Most options should be self explanatory.
- Interval: number of seconds between fetching & submitting stats
- Default Loglevel: may be set to `Debug` to enable raw message logging for OMM and graphite
- DisableColors: helpful when redirecting the output to a file.

#### metrics
All metrics are sent every `Interval` seconds. Changes of the RFP state are subscribed and sent immediately. The OMM user needs the permissions `AllCnfRead` and `Monitoring`.

| Prefix | Content |
|---|---|
| `omm.rfp`, `omm.pp`, `omm.user` | number of RFPs, phones and users |
| `omm.rfpstate.<RFP>` | status, sync relations, active calls and round trip time of each RFP |
| `omm.rfpevents.<RFP>` | transactions of the phones per RFP, e.g. handovers and rejected calls |
| `omm.rfpstats.<RFP>` | statistic counters of each RFP |
| `omm.health` | health state of the OMM |
| `omm.sysstats` | statistic counters of the whole system |
| `omm.mgr` | connection between ommstats and the OMM |

See [doc/metrics.md](doc/metrics.md) for a description of all metrics.
