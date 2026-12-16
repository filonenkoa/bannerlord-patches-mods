# RBM Ledger Save Fix

Prevents RBM Campaign's clan finance and settlement history from making saves
unloadable in Mount & Blade II: Bannerlord **1.5.7** with **RBM 4.8.2**.

## The problem

RBM Campaign stores its finance history (`RBMClanFinanceHist`) as a dictionary
of comma-separated columns in string values. The `lines` value contains every
day's income and expense detail (`LTribute Income=...;...;#adj=...`). As the
clan grows and Improved Garrisons and other systems add more named lines per
day, that single string grows without any byte limit.

Bannerlord's save format stores each string entry length as a signed 16-bit
value, so a single string can be at most **32,767 bytes** (UTF-8, including the
4-byte length prefix). When the RBM history crosses that size, the length wraps
negative while saving. The save is still written without an error, but loading
it fails with:

```text
Array dimensions exceeded supported range.
Error: Could not load the game!
```

The same packing is used by RBM's other per-day history series.

## What the patch does

The mod installs a Harmony postfix on
`RBMCampaign.RBMTownLedger.AppendStr(Dictionary<string, string>, string, string)`.
After RBM appends a day column, the postfix checks the UTF-8 byte length of the
resulting string. If it is above **30,000 bytes**, the oldest comma-separated
columns are replaced with `-` one by one until the string fits. RBM already
treats `-` as a day column with no detail, so:

- the number of columns and the alignment between RBM's history series stay
  intact;
- all gold, totals, start/end values and gameplay calculations are untouched;
- the newest columns are preserved. With a normal ledger the last 30 visible
  days stay detailed; if the ledger grows beyond that, older visible days keep
  their totals and simply show no per-line breakdown.

Every trim is written to the log:

```text
trimmed history 'lines' from 31284 to 29631 UTF-8 bytes.
```

The same byte cap applies to every string appended through
`RBMTownLedger.AppendStr`, not only `lines`, so other growing RBM history series
cannot trigger the same save limit.

## Important limitation

This mod prevents **future** occurrences. It cannot load a save that already
contains an oversized history entry; use
`tools\repair-rbm-ledger-saves.ps1` from the repository to repair an already
broken save (close the game first; the script backs up the original file).
Install this mod before making new saves from a repaired or older working save.

## Requirements

- Mount & Blade II: Bannerlord 1.5.7
- `Bannerlord.Harmony`
- `RBM` 4.8.2 (the patch targets `RBMCampaign.dll`, method
  `RBMTownLedger.AppendStr`)

The mod is singleplayer-only and independent from all other modules. If RBM
changes or removes `RBMTownLedger.AppendStr`, the log records that the patch was
not applied and nothing else is changed.

## Install

Install and enable `Bannerlord.Harmony` and `RBM` first, then enable
`RBM Ledger Save Fix (v1.5.7 Compatible)` after them in the launcher mod order.

Log file:

```text
Modules\RBMLedgerSaveFix157\bin\Win64_Shipping_Client\RBMLedgerSaveFix157.log
```

A working session starts with:

```text
patched RBMCampaign.RBMTownLedger.AppendStr. History strings are capped at 30000 UTF-8 bytes.
```

## Build

```powershell
.\build.ps1 -BannerlordDir 'G:\Games\Mount & Blade II Bannerlord'
```

The build produces `dist\Modules\RBMLedgerSaveFix157` and a Vortex-ready zip.

## Tests

```powershell
dotnet run --project tests\RBMLedgerSaveFix157.LogicTests\RBMLedgerSaveFix157.LogicTests.csproj
```

The logic tests cover unchanged short histories, oldest-column replacement,
column-count and newest-column preservation, UTF-8 multi-byte text, already
cleared columns, an oversized single column and a realistic 50-day ledger.
They do not require the game.
