# Companion Respec and Skill Customizer (v1.5.7 Compatible)

A standalone Bannerlord 1.5.7 mod based on **Companion Respec & Level 1 Customizer v1.4.8.0**
(Nexus mod 12941), with the missing **Ctrl+T** hotkey implemented and the 1.5.7 input-key changes
fixed.

- Respec perks, attributes and focus for **the main hero and companions**.
- Skill-adjustment hotkeys on the character screen.
- A `Ctrl+Numpad*` battle helper that sets enemy health to 1.
- Confirmation dialog before every respec.
- No Harmony dependency; singleplayer only.

## Hotkeys

Open the character developer screen (default key **C**) and select the hero or companion you want to
change. The respec and skill hotkeys act on the currently selected character; the last hotkey works in
battle.

| Hotkey | Action |
|---|---|
| **Ctrl + R** | **Perk respec only:** clears every learned perk so you can pick them again. Skill levels, skill XP, attributes and focus points are preserved. |
| **Ctrl + T** | **Full respec:** clears perks, resets attributes to 2 and frees all focus points, then grants the respec point pools. Skill levels and skill XP are preserved. |
| **Shift + Numpad 8** (without Ctrl) | Increase the currently inspected skill by 25. |
| **Shift + Numpad 2** (without Ctrl) | Decrease the currently inspected skill by 25. |
| **Shift + Numpad 5** (without Ctrl) | Increase the currently inspected skill by 100. |
| **Shift + Numpad 3** (without Ctrl) | Decrease the currently inspected skill by 100. |
| **Ctrl + Numpad Multiply** | In battle: sets every enemy's health to 1, so one hit finishes them. |

`Ctrl + Numpad *` is the **number-pad multiply** key. It is a battle-only helper: it never heals
anyone, never touches your own troops, mounts or already dying agents. You still have to land the hit
yourself, but one hit is enough. The key has no vanilla binding; other mods could bind it, so check
your mod list if it does nothing.

`Shift+Numpad` skill changes deliberately require that Ctrl is **not** held, so they cannot fire at the
same time as a Ctrl respec.

## How the respec works

Both `Ctrl+R` and `Ctrl+T` open a confirmation dialog that names the selected hero and explains what
will be reset and what will be kept. The game is paused while the dialog is open; nothing changes
until you press **Respec**. The skill-adjustment hotkeys do not touch perks, attributes or focus, so
they do not ask for confirmation.

Clearing perks also removes the permanent attribute/focus bonuses those perks granted (Vigorous Smith,
Strong Smith, Enduring Smith, Weapon Master Smith, Durable, Steady, Strong). This uses the game's own
perk-clearing path, so re-picking the same perk restores its bonus exactly once instead of stacking
duplicates.

The point formula preserves the original mod's "Level 1 Customizer" baseline:

- Each attribute is reset to 2.
- Free attribute points: `6 + (level - 1) / 4`.
- Free focus points: `5 + (level - 1)`.
- `Ctrl+R` only clears perks; skills, XP, attributes and focus are left as they are.
- `Ctrl+T` resets perks, attributes and focus, but never touches skill levels or skill XP.

This is intentionally the same economy as the original mod. Bannerlord 1.5.7's native
character-creation baseline is different, but changing it would alter the original mod's behavior.

## Compatibility

- Game version: **1.5.7** (built against the installed 1.5.7 assemblies).
- War Sails / **NavalDLC**: supported. The DLC is an optional dependency, and the mod iterates all
  registered attributes and skills, including DLC content.
- Does **not** require Harmony. The original mod's Harmony call was a no-op.
- Singleplayer only.
- The end-of-battle crash in the War Sails quest "Set Sail and Escort the Fortune Seekers" is a
  NavalDLC bug, not a bug in this mod. Install the separate **War Sails Naval Battle Crash Fix**
  module to stop it.

## Installation

### Vortex

1. In Vortex, open **Mods** and choose **Install from file**.
2. Select `Companion Respec and Skill Customizer (v1.5.7 Compatible)-1.3.1.zip`.
3. Enable the mod and deploy.
4. **Disable or remove the old `CompanionRespec` module.** If both mods are enabled, `Ctrl+R` will run
   twice, and the old mod's hardcoded key numbers now point at the arrow keys in 1.5.7, so
   `Shift+Arrow` can also change skill values unexpectedly.

### Manual

Copy the `Modules\CompanionRespec157` folder into:

```
<Bannerlord install>\Modules\CompanionRespec157
```

Then enable **Companion Respec and Skill Customizer (v1.5.7 Compatible)** in the launcher.

## Verify

The game log (`rgl_log_*.txt`) contains this line after the module loads:

```
[CompanionRespec157] Loaded (Ctrl+R perk respec, Ctrl+T perks/attributes/focus respec, Ctrl+Numpad* enemies at 1 health, confirmation dialogs, main hero supported).
```

If it is missing, the module is not enabled or failed to load.

## Troubleshooting

- **Hotkeys do nothing on the character screen** — make sure the screen is open, a hero is selected,
  and no other mod is also handling the same keys. Disable the old `CompanionRespec` module.
- **`Ctrl+Numpad*` does nothing in battle** — the binding is the numpad multiply key. Keyboards
  without a numeric keypad cannot send it; a different binding would need a small code change.
- **Respec dialog opens but nothing happens** — the change is applied only after pressing **Respec**;
  **Cancel** leaves the character untouched.

## Uninstall

Disable the mod in the launcher or remove it in Vortex. Nothing is stored in the save game; the mod
only changes character state when you trigger a respec.

## Build from source

Requirements: Windows x64, .NET SDK 8+, Bannerlord 1.5.7 installed.

From the repository root:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\CompanionRespec157\build.ps1 `
  -BannerlordDir 'G:\Games\Mount & Blade II Bannerlord'
```

The script builds the DLL, assembles the module in `dist\Modules\CompanionRespec157`, and creates the
Vortex-ready archive in `dist\`.

## Version history

**1.3.1**

- The battle hotkey is now **Ctrl + Numpad Multiply**, not Ctrl+H.
- `Shift+Numpad` skill hotkeys no longer fire when Ctrl is held, so they cannot double-trigger with a
  respec shortcut.

**1.3.0**

- Added the battle hotkey that sets all enemies in the current battle to 1 health.
- Fixed the project references so the mission code compiles against 1.5.7 (`TaleWorlds.DotNet`).

**1.2.0**

- Respec hotkeys now work for the main hero as well.
- Added a confirmation dialog before every respec, showing what is reset and what is preserved.

**1.1.0**

- Ctrl+R now resets perks only, keeping skill levels and XP.
- Ctrl+T now also clears perks while still keeping skill levels and XP.
