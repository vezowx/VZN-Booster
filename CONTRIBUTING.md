# Contributing

Thanks for helping. This project changes real Windows settings, so the bar for correctness is high.

## Before you start

- Open an issue for anything larger than a small fix, so we can agree on the approach.
- Keep pull requests focused on one change.

## Development setup

1. Install the .NET 8 SDK.
2. `dotnet build VznBooster.sln`
3. `dotnet test tests/VznBooster.Core.Tests`
4. `dotnet run --project src/VznBooster.Desktop` (Windows only)

## Rules for system changes

Every change to Windows (registry, files, commands) must:

- Read and save the original state before changing anything.
- Verify the result after applying, and report a failure if verification fails.
- Be undoable from the Restore page, or say clearly that it can't be undone.
- Log what ran, with personal data masked.
- Run only allowlisted commands through `OperationCatalog` and `SystemOperationExecutor`.

## Rules for tweaks

A new tweak in `TweakCatalog` must:

- Use a value documented by Microsoft (Settings, Control Panel, a policy or official docs). Put the link in `Source` when there is one.
- Have a measurable or clearly described effect. No placebo tweaks.
- Not touch security features, Windows Update or services.
- Fill every field: summary, exact change, goal, benefit, when it helps, drawbacks, compatibility.
- Never change the `Changes` list of an existing id. Old backups depend on its order. Add a new id and mark the old one `Retired`.

## Code style

- C# 12, .NET 8, nullable enabled.
- Logic goes in `VznBooster.Core` with tests. The Desktop project holds UI only.
- UI text goes in `src/VznBooster.Desktop/Localization/Strings.cs` and is used through `{loc:Tr Key}` or `Loc.T("Key")`.
- Write user-facing text in plain English: short sentences, no promises of speed gains.

## Tests

- Add tests for any logic you change. Use the fakes in the test project instead of the real registry or network.
- Run `docs/MANUAL-TESTS.md` steps that touch your change on a real Windows PC, and say which ones you ran in the pull request.

## Translations

The app ships in English. To add a language, add a table next to `Strings.En` and register it in `Strings.Languages`. Missing keys fall back to English.
