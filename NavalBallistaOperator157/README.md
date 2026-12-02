# Naval Ballista Operator

Adds a **ballista operator** slot to the naval **Order of Battle** deployment screen
for Mount & Blade II: Bannerlord 1.5.7 with War Sails / NavalDLC.

## What it does

- Every formation whose ship has a ballista shows a compact operator badge on the
  formation card.
- Click the badge to enter operator selection. Free companions are highlighted.
  - Drag a highlighted companion onto the badge, or click them, to assign them.
  - On the flagship, a **Player** field appears next to the badge.
  - The **X** button cancels selection without changing the current assignment.
  - Clicking an assigned badge opens selection without clearing it; the small
    clear control is the explicit no-operator action.
- Assigned companions are the actual ballista pilot at battle start; they are
  removed from the free pool so they cannot also be a ship captain.
- With no manual choice, the mod remembers the **previous companion operator** for
  each ship and preselects them. If there is no remembered operator, the free
  companion with the highest **Engineering + Mariner** is selected.
- Assigning the **Player** on the flagship starts the player at the ballista. The
  flagship formation is switched to AI control, so an AI crew member steers it.
- Leaving the flagship ballista keeps the ship **AI-steered**. Walk to the helm and
  press the action button to displace the AI pilot and steer manually.
- Clearing a badge and cancelling leaves the slot empty for that battle only; the
  vanilla crew mans the ballista. The no-operator state is not saved. Clicking
  the badge again reopens selection without reviving a cleared slot.

## What it does not do

- Accuracy, reload, ammo, damage and siege-engine calculation formulas are
  untouched.
- No new skills, perks or XP multipliers.
- No multiplayer support and no settings menu.
- Companions who are captains of another ship must first be returned to the pool
  before they can be operators.

## Requirements

- Bannerlord 1.5.7
- War Sails / NavalDLC 1.3.7
- `Bannerlord.Harmony`

## Install notes

The module includes an override of
`GUI/Prefabs/OrderOfBattle/NavalOrderOfBattleFormationItem.xml`. It must load
after `NavalDLC` and after any other mod that overrides the same prefab.
`SubModule.xml` enforces the NavalDLC load order.

## Usage

1. Start a naval battle and open the Order of Battle screen.
2. Click the ballista badge on any formation with a ship that has a ballista.
3. Click or drag a highlighted free companion into the badge.
4. On the flagship, click **Player** to start the battle on the ballista.
5. Press Begin/Ready to start the battle.

The previous companion operator is remembered per ship and survives save/load.
The player choice is per battle only.
