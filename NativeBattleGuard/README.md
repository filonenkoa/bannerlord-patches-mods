# Native Battle Guard (Main Agent Crash Fix) — Bannerlord 1.5.7

An independent module that stops the `0xC0000005` crash which kills Bannerlord 1.5.7 in the middle of
land battles, after the player agent has been removed from the battle while the fight goes on.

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

Both dumps have the null pointer in `[[Mission+0xAD8]+0xEF0]`, the native main-agent slot. The first
fault is in `FUN_1805dc8b0` (the shield-break effect; the function contains the strings `metal` and
`psys_game_shield_break`). It is reached from `FUN_1805f62e0` with agent index `-1`, and the negative
index is what selects the main-agent slot. The second fault is in `FUN_180675340`, in an agent-effect
block that checks that same pointer in neighbouring branches but not in this one.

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
- **Site B (0x675AD5)** — if the main-agent pointer is null, the block jumps to its own existing
  skip target `0x675D35` instead of reading address `0xF8`.

Nothing is changed for non-null agents. No game rule, damage, AI or mission flow is touched, and no
managed methods are patched.

On `OnSubModuleUnloaded()` the original bytes are restored and the cave page is released.

## Requirements

- Mount & Blade II Bannerlord **v1.5.7** (the patch is bound to the exact native build it verified).
- No Harmony dependency.
- Windows x64.

## Install

Copy `Modules\NativeBattleGuard` into `<game>\Modules\`, or install
`Native Battle Guard-1.0.0.zip` with Vortex ("Install from file"). Enable it in the launcher mod order.

The first mission shows one cyan message: `[Native Guard] Active.` If the module could not verify or
patch the code, the message is red and the reason is in `Modules/NativeBattleGuard/NativeBattleGuard.log`.

## Verify

`NativeBattleGuard.log` contains a line like:

```
[2026-11-25 10:00:00] INSTALL OK: TaleWorlds.Native.dll base 0x7FFA0FE70000; caves at 0x...; site A @+0x5DCB59 and site B @+0x675AD5 guarded.
```

If the game build changes and the signatures no longer match, the log says
`INSTALL FAILED: site A byte signature does not match this TaleWorlds.Native.dll build; nothing was changed.`

The same log gets a line whenever the mission main agent is removed:

```
[...] MAIN AGENT REMOVED: state=Unconscious, mode=Battle
```

That line is written before vanilla clears `Mission.MainAgent`, so a future crash report can show
directly whether the guarded null-pointer condition was caused by a player knockout.

## Known scope

- This fixes the two proven native null-main-agent reads. It does not fix unrelated crashes and does
  not make the player un-knockable.
- The guard deliberately refuses to patch anything it does not recognise. A future game patch that
  changes those bytes will disable the guard until it is updated, which is safer than writing into
  unknown code.
- Because it edits native code in memory, some antivirus products may report the module; that is a
  false positive caused by runtime code patching, not by any downloaded payload.
