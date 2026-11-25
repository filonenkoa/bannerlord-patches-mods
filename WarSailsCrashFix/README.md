# War Sails Naval Battle Crash Fix (Bannerlord 1.5.7)

Stops the game from hanging/crashing at the end of the War Sails naval set-piece battle in the quest
**"Set Sail and Escort the Fortune Seekers"**.

- Works only with Bannerlord **1.5.7**.
- Requires **Harmony** (`Bannerlord.Harmony`) and the War Sails / NavalDLC.
- Singleplayer only.

## What was wrong

The War Sails quest spawns a special bandit party for the set-piece battle. When that battle ends, the
party is destroyed once by the normal battle-end code. Afterwards the quest's own menu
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
menu activation:

```
Trying to destroy an inactive party with id: set_sail_and_escort_special_party
```

## What this mod does

It adds three "already done" guards, and nothing else:

| Target | Guard |
|---|---|
| `DestroyPartyAction.ApplyInternal` | A party that is not active is not destroyed again. |
| `MobileParty.RemoveParty` | Same check, for callers that skip `DestroyPartyAction`. |
| `WarPartyComponent.OnFinalize` | Refuses to run when the party's clan is already gone (the exact line that crashed). |

Duplicate destructions are skipped, so the quest continues with its normal retry-menu logic: the
merchants are redirected, the conversation with them opens, and the quest checkpoint is reached.
Nothing is added to battles, quests, parties or save games.

When a guard actually fires you get one cyan notification in the top-left corner (never more than one
per party).

## Requirements

- Mount & Blade II Bannerlord **v1.5.7**.
- **War Sails / NavalDLC** installed and enabled.
- **Harmony** (`Bannerlord.Harmony`) installed and enabled **before** this module in the mod order.

## Install

### Vortex

1. In Vortex, open **Mods** and choose **Install from file**.
2. Select `War Sails Naval Battle Crash Fix-1.0.0.zip`.
3. Enable the mod and deploy it after Harmony.

### Manual

Copy the `Modules\WarSailsCrashFix` folder into `<game>\Modules\`, then enable
**War Sails Naval Battle Crash Fix** in the launcher mod order, after Harmony.

## Verify

The module does not write its own log file. To confirm it loaded:

- `rgl_log_*.txt` has no load error for `WarSailsCrashFix`;
- during the retry-menu transition, a cyan message appears in-game:
  `[War Sails Fix] A quest tried to destroy the party '...' a second time. The duplicate call was skipped, so the game did not crash.`
- the game no longer terminates at the moment the naval battle results/retry menu appears.

## Troubleshooting

- **The crash still happens** — check the launcher order: Harmony must be enabled and loaded before
  `WarSailsCrashFix`, and `WarSailsCrashFix` itself must be enabled. If the crash is a managed
  `NullReferenceException`, also check that no other mod re-implements party destruction.
- **The module does not appear in the launcher** — verify that the folder is
  `Modules\WarSailsCrashFix\SubModule.xml` and that the DLL is under
  `Modules\WarSailsCrashFix\bin\Win64_Shipping_Client\`.
- **No cyan message ever appears** — the guards fire only when a duplicate teardown is attempted, so a
  clean quest run produces no message. That is normal.

## Uninstall / disable

Disable the mod in the launcher or remove it in Vortex. The game returns to vanilla behavior, which
means the battle-end crash comes back.

## Build from source

Requirements: Windows x64, .NET SDK 8+, Bannerlord 1.5.7 installed, Harmony installed in the game.

From the repository root:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\WarSailsCrashFix\build.ps1 `
  -BannerlordDir 'G:\Games\Mount & Blade II Bannerlord'
```

Output: `dist\Modules\WarSailsCrashFix` and `dist\War Sails Naval Battle Crash Fix-1.0.0.zip`.

## Known scope

- The guard fixes the crash caused by a *repeated* party destruction. It cannot fix other War Sails
  quest bugs, and it does not change how the battle itself is won or lost.
- The underlying defect is in NavalDLC (the quest is missing an `IsActive` check), so this fix can be
  removed once a mod or official patch adds that check.

## Version

**1.0.0** — first release: three idempotency guards for the duplicated party teardown.
