# Skinning HTPC Info

The plugin loads `GUIGraphicsContext.Skin + "\HTPCInfo.xml"`. The window ID is
`7972` (the original HTPCInfo ID), so existing HTPCInfo skin files keep working.
All data is published as `#HTPCInfo.*` properties; the skin only has to place
labels, images or progress controls.

## Installation strategy

The MPE1 installs:

- polished files for **DefaultWideHD**, **Backdrop**, **Titan**, **Apollo** and
- **PureVisionHD 1080** (including the XMAS variant)
- a **generic fallback** via `GenericSkinFile` into every other installed skin,
  skipped for the skins above
- generic media assets into the fallback skins

The fallback files are installed with `NeverOverwrite`, so skin-specific files
always win. All included layouts use only `font10`, `font11`, `font12`,
`font13`, `font14` and `font16`, which are present in all supported skins.

## Controls

| ID | Type | Purpose |
| --- | --- | --- |
| 2 | `button` | flush memory |
| 3 | `button` | empty recycle bin |
| 4 | `button` | kill not responding processes |
| 5 | `button` | synchronize time |
| 6 | `button` | cycle section |
| 7 | `button` | Wake On LAN |
| 8 | `button` | flush caches |
| 9 | `button` | safely remove USB devices |
| 10 | `button` | create restore point |
| 99 / 9999 | `button` | cycle section |
| 0 | `label` | any label bound to `#HTPCInfo.*` properties |

The included layout uses a hidden focus anchor (`50`) and labels only, so it
works without skin-specific button textures. The original action buttons above
are still handled by `OnClicked`.

## Sections

`#HTPCInfo.SectionView` is one of `Overview`, `Details`, `Gauges`, `Summary`.
`#HTPCInfo.SectionName` is the localized display name. `#HTPCInfo.ReportText`
contains a section-specific multi-line report for a `textboxscrollup` control.

## Properties

```
#HTPCInfo.MachineName
#HTPCInfo.Manufacturer
#HTPCInfo.Model
#HTPCInfo.SystemType
#HTPCInfo.BIOSManufacturer
#HTPCInfo.BIOSDescription
#HTPCInfo.MotherboardManufacturer

#HTPCInfo.OSDescription
#HTPCInfo.OSVersionName
#HTPCInfo.OSVersionImage
#HTPCInfo.OSVersion
#HTPCInfo.OSArchitecture
#HTPCInfo.Uptime

#HTPCInfo.ProcessorName
#HTPCInfo.ProcessorManufacturer
#HTPCInfo.ProcessorDescription
#HTPCInfo.ProcessorCount
#HTPCInfo.ProcessorCoresx
#HTPCInfo.ProcessorUsage
#HTPCInfo.ProcessorUsage%
#HTPCInfo.ProcessorGauge

#HTPCInfo.MemoryPhysical
#HTPCInfo.MemoryAvailable
#HTPCInfo.MemoryPercentUsed
#HTPCInfo.MemoryPercentUsed%
#HTPCInfo.PagefileUsed
#HTPCInfo.PagefileUsed%
#HTPCInfo.MemoryGauge

#HTPCInfo.Drive1Name … Drive4Name
#HTPCInfo.Drive1Model … Drive4Model
#HTPCInfo.Drive1Size … Drive4Size
#HTPCInfo.Drive1FreeSpace … Drive4FreeSpace
#HTPCInfo.Drive1PercentUsedSpace … Drive4PercentUsedSpace
#HTPCInfo.Drive1PercentUsedSpace% … Drive4PercentUsedSpace%
#HTPCInfo.Drive1InterfaceType … Drive4InterfaceType
#HTPCInfo.Drive1Type … Drive4Type
#HTPCInfo.Drive1PartitionCount … Drive4PartitionCount
#HTPCInfo.Drive1Gauge … Drive4Gauge

#HTPCInfo.NetworkIPv4Address1
#HTPCInfo.NetworkExternalIPAddress
#HTPCInfo.NetworkWorkgroup
#HTPCInfo.NetworkServerModeIsEnabled
#HTPCInfo.NetworkIPv6Enabled
#HTPCInfo.NetworkTotalSent
#HTPCInfo.NetworkTotalReceived
#HTPCInfo.DiskRead
#HTPCInfo.DiskWrite

#HTPCInfo.SensorTemperatureCPU1 … CPU4
#HTPCInfo.SensorTemperatureCPUPackage
#HTPCInfo.SensorTemperatureGPU
#HTPCInfo.SensorTemperatureSystem
#HTPCInfo.SensorTemperatureHD0
#HTPCInfo.SensorFanCPU
#HTPCInfo.SensorFanCase
#HTPCInfo.SensorFanGPUFan
#HTPCInfo.SensorVoltageVCC3V
#HTPCInfo.SensorVoltageVSB3V
#HTPCInfo.SensorVoltageBattery

#HTPCInfo.TVServerConnectionState
#HTPCInfo.TVServerDescription
#HTPCInfo.TVServerIPAddress
#HTPCInfo.TVDeviceCount
#HTPCInfo.TVDevice1State … TVDevice4State
#HTPCInfo.TVDevice1Name … TVDevice4Name
#HTPCInfo.TVDevice1Type … TVDevice4Type
#HTPCInfo.TVDevice1Channel … TVDevice4Channel
#HTPCInfo.TVDevice1ChannelName … TVDevice4ChannelName
#HTPCInfo.TVDevice1Enabled … TVDevice4Enabled
#HTPCInfo.TVDevice1SignalLevel … TVDevice4SignalLevel
#HTPCInfo.TVDevice1SignalQuality … TVDevice4SignalQuality
#HTPCInfo.TVDevice1Recording … TVDevice4Recording
#HTPCInfo.TVDevice1TimeShifting … TVDevice4TimeShifting
#HTPCInfo.TVDevice1GrabbingEPG … TVDevice4GrabbingEPG
#HTPCInfo.TVClientConnectionState
#HTPCInfo.TVClient1Name … TVClient3Name
#HTPCInfo.TVClient1IPAddress … TVClient3IPAddress
#HTPCInfo.TVClient1Active … TVClient3Active
#HTPCInfo.TVClient1Stream … TVClient3Stream
#HTPCInfo.TVClient1StreamName … TVClient3StreamName

State markers (`TVDevice…State`, `TVClient…State`) hold the short prefix
`TV: ` (timeshift), `Rec: ` (recording) and `EPG: ` (EPG grab), combined in that
order when several apply, empty when the card/client is idle. The marker belongs
in front of the channel/stream name, not in front of the device name, so
`TVDevice…Name` and `TVClient…Name` are plain and `TVDevice…Channel` /
`TVClient…Stream` already carry it:
`#HTPCInfo.TVDevice1Name (#HTPCInfo.TVDevice1Type) Signal: 95/100 #HTPCInfo.TVDevice1Channel`
renders as `Hauppauge WinTV-dualHD (DVB-C) Signal: 95/100 TV: Das Erste HD`.
Use `TVDevice…ChannelName` / `TVClient…StreamName` (raw name, no marker) plus
`…State` when a skin needs its own wording; then do not add the marker twice.
When a card has no channel (EPG grab only), `Channel` stays empty on purpose -
a lone `TV: ` at the end of the line would be noise.
`#HTPCInfo.TVActiveStreams` counts the listed clients (RTSP streams or local
timeshift/recording users), not the time shifting cards.

