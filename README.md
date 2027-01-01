# HTPC Info for MediaPortal 1.39

## Original project

- Original repository: https://www.team-mediaportal.com/extensions/plugins/system-utilities/htpcinfo
- Original author(s): Alexander Gola (Micropolis)
- Licence: No licence information was published in the original extension listing; all rights remain with the author.
- This repository is an unofficial MediaPortal 1.39 port maintained by the
  Mediaportal-Plugin-Team. All credit for the original work remains with its authors.

Window layouts are maintained by the MediaPortal 1.39 skin projects; the plugin package ships no skin files.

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
  temperatures, fan speeds and voltages via LibreHardwareMonitor or
  OpenHardwareMonitor, ACPI thermal zones and WMI probes. Missing sensors are
  reported as `n/a` instead of invented values. LHM reports every drive
  separately; the plugin collects all of them and publishes the hottest one in
  `#HTPCInfo.SensorTemperatureHD0`, because the skin has a single HDD field.
  Setup and driver requirements: see [Hardware sensors](#hardware-sensors).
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
3. Use a skin that provides `HTPCInfo.xml` (the maintained MediaPortal 1.39
   skin packages do).
4. Enable **HTPC Info** in the MediaPortal plugins list and open it from the
   home or plugins menu.

## Hardware sensors

HTPCInfo does not install or bundle a hardware monitor or a kernel driver. It
reads the values that an already installed monitor exposes. The monitor has to
be running while MediaPortal runs.

### LibreHardwareMonitor (recommended)

1. Install LibreHardwareMonitor 0.9.5 or later. From 0.9.5 the tool uses the
   PawnIO driver instead of WinRing0 and no longer publishes a WMI namespace.
2. PawnIO requires Windows 10 version 1809 (build 17763) or later. On older
   Windows builds the PawnIO setup fails.
3. In LibreHardwareMonitor enable **Options -> Remote Web Server** (default
   `http://localhost:8085/data.json`).
4. In the HTPCInfo settings enable **Read hardware sensors**, set the sensor
   provider to `LHM HTTP (data.json)` and keep or adjust the URL.

### OpenHardwareMonitor (not recommended)

OpenHardwareMonitor 0.9.6 and LibreHardwareMonitor up to 0.9.4 use the WinRing0
driver. Current Windows versions block WinRing0 as a vulnerable driver (BYOVD),
so these monitors usually deliver no values and the driver is a security
concern. The `OpenHardwareMonitor` provider and the `LibreHardwareMonitor` WMI
provider are kept for existing setups only; the LHM WMI namespace exists only
up to 0.9.4. Use LibreHardwareMonitor 0.9.5 or later with PawnIO and the
`LHM HTTP (data.json)` provider instead.

### Providers

- `LHM HTTP (data.json)`: LibreHardwareMonitor 0.9.5 or later with the remote
  web server enabled. Recommended.
- `LibreHardwareMonitor`: WMI namespace `root\LibreHardwareMonitor`, LHM up to
  0.9.4 only.
- `OpenHardwareMonitor`: WMI namespace `root\OpenHardwareMonitor`,
  OpenHardwareMonitor with WinRing0. Not recommended.
- `ACPI/WMI`: ACPI thermal zones and Windows WMI probes, no driver required.
- `Auto`: tries the LibreHardwareMonitor and OpenHardwareMonitor WMI
  namespaces, then the LHM web server, then ACPI/WMI. The first source that
  returns values wins.

## Languages

The 50 `#HTPCInfo.Translation*` properties, the section names (Overview, Details,
Gauges, Summary), the action menu entries, the footer and the status texts are
read from language files (`strings_xx.xml`, supplied by catavolt) in
**8 languages**: German, English, English (UK), English (US), Spanish, French,
Italian, Dutch.

- The plugin picks the language from MediaPortal's own setting
  (`MediaPortal.xml` -> `gui` / `language`), which stores the display name of
  the MediaPortal language (`German`, `English (United Kingdom)`,
  `English (US)`, `French`, ...). The name is resolved to a code through the
  MediaPortal language files (`language\strings_<code>.xml`, root attribute
  `name`), then through the plugin files, then through a small name table.
  A missing language falls back to English (`strings_en.xml`), never to the
  Windows UI culture.
- Language files are installed to
  `<MediaPortal data folder>\language\HTPCInfo\strings_<code>.xml`
  (e.g. `C:\ProgramData\Team MediaPortal\MediaPortal\language\HTPCInfo\`).
- Coverage: German, Spanish and Dutch have 66 strings, Italian 65, the other
  files 64; the extra keys (`TV devices`, `Case`) are not used by the plugin
  code. The files were updated by catavolt (2.0.13, wording and file layout
  refined for 2.0.14).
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
install or bundle SpeedFan, OpenHardwareMonitor, LibreHardwareMonitor or a
kernel driver.

## Licence

GNU GPL v3. See `LICENSE`.

<!-- final-verification-screenshots -->
## Screenshots

Curated fullscreen screenshots from the MediaPortal 1.39 end-to-end verification (HTPCInfo, x64, 1920x1080, seeded test data):

| Skin | View | Screenshot |
| --- | --- | --- |
| Apollo | Interaction state | ![HTPCInfo - Apollo - Interaction state](docs/screenshots/x64-Apollo-interact-02.png) |
| Apollo | Main window | ![HTPCInfo - Apollo - Main window](docs/screenshots/x64-Apollo-main-01.png) |
| Ares | Interaction state | ![HTPCInfo - Ares - Interaction state](docs/screenshots/x64-Ares-interact-02.png) |
| Ares | Main window | ![HTPCInfo - Ares - Main window](docs/screenshots/x64-Ares-main-01.png) |
