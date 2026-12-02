# Naval Ballista Operator Selection — Design

**Date:** 2026-11-30
**Status:** Draft for approval
**Target:** Mount & Blade II: Bannerlord 1.5.7, War Sails / NavalDLC 1.3.7
**Module (working name):** `NavalBallistaOperator157`
**Display name (working):** Naval Ballista Operator (v1.5.7 Compatible)

## Intent

In vanilla naval battles the ship ballista is manned by a crew member chosen by
formation order and detachment rules. The player cannot choose which companion
trains Engineering and Mariner on the ballista, cannot keep the same companion
across battles, and cannot choose to man the ballista personally. This mod adds
an operator slot to the naval Order of Battle deployment screen and makes the
chosen hero the actual ballista pilot at battle start.

The purpose is **training continuity**, not a combat buff. Accuracy, reload,
ammo and damage formulas stay exactly vanilla. Engineering and Mariner are used
only to rank candidates for automatic selection.

## Goals

- Let the player choose a free companion as the ballista operator for each ship
  that has a ballista.
- Remember the last companion operator per ship across battles and saves, and
  preselect that companion in the next battle.
- When there is no remembered operator, fall back to the free companion with the
  highest combined Engineering + Mariner.
- Let the player start a battle on the flagship's ballista; the ship is handed
  to AI control.
- Keep the vanilla deployment screen usable and preserve the existing captain
  and ship drag-and-drop behavior.
- Coexist with the other modules in this repository. Do not touch
  `SmithingEssentials.dll`, `CompanionRespec157`, `WarSailsCrashFix`,
  `NativeBattleGuard` or `CharacterRenamer157`.

## Non-goals

- No changes to ballista accuracy, reload, ammo, damage or siege-engine
  calculation models.
- No new skills, perks, attributes or XP multipliers.
- No operator slot on ships without a ballista / ship siege weapon.
- No multiplayer support.
- No support for game versions other than 1.5.7.
- No automatic reassignment of ship captains. Operators are chosen from the
  free companion pool only.
- No replacement of the whole Order of Battle screen.

## Anti-goals

- The mod must not change who steers a ship when the player is not the operator.
- The mod must not break the deployment screen if a patch cannot be applied.
- The mod must not overwrite other mods' UI or silently change vanilla
  captain/ship assignment rules.
- The mod must not require a new campaign; it should work when added to an
  existing save.

## User-facing behaviour

### Operator badge

- Every formation card whose ship has a `MissionShip.ShipSiegeWeapon != null`
  shows a compact **Ballista Operator** badge over the top-right corner of the
  ship thumbnail. Ships without a siege weapon show nothing.
- Empty badge: a ballista icon and an "Assign operator" tooltip.
- Assigned badge: the operator's portrait. The tooltip shows the name,
  Engineering, Mariner and whether the operator is the player.
- The badge is both a button and a drag-and-drop target.

### Selection mode

- Clicking the badge enters operator-selection mode for that ship.
- All **free companions** in the captain pool are highlighted. "Free" means not
  currently assigned as a captain or operator of another ship.
- A separate **Player** field appears next to the badge only when the ship is
  the flagship.
- Drag a highlighted companion onto the badge, or click a highlighted
  companion, to assign them. Clicking the Player field assigns the player.
- Clicking an assigned badge enters selection mode **without clearing** the
  current assignment. Cancelling selection leaves that assignment unchanged.
- A small clear control on an assigned badge is the explicit **no-operator**
  action: it clears the assignment and enters selection mode with an empty slot.
  If the player then cancels, the ship keeps the no-operator state for this
  battle: the slot stays empty and the vanilla crew mans the ballista. Selecting
  a new operator clears that state. The no-operator state is not persisted.
- Escape or clicking elsewhere cancels selection mode. If the badge was explicitly
  cleared before entering selection mode, the no-operator state remains for this
  battle; otherwise the existing assignment is unchanged.
- Captains of other ships are not eligible. The player must return them to the
  pool first. This is the user's chosen rule for the first version.
- The selected companion is removed from the free pool and cannot also be
  assigned as a captain. Clearing the operator releases them back to the pool;
  selecting another operator replaces the previous one.
