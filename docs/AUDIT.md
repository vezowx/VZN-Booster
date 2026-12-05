# VZN Booster audit and refactor report

Date: 2026-12-05. Branch: `claude/project-thread-hktw14`.

Status labels used below:

- **Implemented, unit tested**: code changed and covered by automated tests that pass.
- **Implemented, build checked**: code compiles (XAML included) but needs a run on Windows. Steps are in `docs/MANUAL-TESTS.md`.
- **Proposed**: not done. Reason given.

No feature in this report was tried by hand on a Windows PC. The work was built and tested on Linux with the .NET 8 SDK (`-p:EnableWindowsTargeting=true`). WPF can't run there, so no screen was seen and no real registry, driver or network change was made. CI also builds and runs the tests on a Windows runner.

## 1. Starting point

- `main` (last commit 2026-10-22) did not hold the code that shipped. Tags v1.0.5 to v1.5.2 all point at one commit, and 1.5.x was built from uncommitted local changes.
- The shipped 1.5.2 build (`VZN.VznBooster-1.5.2-full.nupkg` from the update feed) was decompiled with ILSpy, and its XAML was recovered from BAML. The existing test suite passes against the recovered code, which confirms the recovery.
- The shipped binaries embed the PWFAuth app secret in assembly metadata. The secret was not committed. **The owner should rotate it.**
- `release.yml` failed on every run: it used Bash syntax (`${GITHUB_REF_NAME#v}`) under PowerShell, so the version was empty.

## 2. Architecture problems found

| Problem | Effect | Status |
|---|---|---|
| Source of shipped releases not in git | Nobody could build or review the real app | Implemented: source rebuilt from 1.5.2 (commit ed4f4d1) |
| Each page had its own `DispatcherTimer` with ad hoc overlap guards | Performance page stopped sampling for good after one error. Hardware and Home ticks were fire-and-forget, so exceptions went unobserved | Implemented, unit tested: shared `SamplingLoop` |
| Counters and the sensor driver disposed while a sample could still use them | Race on page change | Implemented: `StopAsync` waits for the sample in flight before disposing |
| Error dialog text said details were written to `crash.log`, but nothing was written | Lost diagnostics | Implemented: `ShowError` now logs |
| Background errors shown as modal dialogs | A failing sensor could block the UI repeatedly | Implemented: background errors go to `crash.log` and the status bar, once per failure streak |
| Licensing required network and a server secret | No offline use, secret in binary | Implemented: removed (section 9) |
| Two languages with a picker, Portuguese in most code paths | Mixed-language UI | Implemented: English only, extensible table (section 4) |

## 3. Performance and monitoring

**Implemented, unit tested** (`MonitoringLoopTests`, 11 tests):

- `SamplingLoop` (Core/Monitoring): samples run one after another, never in parallel. The interval is read before each wait. `Reschedule()` applies a new interval at once. After a failure the wait doubles per failure, capped at 30 s, and the loop keeps going. Only the first failure of a streak is reported.
- Setting `MonitorIntervalMs`: 250 to 5000 ms, default 5000 ms, clamped on load. Older settings files with `MonitorIntervalSeconds` fall back to the default.

**Implemented, build checked**:

- Settings has a "Live monitoring interval" slider (250 ms steps) with a new dark `Slider` style.
- Home, Performance, Hardware and Network traffic use the loop. Costly reads keep their own floor: processes every 2 s, drives every 10 s (Performance) or 30 s (Home), LibreHardwareMonitor sensors and network traffic at most once per second.
- Nothing samples while its page is closed.

## 4. Localization

**Implemented, unit tested**: all UI text is English (about 1,200 strings translated, decompiler artifacts fixed). English is the default. `Loc` resolves keys with a fallback to English. With one language registered, `{loc:Tr}` returns a plain string with no binding, so there is no runtime cost. Adding a language means adding a table to `Strings.Languages`. Live language switching through `Loc.LanguageChanged` is kept for when a second language exists.

