# Character Renamer (v1.5.7 Compatible)

Adds a working **Change Name** button for every clan member in the Clan Management screen
(the "Character [C]" screen) — including far-away family members and companions.

## What is wrong with vanilla

The vanilla Clan Management screen shows a **Change Name** button on the detail panel for the
selected member (`ClanLordItemVM`). The button is visible and enabled only when
`IsFamilyMember` is true. Vanilla computes that flag as:

```csharp
IsFamilyMember = Hero.MainHero.Clan.AliveLords.Contains(_hero);
```

So it means **"is a clan lord"**, and the button silently disappears for every ordinary
family member and companion — even though `Family` and `Companions` lists hold everyone,
and a rename is perfectly valid for any of them. The rename itself reuses the same vanilla
flow as the clan lords:

```
ExecuteRename() -> text inquiry dialog -> OnNamingHeroOver() -> _hero.SetName()
```

## What this patch does

A `Harmony` postfix on the `ClanLordItemVM` constructor forces `IsFamilyMember = true` for
every member. That is the only consumer of the flag — it only feeds the Change Name
button's enabled/visible state. The vanilla rename flow is untouched.

## Notes

- This does **not** bypass the vanilla rename dialog: the name is still validated and
  applied through the game's own code.
- The button works for the currently selected member (anywhere in the Family or
  Companions list). A far-away family member can be renamed exactly like a close one.
- Renaming the main hero also works (same as vanilla).

## Build / install

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\build.ps1
powershell -NoProfile -ExecutionPolicy Bypass -File ..\tools\install-module.ps1 `
  -Src .\dist\Modules\CharacterRenamer157 `
  -Dst 'G:\Games\Mount & Blade II Bannerlord\Modules\CharacterRenamer157'
```

## Verification

1. Start the game and open the Clan Management screen (Character hotkey).
2. Select any clan member who is **not** the clan lord or companion of the main hero — e.g. a
   far-away family member.
3. The **Change Name** button is visible and enabled. Click it, enter the new name
   (e.g. `Captain Archers 1`), confirm **Done**.
4. The member's name is updated everywhere (including the Family list), and the
   `CharacterRenamer157.log` shows the patch was applied.

## Troubleshooting

- **Button still hidden** — check `Modules\CharacterRenamer157\CharacterRenamer157.log` for the
  patch line. If it says the constructor was not found, the game build changed and this
  module must be retargeted to a new version.

## Changelog

**1.0.0** — initial release.
