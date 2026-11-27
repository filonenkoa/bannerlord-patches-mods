# Smithing Essentials - All Items Patch

A small Harmony patch for **Smithing Essentials v3.4.0** on **Bannerlord 1.5.7**.

It makes Smithing Essentials' Bowyer catalogue and disassembly list include ordinary
bows, crossbows, arrows and bolts from **every loaded mod**, instead of only the
items that pass Smithing Essentials' built-in filters.

The immediate reason for the patch is RBM: most RBM arrows and bolts have
`thrust_damage` between 100 and 150, and Smithing Essentials 3.4.0 rejects every
arrow/bolt above 100 damage. It also rejects item ids containing `blunt`, which
excludes RBM's `blunt_arrows`. As a result, RBM quivers/arrows never appeared in the
smelter or the research/crafting catalogue.

## What the patch changes

The patch replaces the decision made by `SmithingEssentials.Bowyer.IsEligible(ItemObject)`
with these rules:

- The item must be an **Arrow, Bolt, Bow or Crossbow**.
- Its weapon class must match: `Arrow`, `Bolt`, `Bow` or `Crossbow`.
- It must have a non-empty id.
- It must **not** be `NotMerchandise`, unique, crafted by the player, a crafted
  weapon, or a multiplayer item.
- Its id must not start with `mp_` and must not contain `tournament`, `practice`,
  `training`, `ballista` or `boulder`.

There is **no damage limit** and **no `blunt` name filter** any more.

The patch only widens eligibility. If an item does not match the expanded rules,
the original Smithing Essentials method runs unchanged, so items that already
worked keep working exactly as before.

## What it does not change

- It does not edit or replace `SmithingEssentials.dll`.
- It does not add a hardcoded list of items. Items are discovered automatically
  from the game's `MBObjectManager`, so any mod's ordinary ranged items are picked
  up without configuration.
- It does not add thrown weapons, sling stones or siege ammunition. Those are not
  managed by the Bowyer smithing tabs.
- Non-merchandise, unique, quest, crafted and multiplayer items stay excluded, as
  they were in Smithing Essentials 3.4.0.

## Requirements

- Mount & Blade II: Bannerlord **1.5.7**
- **Smithing Essentials v3.4.0** (the patch targets its `Bowyer.IsEligible` method)
- **Bannerlord.Harmony** (already required by Smithing Essentials)
- Singleplayer only

## Load order

Enable the modules in this order:

1. `Bannerlord.Harmony`
2. `SmithingEssentials`
3. `SmithingEssentialsAllItems`

The module declares hard dependencies on `Bannerlord.Harmony` and
`SmithingEssentials`, so the launcher will enforce the order.

## Install

Copy the `SmithingEssentialsAllItems` folder from the build output into
`<game>\Modules\`, or install the generated zip with Vortex. Enable it in the
launcher after `SmithingEssentials`.

## Verify it is active

After the first visit to a smithy (or the first time the Bowyer catalogue is
built), open:

```
<game>\Modules\SmithingEssentialsAllItems\bin\Win64_Shipping_Client\SmithingEssentialsAllItems.log
```

A working install starts with:

```
patched SmithingEssentials.Bowyer.IsEligible.
patched Bowyer.Catalog getter for the catalogue summary.
```

The first catalogue build then logs a summary such as (with RBM installed):

```
catalogue after patch: 19 bows, 12 crossbows, 35 arrows, 21 bolts.
```

The exact counts depend on the installed mods. Items that the original method
would have rejected are listed individually, for example:

```
allow range_arrows (Arrows, class=Arrow, damage=115, merchandise=True)
allow blunt_arrows (Arrows, class=Arrow, damage=100, merchandise=True)
```

If the log says `SmithingEssentials.Bowyer was not found`, Smithing Essentials is
not installed or not enabled before this module.

## smelt list diagnostics

Each time the smelt list refreshes, the patch logs one line that names exactly what
happened to the current tab: how many eligible rows are visible and which
rows were dropped:

```
smelt list: tab=Ammo (tab 2) visible=0 hidden=2 [rmb_arrow_x (locked), rmb_bolt_y (locked)]
```

A non-zero `hidden=` count shows the item ids that Smithing Essentials removed from
the list. By default Smithing Essentials hides locked rows (`HideLockedFromSmelting`
in its settings), so hidden rows are normally rows the user locked in the smithy. The
diagnostic is read-only: it does not change the lock state, the setting, or any
Smithing Essentials internals. Locked rows stay hidden on purpose; unlock them in the
smithy (or uncheck `Hide locked items from smelting` in Smithing Essentials settings)
to see them. The `filtered-by-only-unknown=` suffix appears when rows match the
`Only unknown crafts` checkbox instead of the lock filter.

## Build

Requirements: Windows x64, .NET SDK 8+, Bannerlord 1.5.7 installed.

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\SmithingEssentialsAllItems\build.ps1
```

The game path defaults to `G:\Games\Mount & Blade II Bannerlord`; override it with
`-BannerlordDir`. The build produces:

- `dist\Modules\SmithingEssentialsAllItems` - ready-to-copy module folder
- `dist\Smithing Essentials - All Items Patch-1.0.0.zip` - Vortex-ready archive
- the DLL SHA-256 in the build output

## Tests

The eligibility rules are covered by a dependency-free test runner:

```powershell
dotnet run --project .\tests\SmithingEssentialsAllItems.Tests\SmithingEssentialsAllItems.Tests.csproj -c Release
```

The tests use the real RBM item values (`range_arrows` at 115 damage,
`blunt_arrows`, `tournament_arrows`, `ballista_projectile`, `stealth_bow`, etc.)
and verify that the damage cap and `blunt` filter are gone while special,
non-merchandise, crafted and multiplayer items remain excluded.

There is also an optional integration harness that loads the installed
`SmithingEssentials.dll` and the patch, builds synthetic `ItemObject`s and checks the
real `Bowyer.IsEligible` result before and after patching:

```powershell
dotnet build .\tests\SmithingEssentialsAllItems.Integration\SmithingEssentialsAllItems.Integration.csproj -c Release
.\tests\SmithingEssentialsAllItems.Integration\bin\Release\SmithingEssentialsAllItems.Integration.exe
```

The harness expects the game at `G:\Games\Mount & Blade II Bannerlord`; pass a
different path as the first argument. It only reads the installed DLLs and does not
change the game installation.

## Limitations

- Smithing Essentials must keep the `SmithingEssentials.Bowyer.IsEligible(ItemObject)`
  method. A future Smithing Essentials version that renames or removes it will make
  this patch log a failure instead of applying.
- The patch is built for Bannerlord 1.5.7 and Smithing Essentials 3.4.0. Other game
  or mod versions are not supported.
- Only ordinary merchandise ranged items are added. If a mod marks its arrows or
  bows as `is_merchandise="false"`, they remain excluded by design.
