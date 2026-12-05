# HTPC Info for MediaPortal 1.39

A clean-room AnyCPU system information plugin for MediaPortal 1.

## Features

- CPU load
- RAM used/total
- Uptime
- OS version and bitness
- Process count
- Fixed disk free/total
- TV Server service status (optional)
- Configurable refresh interval
- Backdrop, DefaultWideHD, Titan, Apollo and PureVisionHD skin files plus a
  generic fallback for every other installed skin

## Install

The release page provides an MPE1 (recommended) and a ZIP for manual install.

1. Close MediaPortal.
2. Copy `Plugins\Windows\HTPCInfo.dll` to `<MediaPortal>\plugins\windows`.
3. The MPE1 installs the skin files and generic fallback.
4. Enable **HTPC Info** and open its setup to choose the refresh interval and
   whether the TV Server service is shown.

## Keys

- `INFO`: refresh immediately
- `MENU`: settings
- `BACK`: leave the window

## Scope

This is a compact system dashboard, not a full HTPCInfo port. Fan/temperature
sensors, per-core graphs, TV card details and historical charts are not
included in 1.0.0.

## Build

```powershell
.\build.ps1 -MediaPortalPath "C:\Program Files\Team MediaPortal\MediaPortal"
```

## Licence

GNU GPL v3. See `LICENSE`.
