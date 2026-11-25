# Companion Respec and Skill Customizer (v1.5.7 Compatible)

A standalone Bannerlord 1.5.7 mod based on **Companion Respec & Level 1 Customizer v1.4.8.0** (Nexus mod 12941), with the missing **Ctrl+T** hotkey implemented and the 1.5.7 input-key changes fixed.

## What it does

Open the character developer screen (**C**), select a companion, then use:

| Hotkey | Action |
| --- | --- |
| **Ctrl + R** | **Perk respec only:** clears every learned perk so you can pick them again. Skill levels, skill XP, attributes and focus points are preserved. |
| **Ctrl + T** | **Perks + attributes + focus:** clears perks, resets attributes to 2 and frees all focus points, then grants the respec point pools. Skill levels and skill XP are preserved. |
| **Shift + Numpad 8** | Increase the currently inspected skill by 25. |
| **Shift + Numpad 2** | Decrease the currently inspected skill by 25. |
| **Shift + Numpad 5** | Increase the currently inspected skill by 100. |
| **Shift + Numpad 3** | Decrease the currently inspected skill by 100. |
| **Ctrl + Numpad \*** | In a battle: sets every enemy's health to 1, so one hit finishes them off. Works in field battles, sieges, ports and naval battles. |

Both hotkeys work for the **main hero** and for companions alike, and every respec first shows a confirmation dialog that explains exactly what will be reset and what will be kept. The game is paused while the dialog is open, so nothing happens until you press **Respec**.

The skill adjustment hotkeys do not touch perks, attributes or focus, so they do not ask for confirmation.

**Ctrl + Numpad \*** (the multiply key on the number pad) is a battle-speed helper: it only lowers enemy health to 1 (never heals anyone, never touches your own troops, mounts or already dying agents). You still have to kill them yourself, but one hit does it now. The numpad multiply key has no other binding in the game, so nothing conflicts with it.

Clearing perks also removes the permanent attribute/focus bonuses those perks granted (Vigorous Smith, Strong Smith, Enduring Smith, Weapon Master Smith, Durable, Steady, Strong). This uses the game's own perk-clearing path, so re-picking the same perk restores its bonus exactly once instead of stacking duplicates.

## Compatibility

- Game version: **1.5.7** (built against the installed 1.5.7 assemblies).
- War Sails / **NavalDLC**: supported. The DLC is an optional dependency, and the mod iterates all registered attributes and skills, including DLC content.
- Does **not** require Harmony. The original mod's Harmony call was a no-op.
- Singleplayer only.
- **Ctrl + Numpad \*** uses the number-pad multiply key, which the game binds to nothing, so it cannot clash with vanilla or other mods. If your keyboard has no number pad, ask and I will bind a second key to the same action.
- The end-of-battle crash in the War Sails quest "Set Sail and Escort the Fortune Seekers" is a NavalDLC bug, not a bug in this mod. Install the separate **War Sails Naval Battle Crash Fix** module to stop it.

## Installation

### Vortex

1. In Vortex, open **Mods** and choose **Install From File**.
2. Select `Companion Respec and Skill Customizer (v1.5.7 Compatible)-1.3.1.zip`.
3. Enable the mod and deploy.
4. **Disable or remove the old `CompanionRespec` module.** If both mods are enabled, Ctrl+R will run twice, and the old mod's hardcoded key numbers now point at the arrow keys in 1.5.7, so Shift+Arrow can also change skill values unexpectedly.

### Manual

Copy the `Modules\CompanionRespec157` folder into:

```
<Bannerlord install>\Modules\CompanionRespec157
```

Then enable **Companion Respec and Skill Customizer (v1.5.7 Compatible)** in the launcher.

## Notes on the point formula

The mod preserves the original mod's "Level 1 Customizer" baseline:

- Each attribute is reset to 2.
- Free attribute points: `6 + (level - 1) / 4`.
- Free focus points: `5 + (level - 1)`.
- Ctrl+R only clears perks; skills, XP, attributes and focus are left as they are.
- Ctrl+T resets perks, attributes and focus, but never touches skill levels or skill XP.

This is intentionally the same economy as the original mod. Bannerlord 1.5.7's native character-creation baseline is different, but changing it would alter the original mod's behavior.

## Build from source

Requirements: .NET SDK 8+, Bannerlord 1.5.7 installed.

```powershell
.\build.ps1 -BannerlordDir "G:\Games\Mount & Blade II Bannerlord"
```

The script builds the DLL, assembles the module in `dist\Modules\CompanionRespec157`, and creates the Vortex-ready archive in `dist`.

## Version

1.3.1

- The battle hotkey is now **Ctrl + Numpad \*** (number-pad multiply), not Ctrl+H.

1.3.0

- Added the battle hotkey that sets all enemies in the current battle to 1 health.
- Fixed the project references so the mission code compiles against 1.5.7 (`TaleWorlds.DotNet`).

1.2.0

- Respec hotkeys now work for the main hero as well.
- Added a confirmation dialog before every respec, showing what is reset and what is preserved.

1.1.0

- Ctrl+R now resets perks only, keeping skill levels and XP.
- Ctrl+T now also clears perks while still keeping skill levels and XP.
