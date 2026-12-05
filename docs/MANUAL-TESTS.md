# Manual tests on Windows

The automated tests (`dotnet test`) use a simulated registry, network, processes and Recycle Bin. These steps check what only exists on a real Windows PC.

Run them in order and write down each result. If something fails, copy the message on screen and the matching entry in **Logs**.

Requirements: Windows 10 or 11 x64, the .NET 8 SDK, and a Windows restore point created by hand before the riskier steps (Prefetch, Recycle Bin, Tweaker).

## 0. Startup and navigation
1. Run `dotnet run --project src/VznBooster.Desktop`. The window opens with no error and without administrator rights.
2. Open every page in the sidebar. Each one shows real content.
3. Collapse and expand the sidebar. Only icons stay visible when collapsed, and hovering an icon shows its name. In Settings, turn on "Reduce animations" and repeat: no animation.
4. There is no activation or license window, and the app works with the network unplugged.

## 1. Privacy
1. Network > adapters: IPs show as `192.168.***.***` or `***.***.***.***`, and IPv6 is fully masked.
2. Click the eye next to "IP addresses": only the IPs are revealed, the gateway stays hidden. Hovering the eye does not show the value.
3. Wait for the configured interval (30 s by default) or change page: the values hide again.
4. "Use gateway": the target box shows "default gateway", never the address, and the result does not show it either.
5. Home: computer name and user name are hidden, each with its own eye.
6. Settings > "Keep visible during the session": reveal a value, change page, and it stays visible. Switch back to the default.
7. After any operation, open `%LOCALAPPDATA%\VznBooster\logs\operations.jsonl`: no full IP, MAC address or secret appears.

## 2. Network
1. Ping the gateway (10 samples): the statistics match `ping` in a command prompt (precision is whole milliseconds).
2. A host that doesn't exist: a resolution failure message, no freeze. Cancel a long test: no partial result.
3. Unplug the cable or turn off Wi-Fi and repeat: 100% loss and "Unavailable", no invented numbers.
4. Traffic: totals and speeds update at the monitoring interval from Settings, never faster than once a second.

