# Security policy

## Supported versions

Only the latest release gets security fixes.

## Reporting a vulnerability

Please do not open a public issue for a security problem.

Use GitHub's private reporting: open the repository's **Security** tab and choose **Report a vulnerability**. Include the version, your Windows version, steps to reproduce and the impact you see. You get a reply when the report is triaged.

## What the app can change

VZN Booster changes Windows settings on purpose. Each change is listed in the app, logged and, where Windows allows it, reversible from the Restore page. It does not change Defender, the firewall, SmartScreen, UAC, Windows Update or essential services. Commands run only from an allowlist (`OperationCatalog`).

## Known issue: WinRing0 driver in LibreHardwareMonitorLib 0.9.4

Hardware sensors come from LibreHardwareMonitorLib 0.9.4. When the app runs as administrator, that library loads the WinRing0 kernel driver to read some CPU and motherboard sensors. WinRing0 has a known vulnerability (CVE-2020-14979) that lets local programs access hardware, and Microsoft Defender reports it as `VulnerableDriver:WinNT/Winring0`.

What this means for you:

- Without administrator rights the driver does not load, and the affected sensors show as unavailable.
- If Defender quarantines the driver, the rest of the app keeps working.

Planned fix: move to a LibreHardwareMonitorLib release that uses the PawnIO driver instead of WinRing0. PawnIO has to be installed separately, so that change needs its own setup step and testing on real hardware.

## Secrets

Older releases (1.5.x) embedded a licensing secret in the binary. Licensing has been removed and the secret is no longer used or present in the source. Never commit secrets: release workflows read them from GitHub Actions secrets.
