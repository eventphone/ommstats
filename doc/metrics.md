# Metrics

All metrics which are sent to graphite by ommstats. `<RFP>` is the name of the RFP, see [names](#names).

| Prefix | Content | Source | Sent |
|---|---|---|---|
| [`omm.rfp`](#ommrfp) | number of RFPs | event `RFPSummary` | every interval |
| [`omm.pp`](#ommpp) | number of phones | event `PPDevSummary` | every interval |
| [`omm.user`](#ommuser) | number of users | event `PPUserSummary` | every interval |
| [`omm.rfpstate.<RFP>`](#ommrfpstaterfp) | current state of each RFP | see below | see below |
| [`omm.rfpevents.<RFP>`](#ommrfpeventsrfp) | transactions of the phones per RFP | event `PPTransaction`, counted by ommstats | every interval |
| [`omm.rfpstats.<RFP>`](#ommrfpstatsrfp) | statistic counters of each RFP | `GetRFPStatistic` | every interval |
| [`omm.health`](#ommhealth) | health state of the OMM | `GetHealthState` | every interval |
| [`omm.sysstats`](#ommsysstats) | statistic counters of the whole system | `GetSysStatisticConfig` and `GetSysStatisticMinMaxSummary` | every interval |
| [`omm.mgr`](#ommmgr) | connection between ommstats and the OMM | `Ping` | every interval |

The interval is the pause between two polls and can be configured with `Interval` (default: 60 seconds). Changes in `omm.rfpstate` are sent within about a second.

The user for the OMM needs the permissions `AllCnfRead` and `Monitoring`.

The list was created with SIP-DECT 9.2. The names of `omm.rfpstats`, `omm.health` and `omm.sysstats` are provided by the OMM, so other versions may have more or less metrics.

## Gauges and counters

- **Gauges** contain the current value and can be displayed directly.
- **Counters** only increase until they are reset. Use `nonNegativeDerivative()` to get the increase per datapoint. It also handles resets.
  - `omm.rfpevents` is counted by ommstats and starts at 0 when ommstats is restarted.
  - `omm.rfpstats` and `omm.sysstats` are counted by the OMM and are not affected by a restart of ommstats.

## Names

- All characters except `0-9`, `A-Z`, `a-z` and `_` are replaced with `_`.
- RFPs without a name are sent with their id. The same applies if the names of multiple RFPs are identical after the replacement (e.g. `Hall-1` and `Hall_1`).

## omm.rfp

Gauges, calculated by the OMM.

| Metric | Description |
|---|---|
| `omm.rfp.total` | configured RFPs |
| `omm.rfp.connected` | RFPs connected to the OMM |
| `omm.rfp.activated` | RFPs with DECT switched on in the configuration |
| `omm.rfp.active` | RFPs with active DECT |

## omm.pp

Gauges, calculated by the OMM.

| Metric | Description |
|---|---|
| `omm.pp.total` | configured phones |
| `omm.pp.subscribed` | phones with a DECT subscription |

## omm.user

Gauges, calculated by the OMM.

| Metric | Description |
|---|---|
| `omm.user.total` | configured users |
| `omm.user.locatable` | users which are allowed to be located |
| `omm.user.sipregistrations` | users with a SIP registration |

## omm.rfpstate.\<RFP>

Gauges.

| Metric | Description | Source | Sent |
|---|---|---|---|
| `status` | combined status, see below | `GetRFP`, triggered by event `RFPState` | on change and every interval |
| `sync_relations` | number of sync relations to other RFPs | event `RFPState` and `GetRFP` | on change and every interval |
| `calls` | phones with active call control. An internal call between two phones is counted twice. | `GetActivePPDev`, counted by ommstats | every interval |
| `rtt_us` | current round trip time between RFP and OMM in µs | event `RFPIpQuality` | when sent by the OMM (about every 23 seconds) |
| `connected_seconds` | time since the RFP has connected to the OMM | event `RFPIpQuality` | when sent by the OMM (about every 23 seconds) |

### status

| Value | Status | Condition |
|---|---|---|
| 0 | disconnected | not connected to the OMM |
| 1 | version mismatch | connected, but inactive and the software version doesn't match the OMM |
| 2 | DECT switched off | connected, but inactive and DECT is switched off in the configuration |
| 3 | inactive | connected, but DECT is not active for another reason |
| 4 | not synced | not synchronized |
| 5 | searching | searching for other synchronized RFPs |
| 6 | synced | synchronized, regardless of the configuration and the version |

## omm.rfpevents.\<RFP>

Counters, one for each type of transaction. Counted by ommstats since its start. Events are lost while ommstats is not connected. Transactions without an RFP are ignored, the totals are available in [`omm.sysstats`](#ommsysstats).

| Metric | Description |
|---|---|
| `LinkEstablish` | DECT link established |
| `Establish` | call established |
| `Release` | call released |
| `ReleaseFromPP` | call released by the phone |
| `PPSetupRejected` | call setup rejected |
| `ConnHandover` | connection handover |
| `LocReg` | location registration of a phone |
| `Detach` | phone detached |
| `ComsEstablish` | first message service connection established |
| `ComsRelease` | last message service connection released |
| `SsEstablish` | first supplementary services connection established |
| `SsRelease` | last supplementary services connection released |
| `SsFac` | supplementary services facility code sent |

## omm.rfpstats.\<RFP>

Counters, unless noted otherwise. The metric consists of group and name of the statistic element. The descriptions are taken from the documentation of the OMM, except for the `BMC` elements. These are not documented, their descriptions are derived from the names.

| Metric | Description |
|---|---|
| `Voice_channels.Only_2_voice_channels_free` | only 2 voice channels are available |
| `Voice_channels.Only_1_voice_channels_free` | only 1 voice channel is available |
| `Voice_channels.Voice_channels_busy` | no more voice channels are available |
| `Voice_channels.Voice_channels_busy_and_call_rejected` | setup rejected, because no voice channel was available |
| `Air_channels.Only_2_4_air_channels_free` | after a new connection there are only a few free air channels available |
| `Air_channels.Only_1_air_channel_free` | only 1 air channel is available |
| `Air_channels.Air_channels_busy` | no more air channels are available |
| `Paging.Paging_queue_overflows` | a page request may have been overwritten by a new one |
| `Sync.Synchronisation_losts` | the RFP has lost the synchronization to the system |
| `Sync.Low_relations` | the number of sync relations to other RFPs has dropped to 1 |
| `Sync.Offset_jumps` | sync adjustment with ± 1 bit |
| `RFP_health.RFP_resets` | RFP reset |
| `RFP_health.RFP_connection_timeouts` | RFP not reachable, but no reset |
| `BMC__Connections.01___03` | number of concurrent connections |
| `BMC__Connections.04___06` | number of concurrent connections |
| `BMC__Connections.07___09` | number of concurrent connections |
| `BMC__Connections.10___12` | number of concurrent connections |
| `BMC__DSP_chan_used.01___02` | number of concurrently used DSP channels |
| `BMC__DSP_chan_used.03___04` | number of concurrently used DSP channels |
| `BMC__DSP_chan_used.05___06` | number of concurrently used DSP channels |
| `BMC__DSP_chan_used.07___08` | number of concurrently used DSP channels |
| `BMC__Miscellaneous.Lost_connections` | |
| `BMC__Miscellaneous.MAC_reset` | |
| `BMC__Miscellaneous.Reject_dummy` | |
| `BMC__Miscellaneous.Ho_timer___150ms` | |
| `BMC__Frame_error_rate.Bad_frames` | |
| `BMC__Frame_error_rate.Good_frames` | |
| `BMC__Frame_error_rate.Frame_error_rate_in_1_1000` | not a counter, use the value directly |

## omm.health

Gauges, one for each component. A component without a description is not documented.

| Value | Severity | Description |
|---|---|---|
| 0 | OK | state okay |
| 1 | Idle | the component is not active or used |
| 2 | Warning | there are problems, but the system is still working |
| 3 | Error | there are problems which make the system or essential parts of it fail |

| Metric | Component |
|---|---|
| `omm.health.license` | licensing |
| `omm.health.sync` | RFP synchronization |
| `omm.health.standby` | standby OMM mechanism |
| `omm.health.dbTransfer` | database import and export |
| `omm.health.download` | software download over air |
| `omm.health.rfp` | RFPs |
| `omm.health.ima` | integrated messaging and alerting (IMA) |
| `omm.health.umo` | user monitoring |
| `omm.health.uds` | user data server import |
| `omm.health.usbMem` | USB memory |
| `omm.health.licenseServer` | license server |
| `omm.health.sip` | SIP stack |
| `omm.health.sipCert` | SIP certificate server import |
| `omm.health.axiProvisioningCommands` | processing of AXI commands in provisioning files |
| `omm.health.provisioningServer` | provisioning server access |
| `omm.health.dhcpServer` | DHCP server configuration |
| `omm.health.ommCertServer` | |
| `omm.health.provCertServer` | |
| `omm.health.supplicantCertServer` | |
| `omm.health.supplicant` | |
| `omm.health.elinConfig` | |

`omm.health.rfp` can be OK while RFPs are disconnected or restarting. Use `omm.rfpstate.<RFP>.status` and `omm.rfpstats.<RFP>.RFP_health.RFP_resets` to monitor RFPs.

## omm.sysstats

Counters for the whole system.

| Metric | Description |
|---|---|
| `omm.sysstats.DLC__Call_duration.sum` | total duration of all finished calls in seconds |
| `omm.sysstats.DLC__Call_duration.occurrence` | number of finished calls |

All other metrics are named like the statistic element of the OMM, leading `_` are removed.

| Metric | Name in the OMM |
|---|---|
| `omm.sysstats.DLC_Abnormal_air_connection_rel` | DLC:Abnormal air connection rel |
| `omm.sysstats.CC__Transaction_Establish` | CC :Transaction Establish |
| `omm.sysstats.CC__PP_Not_Found` | CC :PP Not Found |
| `omm.sysstats.CC__Paging_for_PP` | CC :Paging for PP |
| `omm.sysstats.CC__Release_from_PP` | CC :Release from PP |
| `omm.sysstats.CC__Setup_rejected` | CC :Setup rejected |
| `omm.sysstats.MM__PP_Location_registration` | MM :PP Location registration |
| `omm.sysstats.MM__PP_Detach` | MM :PP Detach |
| `omm.sysstats.MM__PP_Subscription` | MM :PP Subscription |
| `omm.sysstats.MM__PP_Subscription_failed` | MM :PP Subscription failed |
| `omm.sysstats.DLC_PP_Connection_Handover` | DLC:PP Connection Handover |
| `omm.sysstats.SS__Transaction_Establish` | SS :Transaction Establish |
| `omm.sysstats.COMS_Transaction_Establish` | COMS:Transaction Establish |
| `omm.sysstats.SS__Facility_received` | SS :Facility received |
| `omm.sysstats.SS__Facility_transmitted` | SS :Facility transmitted |
| `omm.sysstats.LCE_Link_to_PP_established` | LCE:Link to PP established |
| `omm.sysstats.LCE_Link_from_PP_established` | LCE:Link from PP established |
| `omm.sysstats.IMA_AXI_request_count` | IMA:AXI request count |
| `omm.sysstats.IMA_AXI_event_count` | IMA:AXI event count |
| `omm.sysstats.IMA_Msg__sent_count` | IMA:Msg. sent count |
| `omm.sysstats.IMA_Msg__received_count` | IMA:Msg. received count |
| `omm.sysstats.IMA_Msg__remote_deleted_count` | IMA:Msg. remote deleted count |
| `omm.sysstats.IMA_Msg__send_del__retry_count` | IMA:Msg. send/del. retry count |
| `omm.sysstats.IMA_Msg__send_del__fail_count` | IMA:Msg. send/del. fail count |
| `omm.sysstats.IMA_Msg__conf__received_count` | IMA:Msg. conf. received count |
| `omm.sysstats.IMA_Send_prio__info__count` | IMA:Send prio 'info' count |
| `omm.sysstats.IMA_Send_prio__low__count` | IMA:Send prio 'low' count |
| `omm.sysstats.IMA_Send_prio__normal__count` | IMA:Send prio 'normal' count |
| `omm.sysstats.IMA_Send_prio__high__count` | IMA:Send prio 'high' count |
| `omm.sysstats.IMA_Send_prio__emergency__count` | IMA:Send prio 'emergency' count |
| `omm.sysstats.IMA_Send_prio__locating__count` | IMA:Send prio 'locating' count |
| `omm.sysstats.IMA_Mail_sent_count` | IMA:Mail sent count |
| `omm.sysstats.IMA_Mail_received_count` | IMA:Mail received count |
| `omm.sysstats.IMA_Mail_remote_deleted_count` | IMA:Mail remote deleted count |
| `omm.sysstats.IMA_Mail_send_del__retry_count` | IMA:Mail send/del. retry count |
| `omm.sysstats.IMA_Mail_send_del__fail_count` | IMA:Mail send/del. fail count |
| `omm.sysstats.IMA_Alarm_trigger_rcvd_count` | IMA:Alarm trigger rcvd count |
| `omm.sysstats.IMA_Alarm_escalation_count` | IMA:Alarm escalation count |
| `omm.sysstats.IMA_Alarm_msg__sent_count` | IMA:Alarm msg. sent count |
| `omm.sysstats.IMA_Alarm_msg__conf__count` | IMA:Alarm msg. conf. count |
| `omm.sysstats.STB_OMM_start_up_count__since_system_reboot_` | +STB:OMM start up count (since system reboot) |
| `omm.sysstats.STB_Loss_of_standby_OMM` | +STB:Loss of standby OMM |
| `omm.sysstats.STB_Update_of_standby_OMM` | +STB:Update of standby OMM |
| `omm.sysstats.ADB_Done_database_backups` | +ADB:Done database backups |
| `omm.sysstats.ADB_Failed_database_backups` | +ADB:Failed database backups |
| `omm.sysstats.ADB_Done_database_restores` | +ADB:Done database restores |
| `omm.sysstats.ADB_Done_identical_database_restores` | +ADB:Done identical database restores |
| `omm.sysstats.ADB_Failed_database_restores` | +ADB:Failed database restores |
| `omm.sysstats.EPR_Done_user_logins` | +EPR:Done user logins |
| `omm.sysstats.EPR_User_login_requests` | +EPR:User login requests |
| `omm.sysstats.EPR_Done_user_logouts` | +EPR:Done user logouts |
| `omm.sysstats.EPR_User_logout_requests` | +EPR:User logout requests |
| `omm.sysstats.EPR_Done_file_imports` | +EPR:Done file imports |
| `omm.sysstats.EPR_Failed_file_imports` | +EPR:Failed file imports |
| `omm.sysstats.Messages__failed_messages` | Messages: failed messages |
| `omm.sysstats.Messages__queued_before_start_of_send_attempt` | Messages: queued before start of send attempt |
| `omm.sysstats.Messages__immediate_start_of_send_attempt` | Messages: immediate start of send attempt |
| `omm.sysstats.Messages__canceled` | Messages: canceled |
| `omm.sysstats.Messages__deleted` | Messages: deleted |
| `omm.sysstats.Messages__undeliverable__removed_from_queue_after_2h` | Messages: undeliverable, removed from queue after 2h |
| `omm.sysstats.XML_Maximum_parallel_sessions` | +XML:Maximum parallel sessions |
| `omm.sysstats.XML_SIP_notify_requests` | +XML:SIP notify requests |
| `omm.sysstats.XML_Caller_list_requests` | +XML:Caller list requests |
| `omm.sysstats.XML_Redial_list_requests` | +XML:Redial list requests |
| `omm.sysstats.XML_User_presence_requests` | +XML:User presence requests |
| `omm.sysstats.XML_Server_application_menu_requests` | +XML:Server application menu requests |
| `omm.sysstats.XML_Call_applications_requests` | +XML:Call applications requests |
| `omm.sysstats.XML_Hotkey_requests` | +XML:Hotkey requests |
| `omm.sysstats.XML_Corporate_directory_application_1_requests` | +XML:Corporate directory application-1 requests |
| `omm.sysstats.XML_Corporate_directory_application_2_requests` | +XML:Corporate directory application-2 requests |
| `omm.sysstats.XML_Corporate_directory_application_3_requests` | +XML:Corporate directory application-3 requests |
| `omm.sysstats.XML_Corporate_directory_application_4_requests` | +XML:Corporate directory application-4 requests |
| `omm.sysstats.XML_Corporate_directory_application_5_requests` | +XML:Corporate directory application-5 requests |
| `omm.sysstats.XML_Configured_application_1_requests` | +XML:Configured application-1 requests |
| `omm.sysstats.XML_Configured_application_2_requests` | +XML:Configured application-2 requests |
| `omm.sysstats.XML_Configured_application_3_requests` | +XML:Configured application-3 requests |
| `omm.sysstats.XML_Configured_application_4_requests` | +XML:Configured application-4 requests |
| `omm.sysstats.XML_Configured_application_5_requests` | +XML:Configured application-5 requests |
| `omm.sysstats.XML_Configured_application_6_requests` | +XML:Configured application-6 requests |
| `omm.sysstats.XML_Configured_application_7_requests` | +XML:Configured application-7 requests |
| `omm.sysstats.XML_Configured_application_8_requests` | +XML:Configured application-8 requests |
| `omm.sysstats.XML_Configured_application_9_requests` | +XML:Configured application-9 requests |
| `omm.sysstats.XML_Configured_application_10_requests` | +XML:Configured application-10 requests |
| `omm.sysstats.XML_Directory_requests` | +XML:Directory requests |
| `omm.sysstats.XML_Requested_documents` | +XML:Requested documents |
| `omm.sysstats.XML_Application_errors` | +XML:Application errors |
| `omm.sysstats.XML_Document_errors` | +XML:Document errors |
| `omm.sysstats.XML_Parse_errors` | +XML:Parse errors |
| `omm.sysstats.UMO_AXI_request_count` | UMO:AXI request count |
| `omm.sysstats.UMO_AXI_event_count` | UMO:AXI event count |
| `omm.sysstats.UMO_Active_pagings` | UMO:Active pagings |
| `omm.sysstats.UMO_Alarm_trigger_OK` | UMO:Alarm trigger OK |
| `omm.sysstats.UMO_Alarm_trigger_Warning` | UMO:Alarm trigger Warning |
| `omm.sysstats.UMO_Alarm_trigger_Error` | UMO:Alarm trigger Error |
| `omm.sysstats.UMO_Alarm_trigger_Loc_Error` | UMO:Alarm trigger Loc-Error |
| `omm.sysstats.SYN_RFP_synchronisation_losts` | SYN:RFP synchronisation losts |
| `omm.sysstats.SYN_Active_rels_changes_to_1` | SYN:Active rels changes to 1 |
| `omm.sysstats.SYN_RFP_offset_jumps` | SYN:RFP offset jumps |
| `omm.sysstats.HCM_Loaded_PP_profiles` | +HCM:Loaded PP profiles |
| `omm.sysstats.HCM_PP_profile_load_failures` | +HCM:PP profile load failures |
| `omm.sysstats.TB__no_server_response` | TB: no server response |
| `omm.sysstats.AXI__Total_number_of_client_connections` | +AXI: Total number of client connections |
| `omm.sysstats.AXI__Total_number_of_failed_client_connections` | +AXI: Total number of failed client connections |
| `omm.sysstats.AXI__Total_number_of_client_requests` | +AXI: Total number of client requests |
| `omm.sysstats.AXI__Total_number_of_failed_requests` | +AXI: Total number of failed requests |
| `omm.sysstats.AXI__Total_number_of_events_sent_to_clients` | +AXI: Total number of events sent to clients |
| `omm.sysstats.AXI__Total_number_of_data_in_Kbytes_received_from_clients` | +AXI: Total number of data in Kbytes received from clients |
| `omm.sysstats.AXI__Total_number_of_data_in_Mbytes_sent_to_clients` | +AXI: Total number of data in Mbytes sent to clients |
| `omm.sysstats.AXI__Maximal_parallel_client_connections` | +AXI: Maximal parallel client connections |
| `omm.sysstats.CERT_Done_secure_certificate_and_private_key_imports` | +CERT:Done secure certificate and private key imports |
| `omm.sysstats.CERT_Failed_secure_certificate_and_private_key_imports` | +CERT:Failed secure certificate and private key imports |
| `omm.sysstats.DLC_Link_establish_timeout` | DLC:Link establish timeout |
| `omm.sysstats.DLC_MacConWoHo2ExtPmid` | DLC:MacConWoHo2ExtPmid |
| `omm.sysstats.DLC_MacConWoHo2ExtPmid_LC_0` | DLC:MacConWoHo2ExtPmid LC=0 |
| `omm.sysstats.DLC_MacConWoHo2ExtPmid_RELEASE_PENDING` | DLC:MacConWoHo2ExtPmid RELEASE_PENDING |
| `omm.sysstats.AXI_CMD_Provisioning_files_processed` | +AXI_CMD:Provisioning files processed |
| `omm.sysstats.AXI_CMD_Provisioning_file_read_failures` | +AXI_CMD:Provisioning file read failures |
| `omm.sysstats.AXI_CMD_AXI_requests` | +AXI_CMD:AXI requests |
| `omm.sysstats.AXI_CMD_AXI_request_failures` | +AXI_CMD:AXI request failures |
| `omm.sysstats.LCE_PP_found_after_Paging_1` | LCE:PP found after Paging 1 |
| `omm.sysstats.LCE_PP_found_after_Paging_2` | LCE:PP found after Paging 2 |
| `omm.sysstats.LCE_PP_found_after_Paging_3` | LCE:PP found after Paging 3 |
| `omm.sysstats.LCE_PP_found_after_Paging_4` | LCE:PP found after Paging 4 |
| `omm.sysstats.CMI__Call_Reject_on_Silent_Charging` | CMI: Call Reject on Silent Charging |
| `omm.sysstats.UPD__Download_from_ext__server_failed` | UPD: Download from ext. server failed |
| `omm.sysstats.UPD__RFP_SW_download_failed` | UPD: RFP SW download failed |
| `omm.sysstats.UPD__RFP_restart_timeout` | UPD: RFP restart timeout |

## omm.mgr

| Metric | Description |
|---|---|
| `omm.mgr.rtt` | difference between the clocks of ommstats and the OMM in whole seconds, measured with a ping every 60 seconds. This is not a real round trip time and can be negative, use it to detect wrong clocks. |

## Examples

Finished calls and their average duration:
```
nonNegativeDerivative(omm.sysstats.DLC__Call_duration.occurrence)
divideSeries(nonNegativeDerivative(omm.sysstats.DLC__Call_duration.sum), nonNegativeDerivative(omm.sysstats.DLC__Call_duration.occurrence))
```

Percentage of phones which were not found:
```
asPercent(nonNegativeDerivative(omm.sysstats.CC__PP_Not_Found), nonNegativeDerivative(omm.sysstats.CC__Paging_for_PP))
```

RFPs with the most handovers:
```
highest(aliasByNode(nonNegativeDerivative(omm.rfpevents.*.ConnHandover), 2), 10, 'sum')
```

RFPs which are restarting:
```
aliasByNode(maximumAbove(nonNegativeDerivative(omm.rfpstats.*.RFP_health.RFP_resets), 0), 2)
```
