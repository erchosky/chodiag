# Third-party notices

This file summarizes third-party components used by Chodiag. It is not legal advice.

## NuGet dependencies

Direct dependencies:

- `LibreHardwareMonitorLib 0.9.6` - MPL-2.0 - sensor access.
- `System.Diagnostics.EventLog 10.0.12` - MIT - structured Windows Event Log access.
- `System.Management 10.0.12` - MIT - Windows WMI access.

Transitive dependencies observed with `dotnet list package --include-transitive`:

- `BlackSharp.Core 1.0.7` - MPL-2.0.
- `DiskInfoToolkit 1.1.2` - MPL-2.0.
- `HidSharp 2.6.4` - Apache-2.0.
- `Mono.Posix.NETStandard 1.0.0` - Microsoft package; see package license URL.
- `RAMSPDToolkit-NDD 1.4.2` - MPL-2.0.
- `System.CodeDom 10.0.12` - MIT.
- `System.IO.Ports 10.0.3` - MIT.
- `System.IO.FileSystem.AccessControl 5.0.0` - MIT.
- `Microsoft.NET.ILLink.Tasks 10.0.12` - MIT, build-only tooling pinned privately for reproducible single-file publishing.

## External disk tools

Chodiag does not include third-party disk-health executables.

Chodiag does not execute external disk tools, installers, services, setup programs or PATH-resolved disk utilities. Deep disk health must be checked manually with specialized tools outside Chodiag if needed.

## Optional local assets

- `assets/soundtrack.mp3`, if present, is music provided by the user / generated externally.
- Chodiag only attempts to play it locally.
- Chodiag does not download music, generate music or require music for diagnostics.
- If this package is published publicly, remove the soundtrack unless redistribution rights are clear.

## Optional online services

- Cloudflare Speed Test endpoints are used only when `--online` or complete diagnostic mode is selected:
  - `https://speed.cloudflare.com/__down?bytes=12000000`
  - `https://speed.cloudflare.com/__up`
- These requests are used to estimate download/upload throughput and HTTP latency. Chodiag does not install anything and does not change network configuration.

## Distribution notes

- MPL-2.0 dependencies are acceptable for public GitHub distribution, but keep notices and do not remove upstream license terms.
- MIT and Apache-2.0 dependencies are permissive; keep notices.
- The generated self-contained .NET executable includes .NET runtime components. .NET runtime components are generally MIT licensed; keep Microsoft/.NET notices when preparing formal public releases.
