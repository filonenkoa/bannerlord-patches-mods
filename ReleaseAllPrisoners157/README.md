# Release All Prisoners (v1.5.7 Compatible)

Adds a **Release all** button to the normal party screen of **Mount & Blade II:
Bannerlord 1.5.7**. One click releases every named (hero) prisoner in the main
party instead of opening each hero's conversation and choosing "I have decided
to free you." Regular soldier prisoners are left untouched.

## Requirements

- Mount & Blade II: Bannerlord **1.5.7**
- `Bannerlord.Harmony`
- Singleplayer only

## Install

1. Build the module (see below) or use a pre-built zip.
2. Copy `dist\Modules\ReleaseAllPrisoners157` into `<game>\Modules\`, or install
   the zip with Vortex.
3. Enable `Bannerlord.Harmony` first and enable `ReleaseAllPrisoners157` after
   it in the launcher mod order.
4. Deploy and start the campaign.

No new module ID replaces or depends on another mod from this repository. It
does not touch `SmithingEssentials.dll` or any existing module's hotkeys.

## Usage

Open the normal party screen. A **Release all** button appears on the right side
of the **Prisoners** header of your party. Click it:

- **only named (hero) prisoners are released.** Each hero is looped through the
  exact same two campaign actions as the party-screen "let go" conversation,
  without opening a scene or conversation:
  `EndCaptivityAction.ApplyByReleasedByChoice(hero, Hero.MainHero)` and
  `ChangeRelationAction.ApplyPlayerRelation(hero, 4)`;
- the `4` is the vanilla let-go **base** relation input, not a flat result.
  `ChangeRelationAction` passes it through the game's
  `DiplomacyModel.GetEffectiveRelationChange`, which applies the player's Charm
  skill (0.5% per point), Charm perks and trait modifiers. The actual relation
  gain is therefore the same as one-by-one release, and can be much higher than
  4;
- **regular soldier prisoners are not touched at all.** Healthy and wounded
  regular stacks stay in your party's prison roster, so they can still be
  recruited, ransomed, transferred or released individually later;
- `OnPrisonerReleased` is raised once for the released heroes only (regular
  soldiers are not included in the event).

The button is greyed out when your party has no named (hero) prisoners, even if
it still holds regular soldier prisoners. Releases apply immediately: closing
the screen with Done, Cancel or Reset afterwards does not restore released
heroes and keeps the remaining regular prisoners.

## What it deliberately does not do

- It does **not** release regular soldier prisoners; they stay in the main
  party's prison roster.
- It does not use the "lord freed" conversation reward. `TraitLevelingHelper.OnLordFreed`
  is **not** called, so releasing a lord this way does not grant the Calculating
  trait XP that the post-battle "you are free to go" conversation grants.
- It does not change ransoms, prisoner recruitment, party limits, relation for
  regular troops, or any other campaign rule.
- It does not add a hotkey or change existing hotkeys.
- It does not modify the UI prefab on disk; the button is injected into the
  running screen at runtime.

## Compatibility

- Target game version: **1.5.7** only.
- The button is injected only into the normal main-party screen
  (`PartyScreenMode.Normal`) when the screen's right prisoner roster is the real
  `PartyBase.MainParty.PrisonRoster`. Other party screens (loot, ransom, troop
  management, prisoner management, quest troop management) are left untouched.
- The module patches `GauntletLayer.OnActivate`, `OnDeactivate` and
  `OnResourceRefreshEnd` and looks for the `MainPartyPrisonersToggleWidget`. If a
  future UI restructure removes that widget, the button is not added and the log
  explains why; the party screen itself keeps working.

## Localization

- English (default fallback)
- Russian

The game uses the matching language file automatically. Other languages fall
back to English.

## Build

Requirements: Windows x64, .NET SDK 8+, Bannerlord 1.5.7 installed.

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\ReleaseAllPrisoners157\build.ps1
```

The game path defaults to `G:\Games\Mount & Blade II Bannerlord`; override it
with `-BannerlordDir`.

The build produces:

- `dist\Modules\ReleaseAllPrisoners157` - ready-to-copy module folder
- `dist\Release All Prisoners (v1.5.7 Compatible)-<version>.zip` - Vortex archive
- the DLL SHA-256 in the build output

## Tests

The release rules live in `PrisonerReleaseCoordinator` and are covered by a
dependency-free logic test harness:

```powershell
dotnet run --project .\ReleaseAllPrisoners157\tests\ReleaseAllPrisoners157.LogicTests\ReleaseAllPrisoners157.LogicTests.csproj -c Release
```

Tests cover hero release with the let-go base relation input, regular troops
being left untouched, the empty-roster no-op, the single batch event containing
only released heroes, zero-count entries, and the main-party-normal-screen gate.

## Log

Runtime diagnostics are written to:

```
Modules\ReleaseAllPrisoners157\bin\Win64_Shipping_Client\ReleaseAllPrisoners157.log
```

A successful injection logs `injected the Release All button into the party
screen prisoner header.` A failed injection never breaks the screen; the log
records the missing widget or field.

## Uninstall

Delete `Modules\ReleaseAllPrisoners157` and remove it from the launcher mod
order. No campaign data is stored by this module.