- The hero tooltip in the naval deployment screen gains an Engineering row next
  to the existing Mariner / Boatswain / Shipmaster rows.
- The badge tooltip lists the top three free candidates by Engineering +
  Mariner, showing both values, so the player can see the training priority
  without hovering every hero.

### Auto-selection priority

For each ship with a ballista, when the deployment screen opens and again at
battle start, the resolver runs in three reservation passes:

1. **Manual assignments** made in the current deployment are reserved first.
2. **Remembered companion operators** are reserved next, each for its own ship.
   This pass runs before any best-free selection so a ship without a memory
   cannot take another ship's remembered companion.
3. **Best free companions** fill the remaining ships by `Engineering + Mariner`.
   Ties break by higher Engineering, then higher Mariner, then name for
   determinism.

A ship with an explicit **no-operator** state is skipped by all three passes and
falls back to the vanilla crew.

The player is never auto-selected. The player choice is per-battle only;
companion choices are remembered. The same companion is never assigned to two
ships. If there are more ballista ships than free companions, the remaining
ships fall back to vanilla.

### Player as operator

- Selecting Player is allowed only on the flagship.
- At battle start the player is placed at the flagship's ballista.
- The flagship formation is switched to AI control so the ship is steered by an
  AI crew member; the player does not steer while on the ballista.
- Clearing the Player assignment before battle returns the player to the helm
  and allows a companion or auto-selected operator for the ballista.
- If the player leaves the ballista, the flagship stays under AI control and
  continues to be steered by the AI.
- The player can take over at any time by walking to the helm and pressing the
  action button. Vanilla `UsableMissionObject.OnUse` displaces the AI pilot,
  `MissionShip.UpdateController` returns the formation to player control and
  switches the ship to manual steering.
- If the player is killed while on the ballista, the flagship stays under AI
  control for the rest of the battle.
- After the player has taken the helm, leaving it again follows vanilla
  behaviour: the ship is not steered until the player returns to the helm.

### Persistence

- The campaign behaviour stores one remembered companion per ship, keyed by the
  ship's persisted `Ship.RandomValue` (a unique random int saved with the ship).
  The key survives renaming and upgrade changes.
- The record is updated at the end of a naval battle from the hero who actually
  piloted the ballista, if that hero is a companion. If the pilot was the player
  or a non-hero crew member, the previous record is left unchanged.
- If the remembered hero is no longer available or is not free, the mod falls
  back to the best free companion.
- The player's own operator choice is not persisted.

## Technical approach (proposed; the builder may adjust details)

### Module and dependencies

- Managed Harmony module, `net472`, built against the 1.5.7 assemblies.
- References: `0Harmony`, `TaleWorlds.Core`, `TaleWorlds.CampaignSystem`,
  `TaleWorlds.MountAndBlade`, `TaleWorlds.Library`, `TaleWorlds.Localization`,
  `TaleWorlds.ObjectSystem`, `TaleWorlds.GauntletUI`, `TaleWorlds.GauntletUI.Data`,
  `TaleWorlds.Engine.GauntletUI`, `TaleWorlds.ScreenSystem`, and `NavalDLC`.
- `SubModule.xml` requires `NavalDLC` and `Bannerlord.Harmony`, and loads after
  `Native`, `SandBoxCore`, `Sandbox`, `StoryMode`, `Bannerlord.Harmony` and
  `NavalDLC`.
- The campaign behaviour is registered in `OnGameStart` through
  `CampaignGameStarter.AddBehavior`.

### UI injection

- Ship a modified
  `GUI/Prefabs/OrderOfBattle/NavalOrderOfBattleFormationItem.xml` in the module.
  Because the module loads after `NavalDLC`, the resource depot picks this file
  over the vanilla one.
- Add the operator badge and the Player field to the formation card prefab,
  bound to new data-source properties.
- Use a Harmony transpiler on `NavalOrderOfBattleVM.RefreshFormations` to replace
  the `new NavalOrderOfBattleFormationItemVM` instruction with
  `new NavalBallistaFormationItemVM` (same constructor signature). Verify the IL
  pattern at load; if it does not match, log the failure and leave the vanilla
  VM in place.
