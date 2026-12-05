# Third-party notices

VZN Booster is licensed under the MIT License (see `LICENSE`). It uses the packages below. Each one keeps its own license. Versions are the ones referenced by the projects in `src/` at the time of writing. Check `*.csproj` and `dotnet list package --include-transitive` for the current list.

| Package | Version | License | Used for |
|---|---|---|---|
| LibreHardwareMonitorLib | 0.9.4 | MPL-2.0 | CPU, GPU, storage and board sensors |
| HidSharp (via LibreHardwareMonitorLib) | 2.1.0 | Apache-2.0 | USB HID devices read by LibreHardwareMonitorLib |
| Mono.Posix.NETStandard (via LibreHardwareMonitorLib) | 1.0.0 | MIT | Dependency of LibreHardwareMonitorLib |
| Velopack | 1.2.161 | MIT | Installer and in-app updates |
| Newtonsoft.Json (via Velopack) | 13.x | MIT | Dependency of Velopack |
| System.Management | 9.0.0 | MIT | WMI queries |
| System.Diagnostics.PerformanceCounter | 9.0.0 | MIT | Disk activity counters |
| Other System.* and Microsoft.* packages | various | MIT | .NET runtime libraries |

## MPL-2.0 and LibreHardwareMonitorLib

LibreHardwareMonitorLib is used unmodified, as a NuGet binary. MPL-2.0 is a file-level license: it allows use from an MIT program. If you modify LibreHardwareMonitorLib source files, those files stay under MPL-2.0 and you must make their source available. Source: https://github.com/LibreHardwareMonitor/LibreHardwareMonitor

## Kernel drivers inside LibreHardwareMonitorLib 0.9.4

LibreHardwareMonitorLib 0.9.4 embeds the WinRing0 and InpOut drivers as compressed resources and loads WinRing0 when the app runs as administrator, to read some CPU and motherboard sensors. Microsoft Defender flags WinRing0 as `VulnerableDriver:WinNT/Winring0`. See `SECURITY.md` for what this means and the planned change.

## License texts

- MIT: https://opensource.org/license/mit
- MPL-2.0: https://www.mozilla.org/MPL/2.0/
- Apache-2.0: https://www.apache.org/licenses/LICENSE-2.0