**Proposed**: test method names are still in Portuguese. They don't reach users.

## 5. TCP/IP reset diagnosis

**Root cause**: `netsh int ip reset` resets several registry areas and prints one line per step. On many PCs one key is protected (the NSI key under `HKLM\SYSTEM\CurrentControlSet\Control\Nsi\...`). That step prints "Access is denied." and the command exits with code 1, even though every other step succeeded. 1.5.x treated any non-zero exit code as "failed".

**Implemented, unit tested** (`NetshResetAnalyzerTests`):

- `NetshResetAnalyzer` parses each step and reports Success, PartialSuccess, AccessDenied, NotElevated, MissingExecutable, TimedOut, Cancelled or Failed, with a headline, detail and the steps that were not reset. Access denied is detected in English and through the localized Windows message, so non-English Windows works.
- `SystemOperationExecutor` now classifies failures: not confirmed, not elevated, missing executable (checked before start and from Win32 errors 2 and 3), start failure, timeout, non-zero exit and cancelled.

**Implemented, build checked**: before a TCP/IP reset the UI lists adapters with a static IPv4 address, since the reset clears them. The result shows the headline and any step that was not reset. The catalog warnings say the reset cannot be undone automatically.

## 6. Tweaker

**Implemented, unit tested**:

- 12 categories: Performance, CPU and scheduling, Memory, Gaming, Windows UI, Privacy, Background services, Startup, Storage, Network, Power, Responsiveness. Each one has tweaks or a written reason with a pointer to the page that covers it. Categories were not padded with undocumented values.
- Every tweak has: name, summary, exact registry change, goal, expected benefit with an honesty label, when it helps, drawbacks, risk, restart need, compatibility (min and max build), admin need, and a documentation link where Microsoft documents it.
- The engine (unchanged in design, already solid in 1.5.2) detects state, saves the original value or its absence, applies, verifies by reading back, rolls back on a failed write, restores with conflict detection, and logs before and after values.
- Tests check: unique ids, no duplicate registry values across tweaks, every category covered, no security, update or service keys, retired tweaks hidden but restorable, and the backup layout of every existing id unchanged.

**Bugs fixed in the 1.5.2 catalog**:

- "Web results in Start search" wrote `DisableSearchBoxSuggestions` under `...\CurrentVersion\Search`, where Windows does not read it. The old id is now retired (undo only) and replaced by `privacy.websearch`, which sets the user policy under `Software\Policies\Microsoft\Windows\Explorer`. Standard users can't write that key, so the engine now refuses apply and undo without administrator rights and writes nothing.
- `SubscribedContent-338389Enabled` was labeled "Start menu suggestions". It is the "Get tips and suggestions when using Windows" switch. Relabeled, id kept.

