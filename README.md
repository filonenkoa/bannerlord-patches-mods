# Bannerlord Patches & Mods

Patches and small mods for **Mount & Blade II: Bannerlord 1.5.7**.

| Project | Kind | Purpose |
|---|---|---|
| [`CompanionRespec157`](CompanionRespec157) | Managed mod | Respec perks / attributes / focus for the main hero and companions, skill hotkeys, and a `Ctrl+Numpad*` battle helper. |
| [`WarSailsCrashFix`](WarSailsCrashFix) | Managed Harmony patch | Stops the War Sails (NavalDLC) quest from destroying an already destroyed party at the end of the naval set-piece battle. |
| [`NativeBattleGuard`](NativeBattleGuard) | Native code guard | Guards two `TaleWorlds.Native.dll` battle-effect paths that dereference a null main-agent pointer after the player agent leaves the battle. |

All modules are independent and can be enabled separately in the launcher.

## Requirements

- Mount & Blade II Bannerlord **v1.5.7** (all projects are bound to this version).
- `CompanionRespec157`: no extra dependencies.
- `WarSailsCrashFix`: **Harmony** (`Bannerlord.Harmony`) must be installed and enabled.
- `NativeBattleGuard`: no extra dependencies; it verifies the exact native build before patching and refuses to touch unknown code.
- War Sails / NavalDLC is optional; `CompanionRespec157` and `NativeBattleGuard` also work without it.

## Build

Each project has its own `build.ps1`. The default game directory is
`G:\Games\Mount & Blade II Bannerlord`; override it with `-BannerlordDir`.

```powershell
# one project
powershell -NoProfile -ExecutionPolicy Bypass -File .\CompanionRespec157\build.ps1
powershell -NoProfile -ExecutionPolicy Bypass -File .\WarSailsCrashFix\build.ps1
powershell -NoProfile -ExecutionPolicy Bypass -File .\NativeBattleGuard\build.ps1

# or all three
powershell -NoProfile -ExecutionPolicy Bypass -File .\build-all.ps1
```

Each build produces `dist\Modules\<ModuleId>` plus a Vortex-ready zip in `dist\`.

## Install

Copy `dist\Modules\<ModuleId>` into `<game>\Modules\`, or install the zip with Vortex
("Install from file"). Enable the module in the launcher mod order.

`tools\install-module.ps1` can copy a built module and verify the installed DLL hash:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\tools\install-module.ps1 `
  -Src .\CompanionRespec157\dist\Modules\CompanionRespec157 `
  -Dst 'G:\Games\Mount & Blade II Bannerlord\Modules\CompanionRespec157'
```

## Notes

- `NativeBattleGuard` edits native code in memory at runtime. It verifies the original instruction
  bytes first; on a different game build it logs `INSTALL FAILED` and changes nothing. Some antivirus
  products may flag runtime code patching as a false positive.
- Crash analysis and decompiled game sources are intentionally **not** committed here.
- All projects are licensed under the MIT license in [`LICENSE`](LICENSE).
