# HTPC Info for MediaPortal 1.39

A clean-room AnyCPU system dashboard for MediaPortal 1. It collects machine,
operating-system, CPU, memory, drive, network, sensor and TV Server data and
publishes the original `#HTPCInfo.*` properties, so existing HTPCInfo skins
keep working.

## Features

- **Machine and OS:** manufacturer, model, system type, BIOS, mainboard,
  Windows edition/version/architecture, uptime.
- **CPU and memory:** processor name, cores/logical processors, usage,
  physical/available memory, pagefile usage.
- **Drives:** up to four logical drives with model, interface, size, free
  space, used percentage and partition count.
- **Network:** IPv4 address, external IP (cached for one hour), IPv6 state,
  workgroup/domain, server mode, sent/received traffic.
- **Sensors:** CPU package and per-core temperatures, GPU/system/HDD
  temperatures, fan speeds and voltages via OpenHardwareMonitor,
  LibreHardwareMonitor (WMI namespace or its web server / `data.json`), ACPI
  thermal zones and WMI probes. Missing sensors are reported as `n/a` instead
  of invented values. The LibreHardwareMonitor web server is the only source
  left for LHM 0.9.5 and later, because those versions no longer publish a WMI
  namespace; set it to `LHM HTTP (data.json)` in the plugin settings and start
  the "Remote Web Server" in LHM (default `http://localhost:8085/data.json`).
  LHM reports every drive separately; the plugin collects all of them and
  publishes the hottest one in `#HTPCInfo.SensorTemperatureHD0`, because the
  skin has a single HDD field.
- **TV Server:** connection state, server name/IP, card count, card name/type/
  enabled/signal/recording/timeshifting/EPG state, and up to three streaming
  clients.
- **Devices:** graphics card and driver, sound device, keyboard, pointing
  device and optical drives.
- **Disk throughput:** read/write rate.
- **Actions:** flush memory, flush caches, empty recycle bin, terminate not
  responding processes, synchronize time, Wake On LAN, safely remove USB
  devices, create a restore point.
- **Sections:** Overview, Details, Gauges and Summary. `INFO` cycles the
  section; `MENU` opens the action menu.
- **Original window ID 7972**, so existing HTPCInfo skin files keep working.

## Install

The release page provides an MPE1 (recommended) and a ZIP for manual
installation.

1. Close MediaPortal.
2. Copy `Plugins\Windows\HTPCInfo.dll` to
   `<MediaPortal>\plugins\windows\HTPCInfo.dll`.
3. Copy the matching `Skins\<skin>\HTPCInfo.xml` to
   `<MediaPortal>\skin\<skin>\HTPCInfo.xml`.
4. Enable **HTPC Info** in the MediaPortal plugins list and open it from the
   home or plugins menu.

## Languages

The 50 `#HTPCInfo.Translation*` properties, the section names (Overview, Details,
Gauges, Summary), the action menu entries, the footer and the status texts are
available in **12 languages**: Danish, German, Greek, English, English (UK),
English (US), Spanish, French, Hungarian, Italian, Dutch, Swedish.

- The translations come from the 1.x language files (`strings_xx.xml`, supplied
  by catavolt) as templates: every 2.x string was matched to its 1.x numeric id,
  so the wording is identical to what the old plugin showed for that language.
- The plugin picks the language from MediaPortal's own setting
  (`MediaPortal.xml` -> `gui` / `language`), e.g. `German` -> `strings_de.xml`,
  `English (US)` -> `strings_en-US.xml`. Without a matching file it falls back
  to the current Windows UI culture and finally to English.