**New tweaks**: show file name extensions, language list for websites, app launch tracking, online speech recognition (the last three from Microsoft's privacy settings documentation). New "Privacy" profile.

**Considered and rejected** (undocumented or no measurable effect): Win32PrioritySeparation values, turning off power throttling through the registry, hardware-accelerated GPU scheduling through `HwSchMode` (only third-party sources document it; use Windows Settings), NetworkThrottlingIndex and SystemResponsiveness, disabling Nagle, LargeSystemCache, DisablePagingExecutive, StartupDelayInMSec, Delivery Optimization download mode (the default is already LAN only), disabling SysMain.

**Proposed**: an HKLM registry accessor with a path allowlist, for documented machine-wide settings such as Fast startup (`HiberbootEnabled`). Not done because it widens what the app can write and needs testing on Windows.

## 7. Cleaner

Reviewed. The 1.5.2 cleaner already scans before deleting (preview with sizes), reports progress, supports cancellation, validates every path against its category root, skips files in use, empties the Recycle Bin through the shell API, cleans browser cache folders only (no passwords, cookies, history, sessions or extensions) and skips a browser while it is open. Prefetch cleaning is opt-in, marked advanced and explains it usually makes launches slower. One label fixed.

**Status**: existing tests pass. No functional change was needed.

## 8. Network

- DNS profiles: Cloudflare, Google, Quad9, Control D (unfiltered and malware filter) and AdGuard, with a flag for profiles that filter domains. Addresses were checked against the providers' docs on 2026-12-05. DNS changes save the previous servers and restore them. **Implemented, unit tested.**
- Game latency results are labeled as indirect estimates and never as measured. **Existing, unit tested.**
- Traffic uses the shared monitoring loop and retries after errors instead of stopping. **Implemented, build checked.**
- **Proposed**: a latency and traffic history chart. Not done in this pass.

## 9. Licensing removal

**Implemented, build checked**: PWFAuth package, `LicenseService`, the license window and the embedded secret are gone. Startup no longer needs a network connection. A leftover `license.dat` is deleted on first run. Unhandled exceptions on the UI thread and in tasks are now logged.

## 10. Hardware sensors

- `LibreHardwareMonitorSensorReader` reads under a lock, updates sub-hardware, falls back by vendor for AMD, Intel and NVIDIA sensor names, and drops non-finite values so they show as unavailable instead of 0. **Implemented, unit tested** for the parsing parts.
- Sensor reads are capped at once per second.
- **Known issue**: LibreHardwareMonitorLib 0.9.4 embeds the WinRing0 driver, which Microsoft Defender flags as `VulnerableDriver:WinNT/Winring0` (CVE-2020-14979). It loads only when the app runs as administrator. Documented in `SECURITY.md`. **Proposed**: move to a PawnIO-based release, which needs a separate PawnIO install and hardware testing.

## 11. UI

**Implemented, build checked**: dark `Slider` style, monitoring card in Settings, category notes and registry and source lines on Tweaker cards. All XAML compiles.

**Proposed**: a broader visual pass (spacing, typography, consistent card headers). Not done because it needs to be seen on Windows to judge.

## 12. Open-source preparation

**Implemented**: `LICENSE` (MIT), `THIRD-PARTY-NOTICES.md`, English `README.md`, `CONTRIBUTING.md`, `CODE_OF_CONDUCT.md` (Contributor Covenant 2.1 by reference), `SECURITY.md`, issue forms, PR template, `docs/MANUAL-TESTS.md`.

License compatibility: every dependency is MIT or Apache-2.0, except LibreHardwareMonitorLib (MPL-2.0), which is used unmodified as a binary. MPL-2.0 is file-level copyleft, so an MIT application can use it.

**Owner actions**: enable private vulnerability reporting in the repository settings, add the `UPDATES_REPO_TOKEN` secret for releases, and rotate the old PWF secret.

## 13. Build and CI

- `ci.yml` (new): build and test on `windows-latest` for pushes and pull requests.
- `release.yml` rewritten in PowerShell: validates the tag, tests, publishes, packs with Velopack and uploads to the update feed and to this repository's release.
- `ci.yml` runs on the open pull request. `release.yml` has not run yet, because it runs only on a version tag.

## 14. Test and build results (Linux, .NET SDK 8.0.428)

- `dotnet build VznBooster.sln -p:EnableWindowsTargeting=true`: 0 errors.
- `dotnet test tests/VznBooster.Core.Tests`: 278 passed, 0 failed.
- GitHub Actions `ci.yml` on `windows-latest`: build and tests passed for every commit pushed in this pass (last: d026a95). This is a real Windows build, but tests still use simulated system access.
- A few hundred compiler warnings, almost all nullable-reference warnings left by the decompiler (CS8600 and related). They don't change behavior. **Proposed**: clean them file by file.

## 15. Remaining work

1. Run `docs/MANUAL-TESTS.md` on Windows 10 and 11, as standard user and as administrator.
2. Replace the WinRing0 driver path (PawnIO).
3. Clean up nullable warnings from the decompiled code.
4. HKLM tweaks with an allowlist, if wanted.
5. Network history chart and a visual polish pass.