- The subclass exposes at least:
  `HasBallista`, `BallistaOperator`, `HasBallistaOperator`,
  `IsAcceptingBallistaOperator`, `CanUsePlayerOperator`,
  `BallistaOperatorTooltip`, `AssignBallistaOperatorHint`, and commands
  `ExecuteBeginBallistaOperatorSelection`, `ExecuteAcceptBallistaOperator`,
  `ExecuteAcceptPlayerOperator`, `ExecuteClearBallistaOperator`.
- If the transpiler fails, the extra bindings resolve to null/false and the
  badge stays hidden; the vanilla screen remains usable.

### Selection flow

- A static `BallistaOperatorSelectionManager` holds the current target
  formation, the selected candidate, and the screen VM reference.
- Patch `NavalOrderOfBattleVM.RefreshAll` (postfix) or the VM constructor
  (postfix) to register the screen VM and refresh operator state and
  auto-selection.
- Patch `NavalOrderOfBattleHeroItemVM.ExecuteSelect` (drag begin) and
  `ExecuteToggleSelect` (click) prefixes:
  - In operator mode, drag begin records the candidate and suppresses vanilla
    captain/ship selection.
  - In operator mode, click assigns the candidate directly.
- Patch `NavalOrderOfBattleHeroItemVM.GetTooltip` (postfix) to insert the
  Engineering row.
- Highlight free heroes by setting `IsSelected = true` while in operator mode;
  restore the previous values on exit.
- Assignment stores the chosen hero in the mission-scoped operator manager. It
  does not spawn the hero during deployment; the hero remains in the pool but is
  marked as the operator and disabled. At battle start the hero is spawned on
  the ship.
- The player assignment is stored as a special value.
- A per-battle `HashSet<int>` of ship `RandomValue`s marked **no operator** is
  kept by the selection manager. It is never saved and is cleared when the
  mission ends.

### Battle-start assignment

- Add a `MissionBehavior` that runs at `OnDeploymentFinished`.
- For each ship with a ballista and a designated operator:
  - **Companion:** if not already on the ship, spawn via
    `NavalTeamAgents.SpawnExistingHero` (internal; call through reflection)
    while deployment mode is still active. Find the agent by origin and call
    `ShipSiegeWeapon.AddAgentAtSlotIndex(agent, PilotStandingPointSlotIndex)`.
  - **Player:** set the flagship formation to AI control
    (`Formation.SetControlledByAI(true, false)`), then call
    `ShipSiegeWeapon.AddAgentAtSlotIndex(Agent.Main, PilotStandingPointSlotIndex)`.
- Patch `ShipOrder.ManageShipDetachments` with a prefix that ensures the
  designated operator is assigned before vanilla picks a random unit. If the
  operator is already the pilot, do nothing.
- Transpile `ShipOrder.ManageShipDetachments` so calls to
  `MissionShip.get_IsPlayerShip` go through a helper that returns false only
  while the player is the actual pilot of that ship's ballista. This prevents
  vanilla from kicking the player off the ballista and allows the ship
  controller to be assigned to an AI crew member. After the player leaves the
  ballista, the helper returns the real value again.
- Do not patch the siege-engine calculation model or any accuracy/reload/ammo
  code.

### Taking the helm

- No custom handover code is needed. Vanilla already allows a player to use a
  standing point occupied by an AI:
  `UsableMachine.GetValidVacantReachableStandingPointForAgent` accepts a standing
  point with an AI user, and `UsableMissionObject.OnUse` stops the AI user when
  a player uses the object.
- When the player uses the flagship's `ShipControllerMachine`:
  - vanilla stops the AI helm pilot and makes the player the pilot;
  - `MissionShip.UpdateController` sees a player-controlled pilot, calls
    `Formation.SetControlledByAI(false, false)` and switches the ship to
    `ShipControllerType.Player`, so the player steers manually.
- The mod must not block this. The `IsPlayerShip` helper used by the
  `ManageShipDetachments` transpiler returns false only while the player is the
  pilot of the ballista; once the player leaves it, vanilla conditions apply
  again.