- Language files are installed to
  `<MediaPortal data folder>\language\HTPCInfo\strings_<code>.xml`
  (e.g. `C:\ProgramData\Team MediaPortal\MediaPortal\language\HTPCInfo\`).
  Without them the plugin shows its built-in German (on German Windows) or
  English texts.
- Coverage: all 64 strings are translated in all 12 languages (2.0.9). The 1.x
  templates only had 60 matching ids and were complete for German/English/Spanish/
  Danish/Hungarian, but their 500+ ids were empty for French, Italian, Dutch and
  Swedish (15/60) and the Greek file had shifted ids; those gaps and four new 2.x
  strings (Loading system data..., footer, Refresh, Refreshed) are filled by
  `tools/htpcinfo_lang_overrides.py` (written for 2.0.9), and the Greek file was
  rewritten because the old template entries did not match their labels.
- `tools/htpcinfo_lang_build.py` regenerates `Source/Language/strings_*.xml`
  from the `T("de", "en")` calls, the old templates (table `MAP_IDS`) and the
  override table (`tools/htpcinfo_lang_overrides.py`).

## Keys

- `INFO`: cycle Overview / Details / Gauges / Summary
- `LEFT` / `RIGHT`: previous / next section
- `MENU` / `CONTEXT MENU`: open the action menu
- `OK` / `SELECT`: activate the focused action button
- `BACK`: leave the window

## Properties

The original property set is populated, including:

```
#HTPCInfo.MachineName, Model, SystemType, BIOSManufacturer, BIOSDescription,
MotherboardManufacturer
#HTPCInfo.OSDescription, OSVersionName, OSVersionImage, OSVersion,
OSArchitecture, Uptime
#HTPCInfo.ProcessorName, ProcessorManufacturer, ProcessorDescription,
ProcessorCount, ProcessorCoresx, ProcessorUsage, ProcessorUsage%,
ProcessorGauge
#HTPCInfo.MemoryPhysical, MemoryAvailable, MemoryPercentUsed,
MemoryPercentUsed%, PagefileUsed, PagefileUsed%, MemoryGauge
#HTPCInfo.Drive1..4Name, Model, Size, FreeSpace, PercentUsedSpace,
PercentUsedSpace%, InterfaceType, Type, PartitionCount, Gauge
#HTPCInfo.NetworkIPv4Address1, NetworkExternalIPAddress, NetworkWorkgroup,
NetworkServerModeIsEnabled, NetworkIPv6Enabled, NetworkTotalSent,
NetworkTotalReceived
#HTPCInfo.DiskRead, DiskWrite
#HTPCInfo.SensorTemperatureCPU1..4, SensorTemperatureCPUPackage,
SensorTemperatureGPU, SensorTemperatureSystem, SensorTemperatureHD0,
SensorFanCPU, SensorFanCase, SensorFanGPUFan, SensorVoltageVCC3V,
SensorVoltageVSB3V, SensorVoltageBattery
#HTPCInfo.TVServerConnectionState, TVServerDescription, TVServerIPAddress,
TVDeviceCount, TVDevice1..3Name/Type/Enabled/SignalLevel/SignalQuality/
Recording/TimeShifting/GrabbingEPG, TVClientConnectionState,
TVClient1..3Name/IPAddress/Active/Stream
#HTPCInfo.SoundDevice1Name, SoundDevice1Manufacturer,
DisplayDevice1Description, DisplayDevice1DriverVersion, KeyboardDevice1Name,
PointingDevice1Name, OpticalDrive1/2Description, OpticalDrive1/2Type
```

Additional properties provided by this rebuild:

```
#HTPCInfo.SectionView, SectionName, Status, ReportText, FooterText
#HTPCInfo.Manufacturer, OSVersion, OSArchitecture
```

The complete list is in `SKINNING.md`.

## Build

```powershell
.\build.ps1 -MediaPortalPath "C:\Program Files\Team MediaPortal\MediaPortal"
```

Requires Windows, .NET Framework 4.x and MediaPortal 1.39.

## Scope

This is a clean-room implementation. It uses public Windows APIs (WMI,
PerformanceCounter, NetworkInterface) and the MediaPortal TV Control assemblies.
Sensors depend on the sensor provider that is actually running on the machine;
if no provider exposes a value, the property is `n/a`. The plugin does not
install or bundle SpeedFan, OpenHardwareMonitor or LibreHardwareMonitor.

## Licence

GNU GPL v3. See `LICENSE`.
