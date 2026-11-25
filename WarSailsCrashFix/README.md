# War Sails Naval Battle Crash Fix (Bannerlord 1.5.7)

Stops the game from hanging/crashing at the end of the War Sails naval set-piece battle
in the quest **"Set Sail and Escort the Fortune Seekers"**.

## What was wrong

The War Sails quest spawns a special bandit party for the set-piece battle. When that battle ends,
the party is destroyed once by the normal battle-end code. Afterwards the quest's own menu
(`set_piece_retry_menu` `on_init`) destroys the *same party again* without checking whether it still
exists:

```
DestroyPartyAction.Apply(null, _specialBanditParty);   // NavalDLC quest, party already destroyed
```

Vanilla party destruction has no "already done" check, so the second pass runs
`MobileParty.RemoveParty()` again, reaches `WarPartyComponent.OnFinalize()`, and dereferences the
`Clan` that the first pass had already set to null:

```
System.NullReferenceException
  at TaleWorlds.CampaignSystem.Party.PartyComponents.WarPartyComponent.OnFinalize()
  at TaleWorlds.CampaignSystem.Party.MobileParty.OnRemoveParty()
  at TaleWorlds.CampaignSystem.Party.MobileParty.RemoveParty()
  at TaleWorlds.CampaignSystem.Actions.DestroyPartyAction.ApplyInternal(...)
  at NavalDLC.Storyline.Quests.SetSailAndEscortTheFortuneSeekersQuest.set_piece_retry_menu_on_init(...)
```

The game log of a crashed session shows the matching vanilla warning in the same millisecond as the
menu activation: `Trying to destroy an inactive party with id: set_sail_and_escort_special_party`.

## What this mod does

It adds three "already done" guards, and nothing else:

1. `DestroyPartyAction.ApplyInternal` - a party that is not active is not destroyed again.
2. `MobileParty.RemoveParty` - same check, for callers that skip `DestroyPartyAction`.
3. `WarPartyComponent.OnFinalize` - refuses to run when the party's clan is already gone (the exact
   line that crashed).

Duplicate destructions are skipped, so the quest continues with its normal retry-menu logic: the
merchants are redirected, the conversation with them opens, and the quest checkpoint is reached.
Nothing is added to battles, quests, parties or save games. When a guard actually fires you get one
cyan notification in the top-left corner (never more than one per party).

## Requirements

- Mount & Blade II Bannerlord **v1.5.7** with the War Sails / Naval DLC.
- **Harmony** (`Bannerlord.Harmony`) must be installed and enabled.

## Install

Copy the `Modules\WarSailsCrashFix` folder into `<game>\Modules\`, or install the zip with Vortex
("Workshop / Install from file"). Enable the mod in the launcher mod order like any other mod.

## Uninstall / disable

Disable the mod in the launcher or remove it in Vortex. The game returns to vanilla behavior, which
means the battle-end crash comes back.

## Known scope

- The guard fixes the crash caused by a *repeated* party destruction. It cannot fix other War Sails
  quest bugs, and it does not change how the battle itself is won or lost.
- The underlying defect is in NavalDLC (the quest is missing an `IsActive` check), so this fix can be
  removed once a mod or official patch adds that check.
