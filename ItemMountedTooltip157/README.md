# Item Mounted Tooltip

Shows whether a weapon can be used **mounted** directly in item tooltips for
Mount & Blade II: Bannerlord **1.5.7**.

This is a small, independent Harmony mod. It does not modify any other mod's
files, item stats or gameplay. It only adds one informational line.

## What it does

- Adds a localized `Mounted:` / `Верхом:` line to weapon tooltips in the
  inventory, trade and equipment screens.
- The same line appears in the generic item tooltip used by the Retinues
  equipment editor, tournament rewards and the smelting screen.
- When comparing two items, both columns show their own mounted status.
- Shields, ammunition, armor and other non-weapons are left alone.

Examples:

| Tooltip value | Meaning |
|---|---|
| `yes` / `можно` | Usable from horseback. |
| `yes (requires a free left hand)` / `можно (нужна свободная левая рука)` | Usable mounted, but a shield cannot be held at the same time. |
| `no — pike (on foot only, requires a free left hand)` / `нельзя — пика (только пешком, нужна свободная левая рука)` | Foot-only weapon; the reason comes from its usage set. |
| `mounted only (couched lance)` / `только верхом (таранный удар)` | No foot usage at all. |

## How it decides

The mod reads `ItemObject.Weapons` and asks the engine for the flags of every
`WeaponComponentData.ItemUsage` string via `MBItem.GetItemUsageSetFlags`. It
then checks `RequiresMount`, `RequiresNoMount` and `RequiresNoShield`.

This is the same data the engine uses to filter weapons for mounted agents, so
modded items are handled automatically. No item names or IDs are hardcoded.

In a vanilla + RBM setup this means:

- regular bows, crossbows, one-handed and most two-handed weapons: mounted;
- long bows, pikes, bracing polearms, thrown polearms and held-back daggers:
  foot-only;
- couched lances: mounted-only;
- RBM's Heavy Menavlion and Light Menavlion use the `Pike` template and are
  therefore foot-only.

The mod reports the actual engine flags. If another mod changes an item's
usage set, the tooltip follows that change.

## Requirements

- Mount & Blade II: Bannerlord 1.5.7
- `Bannerlord.Harmony`
- Modules `Native`, `SandBoxCore`, `Sandbox`

The mod is singleplayer-only and independent from `ItemCultureTooltip157`;
both can be enabled together.

## Build

```powershell
.\build.ps1 -BannerlordDir 'G:\Games\Mount & Blade II Bannerlord'
```

The build produces `dist\Modules\ItemMountedTooltip157` and a Vortex-ready zip.
Copy the module folder into the game's `Modules` directory and enable
`Item Mounted Tooltip (v1.5.7 Compatible)` in the launcher.

## Tests

```powershell
dotnet run --project tests\ItemMountedTooltip157.LogicTests\ItemMountedTooltip157.LogicTests.csproj
```

The logic tests cover mounted, foot-only, mounted-only and no-shield cases plus
the localized line composition. They do not require the game.