## 2b. DNS
1. "Compare DNS": each provider (and the adapter's current DNS, if any) shows average, min, max, jitter and failures. The verdict names a winner only with a gap of at least 3 ms and 20%. Run it twice: numbers vary, and the app says "no significant difference" when that is the case.
2. On a network that blocks UDP 53, servers show failures and the verdict says there is not enough data.
3. "View plan" with an adapter and a profile: shows the current DNS (masked), the new DNS and warnings. Nothing changes.
4. Without administrator rights, "Apply DNS" refuses and explains how to restart as administrator. No backup is created.
5. As administrator, "Apply DNS" requires the address acknowledgment. After applying, check with `ipconfig /all`, and in Restore: a backup "Applied and verified" holds the previous DNS.
6. "Restore previous DNS": returns to automatic (DHCP) or the previous manual servers. Only the chosen adapter changes.
7. Compare each profile's addresses with the provider's official documentation (Cloudflare, Google, Quad9, Control D, AdGuard).

## 2c. Network diagnostics and repairs
1. "Diagnose my network" lists findings from most to least serious, or says nothing was found, with the note that a short measurement is not proof. Nothing changes.
2. Compare gateway and DNS with `ping <gateway>` and `nslookup example.com <your DNS>`.
3. VPN: connect a VPN and repeat: "VPN detected and apparently connected" with the adapter name. Disconnect: "Possible VPN, not confirmed" or "No evidence".
4. Proxy: turn on a proxy in Windows Settings and repeat: "Proxy configured". VZN Booster does not change proxies.
5. Without administrator rights, every repair refuses and explains how to restart as administrator.
6. As administrator, "Flush DNS cache" asks for confirmation, then shows gateway and DNS numbers before and after, with the note that a successful command does not prove an improvement.
7. "Renew DHCP lease": the connection can drop for a few seconds. The app waits and measures again.
8. "Reset Winsock" and "Reset TCP/IP" require the acknowledgment and say a restart is needed. Before the TCP/IP reset, adapters with a static IPv4 address are listed.
9. TCP/IP reset result: on many PCs `netsh int ip reset` exits with code 1 because one registry key is protected. The app must report a partial reset with the list of steps that were not reset, not a plain failure. Check the full output in Logs.
10. Check Logs: each repair appears with its real result.

## 2d. Gaming network
1. Search "valo": only Valorant appears. Pick a game: its regions appear.
2. "Estimate" for a region: the result says it is an indirect estimate with low confidence, with TCP handshake average, jitter and loss, and notes that the match server itself is not measured. It never says "Measured".
3. Compare with `Test-NetConnection <host> -Port 443` in PowerShell: same order of magnitude.
4. Unplug the network and repeat: "Unavailable", no numbers.

## 2e. Performance
1. CPU total, one bar per core, and the reported frequency. Compare with Task Manager: close, not identical.
2. RAM: used, available, total and committed memory.
3. Processes: search by name and PID, sort by CPU and RAM, and check that the type (System, Service, App, Background) makes sense. Paths hide your user name.
4. Leave the page: Task Manager shows VZN Booster stops using extra CPU.
5. Settings > Live monitoring interval: move the slider from 5 s to 250 ms with the Performance page open in another step. Updates speed up at once, without reopening the page. Move it back.

## 2f. Hardware
1. Compare CPU model, BIOS, graphics cards, memory, disks, Windows version and resolution with System Information (msinfo32).
2. Each row shows its source. Anything not read shows as "unavailable".
3. Live sensors refresh at the monitoring interval, never faster than once a second. Sensors that a CPU or GPU does not expose show as unavailable, never as 0.
4. "Export report" without the option checked: the .txt has no computer or account name. With the option checked, the dialog warns and the file includes them.

## 2g. Startup
1. Compare the list with Task Manager's Startup tab: same user items and same state. Machine-wide items are read-only.
2. Disable a test item: the dialog explains the effect, and Task Manager then shows it as Disabled. The program stays installed.
3. In Restore, the backup for that item is "Applied and verified". Restore it and check Task Manager.
4. Conflict: disable it in VZN Booster, enable it in Task Manager, then restore: the app warns about the conflict.
5. Items with security product names require the acknowledgment before disabling.

## 2h. Tools
1. Each "Open" button opens the matching Windows tool. On editions without the tool, the status bar shows a message.
2. Without administrator rights, SFC and DISM refuse. As administrator they ask for confirmation and warn about time and load. Cancel one midway: nothing is left pending.
3. The result shows the exit code and the last output lines. Check Logs.

## 2i. Logs and closing programs
1. Filter by result, category and period. Text search combines with the filters.
2. "Export text" and "Export JSON" without the option checked: no user name, computer name, IP, MAC or secret, and the header says data was hidden.
3. Performance > Processes: open Notepad with unsaved text and use "Close". Notepad asks to save, and VZN Booster reports the process is still running. Nothing is forced.
4. Only then does a second dialog offer "Force close" with an acknowledgment. Check Logs for `process.close:` and `process.kill:`.
5. System processes, services, security components, Explorer and VZN Booster itself have no Close button.

## 3. Home
1. CPU and RAM move in real time. Compare with Task Manager.
2. Leave Home: CPU use of VZN Booster drops at rest.
3. Disks: free space matches File Explorer.
4. "Measure latency" measures only when clicked.

## 4. Cleaner (start with the user TEMP folder)
1. Scan only "User temporary files". Compare the estimate with the Properties of `%TEMP%`.
2. Clean: the dialog lists the category and warns it can't be undone. Cancel once (nothing deleted), then confirm.
3. Result: removed, skipped (files in use) and the measured change in free space. Check Logs.
4. File in use: open a file in TEMP with another program and clean: the file is skipped and counted.
5. Browser: with Chrome open, its cache is skipped. Close it and clean: sign-ins and history stay.
6. Recycle Bin: put a test file in it, scan (count matches) and empty it on all drives.
7. Prefetch (advanced): without administrator rights items are skipped. As administrator the dialog requires the acknowledgment, and only `.pf` files are removed.

## 5. Tweaker (one low-risk tweak at a time, for example "Transparency effects")
1. States come from the registry (Applied, Not applied). Choosing a profile or ticking a box applies nothing.
2. Every category shows tweaks or a note that explains where to go instead.
3. Apply "Transparency effects": the dialog shows what changes, the benefit, drawbacks and how to undo it. Confirm: transparency turns off and the state becomes "Applied".
4. Logs: entry `tweak.apply:ui.transparency` with before and after values and the backup id. Restore: backup "Applied and verified".
5. Undo: the previous state returns and the backup becomes "Undone and verified".
6. Conflict: apply again, change transparency in Windows Settings, then undo: the app warns and overwrites only after a second confirmation.
7. Sign-out tweaks (minimize animation, submenu delay): the message asks you to sign out, and the effect appears only after.
8. "Web results in Start search" without administrator rights: refused, nothing written. As administrator: applied, then undone.
9. Windows 11: "Microsoft Store apps in the background" shows as unavailable.
10. In Registry Editor, check that each value matches the "Registry" line in the card details, and nothing else changed.

## 6. Permissions and restore point
1. Settings > Permissions shows "standard user". "Restart as administrator" opens UAC. Cancelling UAC keeps the app open with a message.
2. Restore > "Create restore point" without administrator rights refuses with guidance.
3. As administrator with System Protection on: creates and verifies the point. A second one right after: Windows can limit points to one per 24 hours, and the app must say no new point appeared instead of claiming success.

## 7. Failures and limits
1. Close the app during a large cleanup. On reopening nothing is corrupted.
2. Delete `%LOCALAPPDATA%\VznBooster\settings.json`: the app opens with defaults (privacy on, monitoring every 5 s).
3. Corrupt `settings.json`: the app opens with defaults and says so in the status bar.
4. A broken sensor or counter does not stop live monitoring: the status bar shows one message, and the page keeps retrying.
