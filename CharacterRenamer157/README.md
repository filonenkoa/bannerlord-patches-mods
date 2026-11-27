# Character Renamer (v1.5.7 Compatible)

Adds a clickable **Rename** button to the **Character Developer screen** (the "Character [C]" menu).
Clicking it opens the exact same vanilla "Change Name" text inquiry the clan screen uses, so the
new name is validated and applied by the game's own code.

## What is wrong with vanilla

The Character Developer screen (the one reached with the `Character [C]` hotkey) has no rename
affordance at all. The only vanilla rename flow lives on the Clan Management screen
(`ClanLordItemVM`), where the **Change Name** button only looks like it works:

- it is visible and enabled only when `IsFamilyMember` is true, which vanilla computes as
  `Hero.MainHero.Clan.AliveLords.Contains(_hero)` - i.e. **"is a clan lord"**;
- so far-away family members and ordinary companions, both listed on the screen, silently get no
  working rename control.

And the clan screen is the wrong place anyway - the task is to rename from the Character Developer
screen, which is where the player inspects every hero.

## What this patch does (v1.1.0)

The module patches `GauntletLayer.OnActivate` / `OnDeactivate` / `OnResourceRefreshEnd` and, when
the layer's movie is `CharacterDeveloper`, injects a runtime-created **Rename** button into the
screen's title bar (right next to the existing Next-Character button).

Clicking the button:

1. Resolves the live screen (`ScreenManager.TopScreen as GauntletCharacterDeveloperScreen`) and
   reads the selected hero from its private `_dataSource` (via reflection) - the same technique
   the companion respec mod uses.
2. Opens `InformationManager.ShowTextInquiry` with `TextInquiryData` (the exact same title,
   buttons and `CampaignUIHelper.IsStringApplicableForHeroName` validation the vanilla flow uses).
   The current name is passed as the default input text, so the player edits instead of retypes.
3. On **Done**, re-resolves the screen and confirms the selected hero is still the one being
   renamed, then mirrors `ClanLordItemVM.OnNamingHeroOver`:
   - builds `str_generic_character_name` / `str_generic_character_firstname` TextObjects with
     `CHARACTER_NAME` / `CHARACTER_FIRSTNAME` / `CHARACTER_GENDER`;
   - calls `Hero.SetName(fullName, firstName)`;
   - if the hero leads the leader party of an army, calls `Army.UpdateName()`.
4. Refreshes the screen: `dataSource.RefreshValues()`, sets `CurrentCharacterNameText` explicitly
   (the title-bar text widget reads it and vanilla only sets it when the selection changes), and
   invokes the private `RefreshCharacterSelector()` by reflection so the selector list shows the
   new name immediately.

Everything is defensive: if the generated widget layout changes (e.g. a game update restructures
the title panel), the button is simply not added and the log records why. The screen itself is
never modified or broken.

## Notes

- This does **not** bypass the vanilla validation: an invalid name is rejected by the game's own
  text-conditions widget, exactly as in the vanilla flow.
- Renaming works for **every** character shown on the Character Developer screen: the main hero,
  all alive clan members and all player companions (not disabled, not children).
- The injected button is removed when the screen is deactivated or the resources are refreshed,
  and re-injected on activate/refresh.
- A rename where the selected character has no hero (should not happen) or where the inquiry is
  already active is refused silently.
- v1.0.0 used a different, Wrong-screen approach (forcing `IsFamilyMember = true` on the clan
  screen) and was superseded by this version.
- The log lives next to the DLL as `CharacterRenamer157.log`.

## Build / install

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\build.ps1
powershell -NoProfile -ExecutionPolicy Bypass -File ..\tools\install-module.ps1 `
  -Src .\dist\Modules\CharacterRenamer157 `
  -Dst 'G:\Games\Mount & Blade II Bannerlord\Modules\CharacterRenamer157'
```

## Verification

1. Start the game and open the Character Developer screen (`Character [C]`).
2. The **Rename** button should appear in the title bar, right of the Next-Character button.
3. Select any character (main hero, clan member or companion) and click **Rename**.
4. Type a valid name (3-50 chars, letters/digits/whitespace/punctuation) and confirm **Done**.
5. The title-bar name, selector list, main info block and (if the hero leads an army) the army
   overlay should all update. The selection should stay on the same character.
6. Close the screen and reopen it: the button reappears (and is only injected once per activation).
7. Check `Modules\CharacterRenamer157\CharacterRenamer157.log` for the `injected Rename button`
   line - and no unexpected errors.

## Troubleshooting

- **Button missing** - check `CharacterRenamer157.log`. Possible reasons: the game updated and the
  `CharacterDeveloper` movie/layout changed (log records the exact field name it looked for), or
  the layer has no movie by that name. The log never throws - it only says why the button was not
  added.
- **Button visible but clicking does nothing** - check the log for the click line; if the
  screen/data-source resolution failed, the game build changed too much.
- **Renaming does not update the selector list** - the private `RefreshCharacterSelector()` could
  not be found by reflection. If the game changed the method name, the button still renames the
  hero (the data is updated); only the visual refresh is lost. This is fail-safe, not fatal.

## Changelog

**1.1.0** - redesigned: runtime-injected Rename button in the Character Developer title bar
(the "Character [C]" screen); replaces the v1.0.0 wrong-screen clan-screen patch entirely.

**1.0.0** - initial (wrong-screen) release: Harmony postfix on the `ClanLordItemVM` constructor.