- If the player is killed on the ballista, no handover happens; the flagship
  stays AI-controlled.

### Persistence

- `NavalBallistaOperatorCampaignBehavior : CampaignBehaviorBase`, registered via
  `CampaignGameStarter.AddBehavior`.
- Save data: parallel `MBList<int>` (ship `RandomValue`) and `MBList<string>`
  (hero StringId) collections. Parallel lists are chosen over a dictionary for
  save-system compatibility. `Ship.RandomValue` is a `[SaveableProperty]`
  unique per ship and survives renaming and upgrades.
- `SyncData` reads and writes both lists.
- At mission end, the mission behaviour reads the actual ballista pilot for each
  ship. If the pilot is a companion hero, update the record. Player or non-hero
  pilots do not update it.

### Logging and failure handling

- Write a log next to the DLL, following the pattern of the other modules in
  this repository.
- Log Harmony patch success/failure, transpiler IL match, auto-selection
  decisions, spawn failures and missing heroes.
- If any patch fails, log it and leave vanilla behaviour intact.

## Acceptance criteria

1. A ship with a ballista shows the operator badge; a ship without one does not.
2. Assigning a free companion shows their portrait and makes them the actual
   ballista pilot at battle start.
3. Assigning the player on the flagship places the player at the ballista and
   the ship is AI-steered.
4. With no manual choice, the previous companion operator for that ship is
   preselected and assigned.
5. With no previous operator, the free companion with the highest
   Engineering + Mariner is selected.
6. With no eligible companion, vanilla behaviour is unchanged.
7. The remembered operator survives save/load and the next naval battle.
8. Accuracy, reload, ammo and damage are unchanged.
9. The vanilla deployment screen, captain assignment and ship assignment still
   work; the mod does not crash when a patch fails.
10. The build produces a module folder and Vortex zip containing the DLL and the
    prefab override, and the installed DLL hash matches the built hash.
11. Clearing an operator badge and cancelling keeps the slot empty for that
    battle; the vanilla crew mans the ballista.
12. Leaving the flagship's ballista leaves the ship under AI steering; walking
    to the helm and pressing the action button displaces the AI pilot and lets
    the player steer manually.

## Risks and open points for the builder

- **Player-as-operator side effect:** switching the flagship formation to AI
  control may affect command of the player's troops. This is the accepted
  consequence of "ship to AI captain" and must be confirmed in game.
- **Taking the helm from the AI:** vanilla supports a player displacing an AI
  user of a standing point. Verify in game that the helm action prompt appears
  while the AI is steering and that the formation returns to player control
  after the player takes over.
- **Later vanilla reassignment:** a companion operator may later be reassigned by
  vanilla `ShipOrder` (for example when boarding priority rises). Version 1
  guarantees assignment at battle start; later reassignment follows vanilla. If
  this is unacceptable, add a protection patch in a follow-up.
- **Prefab override and load order:** the prefab override wins only if this
  module loads after `NavalDLC` and after any other mod that overrides the same
  prefab. Document this in the module README.
- **Internal API:** `SpawnExistingHero` is internal. Reflection is required. If
  its signature changes, the mod logs the failure and falls back to vanilla.
- **Spawn timing:** the companion is spawned at `OnDeploymentFinished` while
  deployment mode is still active. If the game has already left deployment mode
  at that point, the builder must spawn earlier or use a different API.
- **Auto-score formula:** `Engineering + Mariner` is a design choice. Weighting
  can be adjusted later.
- **Badge placement:** the top-right corner of the ship thumbnail is a design
  choice. If it covers too much of the ship image, move it to a side tab.
- **Ship identity collision:** `Ship.RandomValue` is a random int. A collision
  between two ships is theoretically possible but negligible; if desired, use a
  composite key with the hull's `OriginShipId`.

## Out of scope for version 1

- Choosing an AI captain for a ship.
- Persisting the player's operator choice.
- Operator assignment for non-player teams.
- A settings menu / MCM integration.
- Localization beyond English UI strings.
