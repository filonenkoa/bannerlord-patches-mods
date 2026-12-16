# Bannerlord Patches & Mods

Patches and small, independent mods for **Mount & Blade II: Bannerlord 1.5.7**.

All projects are singleplayer-only. You can install any subset, but
`SmithingEssentialsAllItems` is a patch for the external `SmithingEssentials` mod and requires it.

## Modules

| Module | Type | Requires | What it does |
|---|---|---|---|
| [`CompanionRespec157`](CompanionRespec157) | Managed mod, no Harmony | Bannerlord 1.5.7 | Respec perks / attributes / focus for the main hero and companions; skill hotkeys; `Ctrl+Numpad*` sets enemy health to 1. |
| [`WarSailsCrashFix`](WarSailsCrashFix) | Managed Harmony patch | Bannerlord 1.5.7, `Bannerlord.Harmony`, War Sails / NavalDLC | Prevents the naval quest from destroying an already destroyed party at the end of the set-piece battle. |
| [`NativeBattleGuard`](NativeBattleGuard) | Native code guard, no Harmony | Bannerlord 1.5.7 | Guards three `TaleWorlds.Native.dll` battle-effect paths that dereference a null main-agent pointer after the player agent leaves the battle. |
| [`CharacterRenamer157`](CharacterRenamer157) | Managed Harmony patch | Bannerlord 1.5.7, `Bannerlord.Harmony` | Adds a Rename button to the Character Developer screen (the "Character [C]" menu) for every character shown there - the main hero, clan members and companions. |
| [`NavalBallistaOperator157`](NavalBallistaOperator157) | Managed Harmony patch | Bannerlord 1.5.7, `Bannerlord.Harmony`, War Sails / NavalDLC 1.3.7 | Adds a ballista operator slot to every ship with a ballista on the naval deployment screen, remembers the previous companion operator, and lets the player start on the flagship ballista. Accuracy, reload, ammo and damage formulas are untouched. |
| [`ItemCultureTooltip157`](ItemCultureTooltip157) | Managed Harmony patch | Bannerlord 1.5.7, `Bannerlord.Harmony` | Shows the culture of weapons, armor, horses and horse harnesses in inventory, trade and Retinues equipment tooltips. Read-only; does not change item stats or Retinues behaviour. |
| [`ItemMountedTooltip157`](ItemMountedTooltip157) | Managed Harmony patch | Bannerlord 1.5.7, `Bannerlord.Harmony` | Shows whether a weapon can be used mounted in inventory, trade, equipment and Retinues tooltips, with the reason (pike, long bow, bracing, etc.). Read-only; uses the engine's own usage-set flags. |
| [`ReleaseAllPrisoners157`](ReleaseAllPrisoners157) | Managed Harmony patch | Bannerlord 1.5.7, `Bannerlord.Harmony` | Adds a Release all button to the normal party screen that frees every named (hero) prisoner in the main party using the same campaign actions as the party-screen let-go conversation (base relation +4 scaled by Charm/perks/traits). Regular soldier prisoners, healthy or wounded, are left untouched; one batch release event for the released heroes. |
| [`RBMLedgerSaveFix157`](RBMLedgerSaveFix157) | Managed Harmony patch | Bannerlord 1.5.7, `Bannerlord.Harmony`, `RBM` v4.8.2 | Caps RBM Campaign's packed finance and settlement history strings below Bannerlord's per-string save limit, replacing the oldest day columns with `-` so large ledgers do not make saves unloadable. Gameplay values are untouched. |
| [`SmithingEssentialsAllItems`](SmithingEssentialsAllItems) | Managed Harmony patch | Bannerlord 1.5.7, `Bannerlord.Harmony`, `SmithingEssentials` v3.4.0 | Removes Smithing Essentials' 100-damage and `blunt` filters so ordinary bows, crossbows, arrows and bolts from every mod (including RBM quivers/arrows) appear in the smelter and research/crafting catalogue. |

Each module has its own README with hotkeys, exact install steps, limitations and build instructions.

## Quick install