#HTPCInfo.SoundDevice1Name
#HTPCInfo.SoundDevice1Manufacturer
#HTPCInfo.DisplayDevice1Description
#HTPCInfo.DisplayDevice1DriverVersion
#HTPCInfo.KeyboardDevice1Name
#HTPCInfo.PointingDevice1Name
#HTPCInfo.OpticalDrive1Description
#HTPCInfo.OpticalDrive1Type
#HTPCInfo.OpticalDrive2Description
#HTPCInfo.OpticalDrive2Type

#HTPCInfo.SectionView
#HTPCInfo.SectionName
#HTPCInfo.Status
#HTPCInfo.ReportText
#HTPCInfo.FooterText
```

Translation properties:

```
#HTPCInfo.TranslationActive, TranslationDevice, TranslationDisplayDevice,
TranslationDrive, TranslationDriveDevice, TranslationDriveInterface,
TranslationDrivePartition, TranslationDriveRead, TranslationDriveType,
TranslationDriveUsage, TranslationDriveWrite, TranslationFree,
TranslationKeyboardDevice, TranslationMachine, TranslationMachineBIOS,
TranslationMachineModel, TranslationMachineName, TranslationMemory,
TranslationMemoryPagefileUsage, TranslationMemorySize, TranslationMemoryUsage,
TranslationNetwork, TranslationNetworkExternalIPAddress, TranslationNetworkGroup,
TranslationNetworkIPAddress, TranslationNetworkReceived, TranslationNetworkSent,
TranslationNetworkTraffic, TranslationOpticalDriveDevice, TranslationOS,
TranslationOSVersion, TranslationPointingDevice, TranslationProcessor,
TranslationProcessorCore, TranslationProcessorType, TranslationProcessorUsage,
TranslationSensor, TranslationSensorFan, TranslationSensorTemperature,
TranslationSensorVoltage, TranslationSoundDevice, TranslationSystem,
TranslationTVClient, TranslationTVDevice, TranslationTVDeviceSignalLevel,
TranslationTVDeviceSignalQuality, TranslationTVDeviceType, TranslationTVServer,
TranslationUpTime (alias TranslationUptime), TranslationUsed
```

## Customising

1. Copy `Skins\Generic\HTPCInfo.xml` into your skin folder as `HTPCInfo.xml`.
2. Adjust positions, fonts and textures.
3. Keep the control IDs and types unchanged.
4. Do not change the window ID.

The included layout uses `black.png` as background and labels only, so it does
not depend on skin-specific HTPCInfo media. Existing original HTPCInfo skins
with image gauges keep working because `ProcessorGauge`, `MemoryGauge` and
`Drive1Gauge` … `Drive4Gauge` are set to `HTPCInfo/Bar/000.png` …
`HTPCInfo/Bar/100.png`.
