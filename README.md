# VZN Booster

A Windows 10 and 11 utility to monitor your PC, clean safe caches, apply reversible tweaks and diagnose your network. It shows what each action changes, saves the previous state, and never promises FPS or ping gains.

[Download the latest release](https://github.com/vezowx/VZN-Booster/releases)

## What it does

| Page | What you get |
|---|---|
| Home | Live CPU and RAM, drives, connection and recommendations based on measured values |
| Performance | Per-core CPU, memory, processes, disk activity, power plan switch with restore, working-set trimming with a measured result |
| Network | Adapters, traffic, ping, DNS comparison and reversible DNS change (Cloudflare, Google, Quad9, Control D, AdGuard), diagnostics, repairs, speed test, game latency estimates clearly labeled as estimates |
| Cleaner | Scan first, then clean temp files, caches, shader caches, crash dumps and the Recycle Bin. Browser cleaning removes cache only, never passwords, cookies, history or profiles |
| Tweaker | Documented registry tweaks in 12 categories, each with what it changes, why, drawbacks, compatibility, a backup of the original value and verification |
| Hardware | Inventory from the registry and WMI, plus live sensors from LibreHardwareMonitor |
| Startup | Enable and disable startup entries for your user, with backup and conflict detection |
| Tools | Shortcuts to Windows tools, SFC and DISM checks |
| Restore | Every backup the app created, with one-click restore and restore points |
| Logs | Every operation with its parameters, result and duration, exportable with personal data masked |

The app needs no account, key or network connection for normal use. Updates are checked against this project's release feed, and you can turn that off in Settings.

## Principles

- Measure, don't guess. Values that were not read show as "unavailable", never as an estimate.
- Every system change is reversible where Windows allows it. The original value is saved first and verified after.
- No change to Defender, the firewall, SmartScreen, UAC, Windows Update or essential services.
- Results depend on your hardware, drivers and Windows version. The app says so where it matters.

## Requirements

- Windows 10 or 11, x64
- Administrator rights only for actions that need them (DNS changes, network repairs, system caches, some sensors). The app runs without them and tells you when an action needs them.

## Build from source

You need the .NET 8 SDK.

```
git clone https://github.com/vezowx/VZN-Booster.git
cd VZN-Booster
dotnet build VznBooster.sln -c Release
dotnet test tests/VznBooster.Core.Tests
dotnet run --project src/VznBooster.Desktop
```

On Linux or macOS the solution builds with `-p:EnableWindowsTargeting=true` and the core tests run, but the app itself runs only on Windows.

## Project layout

- `src/VznBooster.Core`: platform logic (monitoring, cleaning, tweaks, networking, backups, logging). No UI.
- `src/VznBooster.Desktop`: WPF app (MVVM, views, localization).
- `tests/VznBooster.Core.Tests`: xUnit tests with simulated registry, network, processes and Recycle Bin.
- `docs/MANUAL-TESTS.md`: steps to check what only a real Windows PC can show.
- `scripts/Publish-Velopack.ps1`: local release build.

## Data and privacy

Settings, backups and logs live in `%LOCALAPPDATA%\VznBooster`. Logs mask IPs, MAC addresses, user names and secrets. Nothing is sent anywhere except the optional update check and the network tests you start yourself.

## Contributing

See [CONTRIBUTING.md](CONTRIBUTING.md). Report security problems as described in [SECURITY.md](SECURITY.md).

## License

MIT. See [LICENSE](LICENSE) and [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md).