1. Build the module(s) you need (see below), or use a pre-built zip.
2. Copy `dist\Modules\<ModuleId>` into `<game>\Modules\`, **or** install the zip with Vortex
   ("Install from file").
3. Enable the module in the launcher mod order and deploy.

For `WarSailsCrashFix`, `Bannerlord.Harmony` must also be installed and enabled. Enable it **before**
`WarSailsCrashFix` in the mod order.

For `NavalBallistaOperator157`, install and enable `Bannerlord.Harmony` and War Sails / NavalDLC
first, then enable `NavalBallistaOperator157` after them. It ships an override of the naval
Order of Battle formation prefab and must load after NavalDLC and after any other mod that
overrides the same prefab.

For `ItemCultureTooltip157`, install and enable `Bannerlord.Harmony` first, then enable
`ItemCultureTooltip157` after it.

For `ItemMountedTooltip157`, install and enable `Bannerlord.Harmony` first, then enable
`ItemMountedTooltip157` after it. It is independent from `ItemCultureTooltip157`; both can be enabled
together.

For `ReleaseAllPrisoners157`, install and enable `Bannerlord.Harmony` first, then enable
`ReleaseAllPrisoners157` after it. The button appears only in the normal party screen.

For `RBMLedgerSaveFix157`, install and enable `Bannerlord.Harmony` and `RBM` v4.8.2 first, then enable
`RBMLedgerSaveFix157` after them. It prevents new saves from exceeding the save string limit; saves
already containing an oversized RBM history entry still need a separate repair.

For `SmithingEssentialsAllItems`, install and enable `SmithingEssentials` v3.4.0 and
`Bannerlord.Harmony` first, then enable `SmithingEssentialsAllItems` after them.

## Compatibility

- Target game version: **1.5.7** only. These projects are built against the 1.5.7 assemblies and
  `NativeBattleGuard` is bound to the exact 1.5.7 `TaleWorlds.Native.dll` build; other game versions
  are not supported.
- **War Sails / NavalDLC** is optional. `CompanionRespec157` and `NativeBattleGuard` do not require it;
  `WarSailsCrashFix` only matters when the DLC is installed.
- `SmithingEssentialsAllItems` targets **Smithing Essentials v3.4.0**. A future Smithing Essentials
  version that renames or removes `Bowyer.IsEligible(ItemObject)` will make the patch log a failure
  instead of applying.
- `RBMLedgerSaveFix157` targets **RBM Campaign v4.8.2** (`RBMCampaign.dll`, method
  `RBMTownLedger.AppendStr`). A different RBM Campaign version that renames or removes that method
  will make the patch log a failure instead of applying.
- Singleplayer only. Do not enable these in multiplayer.

## Build

Requirements: Windows x64, .NET SDK 8+, Bannerlord 1.5.7 installed.

Each project has its own `build.ps1`. The game path defaults to
`G:\Games\Mount & Blade II Bannerlord`; override it with `-BannerlordDir`.

```powershell
# one project
powershell -NoProfile -ExecutionPolicy Bypass -File .\CompanionRespec157\build.ps1
powershell -NoProfile -ExecutionPolicy Bypass -File .\WarSailsCrashFix\build.ps1
powershell -NoProfile -ExecutionPolicy Bypass -File .\NativeBattleGuard\build.ps1
powershell -NoProfile -ExecutionPolicy Bypass -File .\SmithingEssentialsAllItems\build.ps1
powershell -NoProfile -ExecutionPolicy Bypass -File .\CharacterRenamer157\build.ps1
powershell -NoProfile -ExecutionPolicy Bypass -File .\NavalBallistaOperator157\build.ps1
powershell -NoProfile -ExecutionPolicy Bypass -File .\ItemCultureTooltip157\build.ps1
powershell -NoProfile -ExecutionPolicy Bypass -File .\ItemMountedTooltip157\build.ps1
powershell -NoProfile -ExecutionPolicy Bypass -File .\ReleaseAllPrisoners157\build.ps1
powershell -NoProfile -ExecutionPolicy Bypass -File .\RBMLedgerSaveFix157\build.ps1

# or all ten, with a custom game path
powershell -NoProfile -ExecutionPolicy Bypass -File .\build-all.ps1 `
  -BannerlordDir 'D:\SteamLibrary\steamapps\common\Mount & Blade II Bannerlord'
```

Every build produces:

- `dist\Modules\<ModuleId>` — a ready-to-copy module folder
- `dist\<Mod name>-<version>.zip` — a Vortex-ready archive
- the DLL SHA-256 in the build output

