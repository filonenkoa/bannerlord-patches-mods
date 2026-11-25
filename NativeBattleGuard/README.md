# Native Battle Guard (Main Agent Crash Fix) — Bannerlord 1.5.7

An independent module that guards two native battle-effect paths which caused `0xC0000005` crashes in
Bannerlord 1.5.7 after the player agent left the battle while the fight continued.

- Works only with Bannerlord **1.5.7** (bound to the exact `TaleWorlds.Native.dll` build).
- No Harmony dependency.
- Does not change game rules, damage, AI or mission flow.
- Singleplayer only.

## What was wrong (proven from crash dumps)

The managed `Mission.OnAgentRemoved()` in 1.5.7 does this when the affected agent is the main agent:

```csharp
if (MainAgent == affectedAgent)
{
    affectedAgent.OnMainAgentWieldedItemChange = null;
    MainAgent = null;      // TaleWorlds.MountAndBlade, Mission.OnAgentRemoved
}
```

The battle continues, but `Mission.MainAgent` is now `null`. Two native battle-effect paths read that
pointer without a null check and dereference it:

| Crash | Fault address | Instruction | Read from |
|---|---|---|---|
| 11:03 (dump 29520) | `TaleWorlds.Native.dll+0x5DCB60` | `movsxd rax,[rax+0x34]` | `0x34` |
| 10:37 (dump 10752) | `TaleWorlds.Native.dll+0x675AF1` | `mov rax,[rcx+0xF8]` | `0xF8` |

Both dumps have the null pointer in `[[Mission+0xAD8]+0xEF0]`, the native main-agent slot.

- The first fault is in `FUN_1805dc8b0`, the shield-break effect (the function contains the strings
  `metal` and `psys_game_shield_break`). It is reached from `FUN_1805f62e0` with agent index `-1`, and
  the negative index is what selects the main-agent slot.
- The second fault is in `FUN_180675340`, in an agent-effect block that checks the same pointer in
  neighbouring branches but not in this one.

The game log of the 11:03 crash shows the mission had started at 11:00:53 and no mission-end line
followed; the crash is mid-battle, not during teardown.

## What this module does

At `OnSubModuleLoad()` it:

1. Finds the loaded `TaleWorlds.Native.dll` and verifies the exact original instruction bytes at both
   sites. If they do not match, it changes **nothing** and writes the reason to
   `Modules/NativeBattleGuard/NativeBattleGuard.log`.
2. Allocates one executable page near the native image and copies two small code caves into it.
3. Redirects the two blocks into the caves with 32-bit relative jumps; the removed instructions are
   moved into the cave byte-for-byte.

Inside the caves the only added logic is a null test:

- **Site A (0x5DCB59)** — if `[[mission+0xAD8]+0xEF0]` is null, the effect uses agent index `-1`
  (the function's own "unknown agent" fallback) instead of reading address `0x34`.
- **Site B (0x675AD5)** — if the main-agent pointer is null, the block jumps to its own existing skip
  target `0x675D35` instead of reading address `0xF8`.

For a non-null pointer the original instruction sequence runs unchanged, so a normal battle with a
valid main agent is unaffected.

On `OnSubModuleUnloaded()` the original bytes are restored and the cave page is released.

## Diagnostics

The module adds a small `MissionBehavior` watcher that writes a line to
`Modules/NativeBattleGuard/NativeBattleGuard.log` **before** vanilla clears `Mission.MainAgent`:

```
[...] MAIN AGENT REMOVED: state=Unconscious, mode=Battle
```

This is direct evidence for future reports: it shows whether the guarded null-pointer condition was
caused by a player knockout/death, rather than leaving it to guesswork.

## Requirements

- Mount & Blade II Bannerlord **v1.5.7** (the patch is bound to the exact native build it verified).
- No Harmony dependency.
- Windows x64.

## Install

### Vortex

1. In Vortex, open **Mods** and choose **Install from file**.
2. Select `Native Battle Guard-1.0.0.zip`.
3. Enable the mod and deploy.

### Manual

Copy `Modules\NativeBattleGuard` into `<game>\Modules\`, then enable **Native Battle Guard
(Main Agent Crash Fix)** in the launcher mod order.

The first mission of a session shows one cyan message: `[Native Guard] Active.` If the module could
not verify or patch the code, the message is red and the reason is in the log file.

## Verify

`Modules\NativeBattleGuard\NativeBattleGuard.log` should contain a line like:

```
[2026-11-25 10:00:00] INSTALL OK: TaleWorlds.Native.dll base 0x7FFA0FE70000; caves at 0x...; site A @+0x5DCB59 and site B @+0x675AD5 guarded.
```

If the game build does not match the verified bytes, the log says:

```
INSTALL FAILED: site A byte signature does not match this TaleWorlds.Native.dll build; nothing was changed.
```

## Troubleshooting

- **Red `[Native Guard] NOT active` message** — open the log. A byte-signature mismatch means the
  installed `TaleWorlds.Native.dll` is not the 1.5.7 build this guard was verified against; nothing was
  patched.
- **No log file** — the module probably is not enabled or failed to load. Check
  `Modules\NativeBattleGuard\SubModule.xml` and the DLL path.
- **Antivirus warning** — the module writes executable code into memory at runtime and temporarily
  changes page protection. This is expected for a native code guard and can look suspicious to
  heuristic scanners.
- **A different crash still occurs** — this guard covers the two sites above only. It is not a general
  crash suppressor; a crash in another module needs its own analysis.

## Uninstall / disable

Disable the mod in the launcher or remove it in Vortex. On a normal module unload the original native
bytes are restored; if the game is killed, nothing persists because the patch exists only in process
memory.

## Build from source

Requirements: Windows x64, .NET SDK 8+, Bannerlord 1.5.7 installed.

From the repository root:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\NativeBattleGuard\build.ps1 `
  -BannerlordDir 'G:\Games\Mount & Blade II Bannerlord'
```

Output: `dist\Modules\NativeBattleGuard` and `dist\Native Battle Guard-1.0.0.zip`.

### Patcher test harness

`test\Harness.csproj` maps the real `TaleWorlds.Native.dll` in a standalone test process, applies the
patches, prints the patched bytes, and removes them again. It does **not** run a battle; it validates
the offset/byte-signature/code-cave/jump mechanics against the shipped native DLL.

```powershell
dotnet build .\NativeBattleGuard\test\Harness.csproj -c Release `
  -p:BannerlordDir='G:\Games\Mount & Blade II Bannerlord'
.\NativeBattleGuard\test\bin\Release\net472\NativeBattleGuardHarness.exe
```

Expected output includes:

```
Install: True | ... site A @+0x5DCB59 and site B @+0x675AD5 guarded.
siteA bytes: E9 ... 90 90 90 90 90 90
siteB bytes: E9 ... 90 90
After uninstall siteA: 48 8B 80 F0 0E 00 00 48 63 40 34
After uninstall siteB: 49 8B 87 D8 0A 00 00
```

## Known scope

- This fixes the two proven native null-main-agent reads. It does not fix unrelated crashes and does
  not make the player un-knockable.
- A third crash observed at 09:01 was in `ucrtbase.dll` (`wcstombs`, read from `0x4`). It has a
  different fault signature and is **not** covered by these two guards.
- The guard deliberately refuses to patch anything it does not recognise. A future game patch that
  changes those bytes will disable the guard until it is updated, which is safer than writing into
  unknown code.

## Version

**1.0.0** — first release: two native null-main-agent guards plus the main-agent removal diagnostic.