## Install a built module with hash verification

`tools\install-module.ps1` waits for the game to release the DLL, copies the module and verifies that
the installed DLL hash matches the built one:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\tools\install-module.ps1 `
  -Src .\CompanionRespec157\dist\Modules\CompanionRespec157 `
  -Dst 'G:\Games\Mount & Blade II Bannerlord\Modules\CompanionRespec157'
```

## Repository layout

```
CompanionRespec157\      managed mod (source, Module\SubModule.xml, build.ps1)
WarSailsCrashFix\        Harmony crash fix for the NavalDLC quest
NativeBattleGuard\       native code guard (+ test\ harness for the patcher)
SmithingEssentialsAllItems\  Harmony patch for Smithing Essentials 3.4.0
CharacterRenamer157\   Runtime-injected Rename button in the Character Developer screen (the "Character [C]" menu)
NavalBallistaOperator157\  Naval ballista operator slot, persistence + mission hooks
ItemCultureTooltip157\   Item culture line in inventory, trade and Retinues tooltips
ItemMountedTooltip157\   Mounted usability line in inventory, trade, equipment and Retinues tooltips
ReleaseAllPrisoners157\  Release all button in the normal party screen
RBMLedgerSaveFix157\     Caps RBM Campaign's packed history strings below the save entry limit
tests\                   eligibility tests and a manual integration harness
tools\install-module.ps1 local install helper with SHA-256 verification
tools\repair-rbm-ledger-saves.ps1  repairs saves with oversized RBM history strings
build-all.ps1            builds all ten projects
```

## Repair already-broken RBM ledger saves

`tools\repair-rbm-ledger-saves.ps1` repairs saves that already contain an oversized RBM Campaign
finance/settlement history string (usually the newest saves fail with `Array dimensions exceeded
supported range`). Close the game first, then pass a `.sav` file or a directory:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\tools\repair-rbm-ledger-saves.ps1 `
  -Path 'C:\Users\Alex\Documents\Mount and Blade II Bannerlord\Game Saves'
```

The script backs up each original save into `_RBMRepairBackup_YYYYMMDD_HHmmss` next to it, replaces the
oldest comma-separated history columns with `-` until the string fits (30000 UTF-8 bytes by default),
rebuilds the strings archive with valid 16-bit lengths, and verifies the repaired file by reading it
back. Other saves and all non-history data are left untouched. Enable `RBMLedgerSaveFix157` before
making new saves so the problem does not recur.

Compiled output (`bin\`, `obj\`, `dist\`) and runtime logs are ignored by git and are not committed.

## Troubleshooting

- **CompanionRespec157 hotkeys do nothing** — the character screen must be open and the hero/companion
  selected. Disable the old `CompanionRespec` module if it is still installed, because both mods react
  to the same keys.
- **`Ctrl+Numpad*` does nothing** — the binding is the numpad multiply key; keyboards without a
  numeric keypad cannot send it by default.
- **NativeBattleGuard does not activate** — read
  `Modules\NativeBattleGuard\NativeBattleGuard.log`. `INSTALL FAILED` with a byte-signature mismatch
  means the game build is not the one the guard was verified against; nothing was patched.
- **WarSailsCrashFix does nothing** — check that Harmony and NavalDLC are enabled and that
  `WarSailsCrashFix` is enabled after Harmony.
- **SmithingEssentialsAllItems does nothing** — read
  `Modules\SmithingEssentialsAllItems\bin\Win64_Shipping_Client\SmithingEssentialsAllItems.log`.
  It must contain `patched SmithingEssentials.Bowyer.IsEligible`. If it says
  `SmithingEssentials.Bowyer was not found`, enable `SmithingEssentials` before this module. A working
  catalogue build also logs `catalogue after patch: ...` and one `allow ...` line per newly added item.

## Notes

- `NativeBattleGuard` edits native code in memory at runtime. It verifies the original instruction bytes
  first; on a different game build it logs `INSTALL FAILED` and changes nothing. Some antivirus products
  may flag runtime code patching as a false positive.
- Crash analysis and decompiled game sources are intentionally **not** committed here.
- All projects are licensed under the MIT license in [`LICENSE`](LICENSE).
