# Naval Ballista Operator 1.5.7 — Implementation Plan

**Status:** Draft for execution
**Spec:** `docs/superpowers/specs/2026-11-30-naval-ballista-operator-design.md`
**Target:** Bannerlord 1.5.7, War Sails / NavalDLC 1.3.7
**Module:** `NavalBallistaOperator157`
**Display name:** Naval Ballista Operator (v1.5.7 Compatible)

## Goal

Add an operator slot to the naval Order of Battle deployment screen. The player can
assign a free companion as the ballista pilot of any ship with a ballista, assign
the player on the flagship, and let the mod remember the previous companion pilot
across battles. Accuracy, reload, ammo, damage and siege-engine formulas are not
changed.

## Architecture

Three layers:

1. **Deployment UI** — a Harmony subclass of `NavalOrderOfBattleFormationItemVM`,
   a prefab override with the operator badge, and screen patches for selection,
   pool state, tooltips and auto-selection.
2. **Battle start** — a Harmony prefix on
   `DefaultNavalMissionAgentSpawnLogic.OnDeploymentFinished` spawns and assigns the
   chosen operators before deployment mode is closed, plus a postfix that puts the
   player back on the flagship ballista if vanilla captain assignment moved them.
3. **Persistence** — a `CampaignBehaviorBase` stores remembered companion operators
   keyed by `Ship.RandomValue`, updated at mission end from the actual ballista
   pilot.

A static `BallistaOperatorSelectionManager` bridges the deployment VM layer and the
mission layer; it holds all per-battle state and is reset at mission end.

## Tech stack

- C# `net472`, built against Bannerlord 1.5.7 assemblies.
- Harmony (`Bannerlord.Harmony`), NavalDLC 1.3.7.
- GauntletUI prefab override at `GUI/Prefabs/OrderOfBattle/NavalOrderOfBattleFormationItem.xml`.
- Build with `dotnet build`, package with PowerShell like the existing modules.

## Test strategy

This is a Unity-adjacent game mod, so most verification is build/static/in-game.
The plan uses:

- **Pure resolver unit tests** for the three-pass selection order. Extract the
  scoring/reservation rules into `BallistaOperatorResolver.cs` with no game types
  beyond simple candidate records; a console test project asserts the rules.
- **Build checks** (`dotnet build`, module packaging, DLL hash).
- **In-game acceptance checklist** delegated to the user (the user explicitly does
  not want automated mission replays).

---

## Task 0 — Scaffold the module

**Files created:**

- `NavalBallistaOperator157/NavalBallistaOperator157.csproj`
- `NavalBallistaOperator157/build.ps1`
- `NavalBallistaOperator157/Module/SubModule.xml`
- `NavalBallistaOperator157/README.md`
- `NavalBallistaOperator157/SubModule.cs`
- `NavalBallistaOperator157/Log.cs`

**Step 1: csproj**

Copy the reference-assembly and reference style from `CharacterRenamer157.csproj`.
Add:

```xml
<AssemblyName>NavalBallistaOperator157</AssemblyName>
<RootNamespace>NavalBallistaOperator157</RootNamespace>
<Version>1.0.0.0</Version>
<AssemblyVersion>1.0.0.0</AssemblyVersion>
<FileVersion>1.0.0.0</FileVersion>
<Product>Naval Ballista Operator (v1.5.7 Compatible)</Product>
<EnableDefaultCompileItems>false</EnableDefaultCompileItems>
```

Compiler items:

```xml
<Compile Include="SubModule.cs" />
<Compile Include="Log.cs" />
<Compile Include="BallistaOperatorCampaignBehavior.cs" />
<Compile Include="BallistaOperatorMissionBehavior.cs" />
<Compile Include="BallistaOperatorResolver.cs" />
<Compile Include="BallistaOperatorSelectionManager.cs" />
<Compile Include="NavalBallistaFormationItemVM.cs" />
<Compile Include="NavalOrderOfBattlePatches.cs" />
<Compile Include="NavalDeploymentPatches.cs" />
<Compile Include="NavalMissionPatches.cs" />
```

References (HintPath groups):

- `$(GameBin)\0Harmony.dll` → use `$(HarmonyBin)\0Harmony.dll`
- `TaleWorlds.Core`, `TaleWorlds.CampaignSystem`, `TaleWorlds.CampaignSystem.ViewModelCollection`,
  `TaleWorlds.MountAndBlade`, `TaleWorlds.MountAndBlade.GauntletUI` (NativeBin),
  `TaleWorlds.Library`, `TaleWorlds.Localization`, `TaleWorlds.ObjectSystem`,
  `TaleWorlds.InputSystem`, `TaleWorlds.ScreenSystem`, `TaleWorlds.GauntletUI`,
  `TaleWorlds.GauntletUI.Data`, `TaleWorlds.GauntletUI.PrefabSystem`,
  `TaleWorlds.Engine.GauntletUI`, `SandBox`, `SandBox.GauntletUI`,
  `NavalDLC` from `$(BannerlordDir)\Modules\NavalDLC\bin\Win64_Shipping_Client\NavalDLC.dll`.

Add a `BannerlordDir` property group copied from `CompanionRespec157.csproj`,
plus `<HarmonyBin>$(BannerlordDir)\Modules\Bannerlord.Harmony\bin\Win64_Shipping_Client</HarmonyBin>`.

**Step 2: SubModule.xml**

```xml
<?xml version="1.0" encoding="utf-8"?>
<Module>
  <Name value="Naval Ballista Operator (v1.5.7 Compatible)" />
  <Id value="NavalBallistaOperator157" />
  <Version value="v1.0.0" />
  <RequiredBaseVersion value="v1.5.7" />
  <DefaultModule value="false" />
  <ModuleCategory value="Singleplayer" />
  <ModuleType value="Community" />
  <Official value="false" />
  <SingleplayerModule value="true" />
  <MultiplayerModule value="false" />
  <DependedModules>
    <DependedModule Id="Native" DependentVersion="v1.5.7" Optional="false" />
    <DependedModule Id="SandBoxCore" DependentVersion="v1.5.7" Optional="false" />
    <DependedModule Id="Sandbox" DependentVersion="v1.5.7" Optional="false" />
    <DependedModule Id="StoryMode" DependentVersion="v1.5.7" Optional="false" />
    <DependedModule Id="Bannerlord.Harmony" Optional="false" />
    <DependedModule Id="NavalDLC" Optional="false" />
  </DependedModules>
  <DependedModuleMetadatas>
    <DependedModuleMetadata id="Native" order="LoadBeforeThis" />
    <DependedModuleMetadata id="SandBoxCore" order="LoadBeforeThis" />
    <DependedModuleMetadata id="Sandbox" order="LoadBeforeThis" />
    <DependedModuleMetadata id="StoryMode" order="LoadBeforeThis" />
    <DependedModuleMetadata id="Bannerlord.Harmony" order="LoadBeforeThis" />
    <DependedModuleMetadata id="NavalDLC" order="LoadBeforeThis" />
  </DependedModuleMetadatas>
  <SubModules>
    <SubModule>
      <Name value="NavalBallistaOperator157" />
      <DLLName value="NavalBallistaOperator157.dll" />
      <SubModuleClassType value="NavalBallistaOperator157.SubModule" />
      <Tags>
        <Tag key="DedicatedServerType" value="none" />
        <Tag key="IsNoRenderModeElement" value="false" />
      </Tags>
    </SubModule>
  </SubModules>
</Module>
```

**Step 3: build.ps1**

Copy from `CompanionRespec157/build.ps1`, change names, add prefab copying:

```powershell
Copy-Item (Join-Path $root 'Module\GUI') (Join-Path $moduleDir 'GUI') -Recurse -Force
```

The module folder includes `GUI/Prefabs/OrderOfBattle/NavalOrderOfBattleFormationItem.xml`.
Vortex archive name: `Naval Ballista Operator (v1.5.7 Compatible)-1.0.0.zip`.

**Step 4: Log.cs**

A simple file logger next to the DLL, like `NativeBattleGuard/NativeLog`:

```csharp
internal static class Log
{
    private static readonly object Sync = new object();
    internal static string Path { get { ... } }
    internal static void Write(string line) { ... }
}
```

**Step 5: add to build-all.ps1 and README**

`build-all.ps1` project list gains `'NavalBallistaOperator157'`.

Root `README.md` module table gains a row:

```
| [`NavalBallistaOperator157`](NavalBallistaOperator157) | Managed Harmony patch | Bannerlord 1.5.7, `Bannerlord.Harmony`, War Sails / NavalDLC | Adds a ballista operator slot to the naval deployment screen ... |
```

**Commit:** `feat: scaffold NavalBallistaOperator157`

---

## Task 1 — Harmony bootstrap and lifecycle

**Files:**

- `SubModule.cs`

**Steps:**

1. `OnSubModuleLoad` installs all Harmony patches inside one `Harmony` instance
   with id `com.navalballistaoperator157`. Each patch is wrapped in a
   `TryPatch` helper that logs failure. Never throw.
2. `OnGameStart` registers `NavalBallistaOperatorCampaignBehavior` via
   `CampaignGameStarter.AddBehavior` when `game.GameType is Campaign`.
3. `OnMissionBehaviorInitialize(Mission mission)` adds
   `NavalBallistaOperatorMissionBehavior` once per mission.
4. `OnSubModuleUnloaded` unpatch all.
5. Logging: patch success/failure, IL pattern match, auto-selection decisions,
   spawn failures and missing heroes.

**Commit:** `feat: install Harmony patches and lifecycle hooks`

---

## Task 2 — Campaign persistence behavior

**File:** `BallistaOperatorCampaignBehavior.cs`

**Steps:**

1. Declare `NavalBallistaOperatorCampaignBehavior : CampaignBehaviorBase`.
2. Backing fields:

```csharp
private MBList<int> _shipKeys = new MBList<int>();
private MBList<string> _heroIds = new MBList<string>();
```

3. `RegisterEvents()` empty.
4. `SyncData(IDataStore dataStore)`:

```csharp
dataStore.SyncData("NavalBallistaOperatorShipKeys", ref _shipKeys);
dataStore.SyncData("NavalBallistaOperatorHeroIds", ref _heroIds);
EnsureLists();
```

`EnsureLists` initializes nulls after loading older/new saves.

5. Methods:

```csharp
internal string GetRememberedHero(int shipKey) { ... }
internal void SetRememberedHero(int shipKey, string heroId) { ... } // replace or append
internal void ClearRememberedHero(int shipKey) { ... }
```

Parallel lists keep the save format simple and deterministic. Use first indexed
match for lookup.

6. Persistence is keyed by `Ship.RandomValue`, not `StringId`.

**Commit:** `feat: persist previous ballista operators by ship RandomValue`

---

## Task 3 — Selection model and pure resolver

**Files:**

- `BallistaOperatorResolver.cs`
- `BallistaOperatorSelectionManager.cs`
- `tests/NavalBallistaOperator157.LogicTests/Program.cs`

**Step 1: pure resolver**

Create testable records and a resolver with no game types:

```csharp
internal sealed class OperatorCandidate
{
    public string HeroId;
    public int Engineering;
    public int Mariner;
    public bool IsPlayer;
    public bool IsMainHero;
    public int Score => Engineering + Mariner;
}
```

```csharp
internal sealed class OperatorSlot
{
    public int ShipKey;
    public bool NoOperator;
    public OperatorCandidate ManualOperator;  // player or companion
    public OperatorCandidate RememberedOperator;
    public string RememberedHeroId;
}
```

```csharp
internal sealed class BallistaOperatorResolver
{
    public static void Resolve(
        IList<OperatorSlot> slots,
        IReadOnlyList<OperatorCandidate> candidates,
        Func<int, string> getRememberedHeroId,
        Action<OperatorSlot, OperatorCandidate> assignAuto)
    {
        // pass 1: manual assignments reserve their candidates
        // pass 2: remembered operators, one per ship, reserved
        // pass 3: best free by Engineering + Mariner,
        //          ties: Engineering desc, Mariner desc, HeroId ordinal
    }
}
```

Rules to test:

- ship with `NoOperator` is skipped by all passes;
- manual operator wins over remembered and best;
- remembered hero is reserved for its own ship only;
- no hero is assigned twice;
- best picks highest `Engineering + Mariner`;
- ties break by Engineering, then Mariner, then HeroId (ordinal, deterministic);
- ships without candidates fall back to vanilla (no assignment);
- the player is never auto-selected.

**Step 2: console test**

`tests/NavalBallistaOperator157.LogicTests/Program.cs` includes the resolver source
via `<Compile Include="..\..\NavalBallistaOperator157\BallistaOperatorResolver.cs">`
or copies it. Assertions print `PASS`/`FAIL`; exit code 1 on failure.

Example tests:

```
Ship A remembered "hero-b", ship B no memory, candidates a(40/10), b(90/20), c(95/10), d(95/25).
Expect: A gets b, B gets d (95+25), c free, a free.
Manual on B = a, remembered on A = b: A gets b, B keeps a.
NoOperator on B: remembered pass skips B, best pass skips B.
Player manual on flagship: A gets player, no companion consumed.
```

**Commit:** `feat: add deterministic ballista operator resolver and tests`

---

## Task 4 — Formation VM subclass and prefab

**Files:**

- `NavalBallistaFormationItemVM.cs`
- `Module/GUI/Prefabs/OrderOfBattle/NavalOrderOfBattleFormationItem.xml`

**Step 1: subclass**

```csharp
public class NavalBallistaFormationItemVM : NavalOrderOfBattleFormationItemVM
{
    public NavalBallistaFormationItemVM(
        Formation formation,
        Action<NavalOrderOfBattleFormationItemVM> onSelected,
        Action<NavalOrderOfBattleFormationItemVM> onClassChanged,
        Action<NavalOrderOfBattleFormationItemVM> onFilterToggled)
        : base(formation, onSelected, onClassChanged, onFilterToggled) { }
```

Data-source properties (all `[DataSourceProperty]`):

- `HasBallista` — `Ship?.MissionShip?.ShipSiegeWeapon != null`.
- `HasBallistaOperator` — manager has an assignment for this ship key.
- `IsEmptyBallistaOperatorSlot` — `HasBallista && !HasBallistaOperator`.
- `IsAcceptingBallistaOperator` — manager selection mode targets this formation.
- `CanUsePlayerOperator` — `Ship?.IsFlagship == true` and the ship has a ballista.
- `ShowPlayerOperatorField` — `IsAcceptingBallistaOperator && CanUsePlayerOperator`.
- `IsPlayerBallistaOperator` — assignment exists and is player.
- `BallistaOperatorImageIdentifier` — `CharacterImageIdentifierVM` from hero
  VM's `ImageIdentifier`; null for player.
- `BallistaOperatorLabel` — hero name or `"You"`.
- `BallistaOperatorTooltip` — `BasicTooltipViewModel` built from manager data
  (assigned operator + Engineering/Mariner; empty: top three free candidates).
- `AssignBallistaOperatorHint` — hint text `"Drop a companion here"`.
- `PlayerOperatorLabel` — `"Player"`.
- `IsBallistaOperatorBadgeEnabled` — true while selection or assignment exists.
- `CancelOperatorLabel` — `"X"`.

Commands (public methods):

- `ExecuteBallistaOperatorBadgeClick()` - if selecting, cancel; otherwise begin
  selection without clearing the current assignment.
- `ExecuteBeginBallistaOperatorSelection()`
- `ExecuteAcceptBallistaOperator()` - assign manager's dragged/selected hero.
- `ExecuteAcceptPlayerOperator()` - assign player on flagship.
- `ExecuteClearBallistaOperator()` - explicit no-operator action; clear and begin
  empty-slot selection.
- `ExecuteCancelBallistaOperatorSelection()` - cancel; preserves an existing
  assignment, or keeps a preceding explicit clear if one was used.

`RefreshBallistaState()` raises `OnPropertyChangedWithValue` for every property
above so GauntletUI re-renders when `Ship` changes or the manager changes state.

**Step 2: prefab override**

Copy the vanilla `NavalOrderOfBattleFormationItem.xml` exactly, then insert the
operator widgets after the Ship Slot block (before Ship Name).

Badge geometry: ship slot is left 15, top 15, 158 wide, 90 high. Place the 38×38
badge at `MarginLeft="130" MarginTop="18"`.

```xml
<Widget Id="BallistaOperatorBadgeWidget"
       WidthSizePolicy="Fixed" HeightSizePolicy="Fixed"
       SuggestedWidth="38" SuggestedHeight="38"
       HorizontalAlignment="Left" VerticalAlignment="Top"
       MarginLeft="130" MarginTop="18"
       IsVisible="@HasBallista">
  <Children>
    <OrderOfBattleHeroDropWidget Id="BallistaOperatorDropButton"
         WidthSizePolicy="StretchToParent" HeightSizePolicy="StretchToParent"
         Brush="OrderOfBattle.CaptainSlot.Frame"
         AcceptDrop="true" DoNotPassEventsToChildren="true"
         UpdateChildrenStates="true"
         Command.Click="ExecuteBallistaOperatorBadgeClick"
         Command.Drop="ExecuteAcceptBallistaOperator">
      <Children>
        <BrushWidget DoNotAcceptEvents="true"
             WidthSizePolicy="StretchToParent" HeightSizePolicy="StretchToParent"
             Brush="OrderOfBattle.CaptainSlot.Background"/>
        <ImageIdentifierWidget DoNotAcceptEvents="true"
             DataSource="{BallistaOperatorImageIdentifier}"
             WidthSizePolicy="Fixed" HeightSizePolicy="Fixed"
             SuggestedWidth="32" SuggestedHeight="28"
             HorizontalAlignment="Center" VerticalAlignment="Center"
             IsVisible="@HasBallistaOperator"/>
        <BrushWidget DoNotAcceptEvents="true"
             WidthSizePolicy="Fixed" HeightSizePolicy="Fixed"
             SuggestedWidth="24" SuggestedHeight="20"
             HorizontalAlignment="Center" VerticalAlignment="Center"
             Brush="OrderOfBattle.Add.Captain.Icon"
             IsVisible="@IsEmptyBallistaOperatorSlot"/>
        <TextWidget DoNotAcceptEvents="true"
             WidthSizePolicy="CoverChildren" HeightSizePolicy="CoverChildren"
             HorizontalAlignment="Center" VerticalAlignment="Center"
             Text="@BallistaOperatorLabel"
             Brush="Naval.OrderOfBattle.ShipInfo.Text"
             Brush.FontSize="12"
             IsVisible="@IsPlayerBallistaOperator"/>
        <HintWidget DataSource="{BallistaOperatorTooltip}"
             WidthSizePolicy="StretchToParent" HeightSizePolicy="CoverChildren"
             Command.DragHoverBegin="ExecuteBeginHint"
             Command.DragHoverEnd="ExecuteEndHint"
             Command.HoverBegin="ExecuteBeginHint"
             Command.HoverEnd="ExecuteEndHint"/>
      </Children>
    </OrderOfBattleHeroDropWidget>
  </Children>
</Widget>

<ButtonWidget Id="BallistaPlayerButton"
     WidthSizePolicy="Fixed" HeightSizePolicy="Fixed"
     SuggestedWidth="44" SuggestedHeight="24"
     HorizontalAlignment="Left" VerticalAlignment="Top"
     MarginLeft="174" MarginTop="20"
     Brush="OrderOfBattle.Formation.HeroSlot"
     Command.Click="ExecuteAcceptPlayerOperator"
     IsVisible="@ShowPlayerOperatorField">
  <Children>
    <TextWidget WidthSizePolicy="CoverChildren" HeightSizePolicy="CoverChildren"
         HorizontalAlignment="Center" VerticalAlignment="Center"
         Text="@PlayerOperatorLabel"
         Brush="Naval.OrderOfBattle.ShipInfo.Text"
         Brush.FontSize="14"/>
  </Children>
</ButtonWidget>

<ButtonWidget Id="BallistaCancelButton"
     WidthSizePolicy="Fixed" HeightSizePolicy="Fixed"
     SuggestedWidth="18" SuggestedHeight="18"
     HorizontalAlignment="Left" VerticalAlignment="Top"
     MarginLeft="222" MarginTop="22"
     Brush="OrderOfBattle.CaptainSlot.Frame"
     Command.Click="ExecuteCancelBallistaOperatorSelection"
     IsVisible="@IsAcceptingBallistaOperator">
  <Children>
    <TextWidget WidthSizePolicy="CoverChildren" HeightSizePolicy="CoverChildren"
         HorizontalAlignment="Center" VerticalAlignment="Center"
         Text="@CancelOperatorLabel"
         Brush="Naval.OrderOfBattle.ShipInfo.Text"
         Brush.FontSize="12"/>
  </Children>
</ButtonWidget>
```

Notes:

- `ImageIdentifierWidget` binds to `CharacterImageIdentifierVM`, so no explicit
  `ImageId`/`TextureProviderName` attributes are needed.
- Remove `DoNotAcceptEvents` from the outer badge widget so click and drop reach
  the `OrderOfBattleHeroDropWidget`.
- The prefab must be loaded after NavalDLC; `SubModule.xml` load order guarantees it.

**Step 3: transpiler patch**

Patch `NavalOrderOfBattleVM.RefreshFormations`:

- verify the IL before installing by scanning the byte array for a `newobj`
  token whose `ResolveMethod` declaring type is
  `NavalOrderOfBattleFormationItemVM`; log match/failure.
- install a Harmony transpiler that replaces that constructor operand with
  `AccessTools.Constructor(typeof(NavalBallistaFormationItemVM), ...)`.
- if no match, leave vanilla VM in place; the badge stays hidden and the screen
  remains usable.
- log `IlMatch = true/false` at load.

**Commit:** `feat: add operator badge VM subclass and prefab override`

---

## Task 5 — Screen patches

**File:** `NavalOrderOfBattlePatches.cs`

Patches (all Harmony, wrapped in `TryPatch`):

1. `NavalOrderOfBattleVM.RefreshAll` — postfix:
   - set `BallistaOperatorSelectionManager.Screen = __instance`;
   - call `ApplyOperatorState(__instance)`;
   - this keeps operator heroes out of `UnassignedHeroes` and refreshes badges.
2. `NavalOrderOfBattleVM.FinalizeInitialization` — postfix:
   - call `BallistaOperatorSelectionManager.ResolveAutoSelection(__instance)`
     once per screen (flag on manager);
   - call `ApplyOperatorState`.
3. `NavalOrderOfBattleHeroItemVM.ExecuteSelect` — prefix (drag begin):
   - if `BallistaOperatorSelectionManager.IsSelecting`:
     set `DraggedHero = __instance`; return false;
     otherwise return true.
   - only free, non-main, non-disabled heroes can be dragged in operator mode;
     if not free, return false.
4. `NavalOrderOfBattleHeroItemVM.ExecuteToggleSelect` — prefix (click):
   - if selecting and hero is free: assign directly to the active formation,
     return false;
   - if selecting and hero not free: return false (do nothing);
   - otherwise return true.
5. `NavalOrderOfBattleHeroItemVM.GetTooltip` — postfix:
   - insert an Engineering row for the hero (after the name/party rows, before
     the existing skill block) using `DefaultSkills.Engineering`.
6. `NavalOrderOfBattleFormationItemVM.ExecuteSelect` — prefix:
   - if operator selection is active and `__instance != ActiveFormation`,
     cancel selection; return true (vanilla formation selection continues).
7. `NavalOrderOfBattleVM.ExecuteClearHeroAndShipSelection` — prefix:
   - if operator selection is active, cancel it; return true.

Selection-manager behavior:

- `BeginSelection(formation)`:
  - cancel any active selection;
  - clear vanilla hero/ship selection (`Screen.ExecuteClearHeroAndShipSelection()`
    before setting active);
  - set active formation, selection flag;
  - collect free candidates from `Screen.UnassignedHeroes`, excluding main hero
    and disabled heroes; store original `IsSelected` values;
  - set `IsSelected = true` on free candidates;
  - refresh badges.
- `CancelSelection()`:
  - restore original `IsSelected` values;
  - clear active formation and selection flag;
  - refresh badges.
- `AssignCompanion(formation, heroVm)`:
  - validate heroVm is free (`GetCanBeUnassignedOrMoved`, not disabled, not
    main hero, not already assigned);
  - remove the target ship from `NoOperatorShips`;
  - store manual assignment;
  - finish selection, restore highlights;
  - `ApplyOperatorState`.
- `AssignPlayer(formation)`:
  - require `formation.CanUsePlayerOperator`;
  - store player assignment;
  - remove no-operator state;
  - finish selection;
  - `ApplyOperatorState`.
- `ClearAndBegin(formation)`:
  - free the old operator (hero returns to pool);
  - add this ship key to `NoOperatorShips`;
  - begin selection.
- `ApplyOperatorState(screen)`:
  - drop assignments whose ship is gone, has no ballista, or whose hero is now
    a captain of another formation;
  - for every hero in `UnassignedHeroes`, remove if assigned as an operator;
  - for every free candidate, re-add to `UnassignedHeroes` if free and missing;
  - call `formation.RefreshBallistaState()` and set accepting flag;
  - re-apply highlights if selection is active.
- `ResolveAutoSelection(screen)`:
  - build free candidates from `UnassignedHeroes` (captains excluded);
  - pass 1: keep manual assignments and reserve their heroes;
  - pass 2: for each ship without manual/no-operator, read remembered hero id
    from campaign behavior, find that free hero, assign auto and reserve;
  - pass 3: for remaining ships, choose best free by Engineering+Mariner with
    Engineering/Mariner/HeroId tie-breaks, assign auto and reserve;
  - never auto-select the player;
  - `ApplyOperatorState`.
- `ResolveForBattleStart()`:
  - revalidate stored assignments against actual mission ships/captains;
  - fill missing assignments from remembered + best free candidates captured at
    screen time;
  - preserve manual and no-operator ships.
- `Reset()`:
  - clear assignments, candidates, selection state and no-operator set at
    mission end.

**Commit:** `feat: add naval deployment selection flow and auto-selection`

---

## Task 6 — Battle start assignment and persistence

**Files:**

- `BallistaOperatorMissionBehavior.cs`
- `NavalDeploymentPatches.cs`
- `NavalMissionPatches.cs`

**Step 1: deployment prefix**

Patch `DefaultNavalMissionAgentSpawnLogic.OnDeploymentFinished`:

```csharp
internal static class NavalDeploymentPatches
{
    internal static void Prefix(DefaultNavalMissionAgentSpawnLogic __instance)
    {
        try { BallistaOperatorBattleStart.Apply(__instance); }
        catch (Exception ex) { Log.Write(...); }
    }

    internal static void Postfix(DefaultNavalMissionAgentSpawnLogic __instance)
    {
        try { BallistaOperatorBattleStart.ReassertPlayerOperators(); }
        catch (Exception ex) { Log.Write(...); }
    }
}
```

Prefix `Apply`:

1. `selectionManager.ResolveForBattleStart()`.
2. Get `Mission.Current`, `NavalShipsLogic`, `NavalAgentsLogic`.
3. For each ship key in assignments:
   - find `MissionShip` whose `ShipOrigin is Ship campaignShip` and
     `campaignShip.RandomValue == key`;
   - skip if no `ShipSiegeWeapon`.
   - **Player assignment:** `ship.Formation.SetControlledByAI(true, false)`;
     `Agent.Main` must exist; `AssignToBallista(ship, Agent.Main)`.
   - **Companion assignment:**
     - if `agentsLogic.IsAgentOnAnyShip(heroOrigin, out agent, out onShip)`:
       - if `onShip != ship` and `onShip.Formation.Captain == agent`, log and skip;
       - otherwise `agentsLogic.TransferAgentToShip(agent, ship)`.
     - else `agentsLogic.SpawnExistingHero(heroOrigin, ship, out agent)`.
     - `AssignToBallista(ship, agent)`.
4. `AssignToBallista`:
   - `var weapon = ship.ShipSiegeWeapon;`
   - if `weapon.PilotAgent == agent`, return.
   - if `weapon.PilotAgent != null`, stop it with flags
     `AutoAttachAfterStoppingUsingGameObject | DoNotWieldWeaponAfterStoppingUsingGameObject`;
   - if `weapon.PilotStandingPoint.MovingAgent != null` and not agent, stop it;
   - `weapon.AddAgentAtSlotIndex(agent, weapon.PilotStandingPointSlotIndex)`.
5. Do not patch siege-engine calculation model.

Postfix `ReassertPlayerOperators`:

- after vanilla `OnDeploymentFinished` completes and deployment mode is closed,
  for every player-assignment ship:
  - if the helm pilot is `Agent.Main`, stop using the helm and attach back;
  - re-assert `Agent.Main` on the ballista with `AddAgentAtSlotIndex` if needed;
  - ensure the formation is still `SetControlledByAI(true, false)`.
- This compensates for vanilla `NavalShipAgents.AssignAndTeleportCrewToShipMachines`
  assigning the player formation captain to the helm.

**Decision:** no `IsPlayerShip` transpiler on `ShipOrder.ManageShipDetachments`.
`HasPlayerStandingPointEntity` is only set by `NavalRaidMissionController`, not
regular naval battles, so the line 1784 player kick does not run. The helm
assignment at lines 1927/2030 accepts the AI-controlled formation.

**Step 2: mission behavior**

```csharp
internal sealed class BallistaOperatorMissionBehavior : MissionBehavior
{
    public override MissionBehaviorType BehaviorType => MissionBehaviorType.Other;

    public override void OnMissionTick(float dt)
    {
        BallistaOperatorSelectionManager.CancelOnEscapeIfActive();
    }

    public override void OnMissionEnd()
    {
        BallistaOperatorPersistence.SaveRememberedOperators();
        BallistaOperatorSelectionManager.Reset();
    }
}
```

`CancelOnEscapeIfActive` checks `Input.IsHotKeyReleased("Exit")` only (the
Cancel button and card-click cancel remain the primary paths).

**Step 3: persistence update**

`BallistaOperatorPersistence.SaveRememberedOperators`:

- `Campaign.Current?.GetCampaignBehavior<NavalBallistaOperatorCampaignBehavior>()`;
- `Mission.Current.GetMissionBehavior<NavalShipsLogic>()`;
- for each ship with `ShipSiegeWeapon != null` and `ShipOrigin is Ship campaignShip`:
  - `pilot = ship.ShipSiegeWeapon.PilotAgent`;
  - if pilot is null, continue;
  - `troop = pilot.Origin?.Troop as CharacterObject`;
  - `hero = troop?.HeroObject`;
  - if hero is null or `hero.CharacterObject.IsPlayerCharacter`, continue;
  - `campaignBehavior.SetRememberedHero(campaignShip.RandomValue, hero.StringId)`.
- Player/non-hero pilots do not update the record.
- Wrap in try/catch and log.

**Commit:** `feat: spawn operators at battle start and persist them at mission end`

---

## Task 7 — Packaging, install and documentation

**Files:**

- `NavalBallistaOperator157/build.ps1`
- `build-all.ps1`
- root `README.md`
- `NavalBallistaOperator157/README.md`

**Steps:**

1. build.ps1:
   - copy DLL, `SubModule.xml`, `README.md` and `GUI` tree;
   - validate `SubModule.xml` Id/version;
   - create Vortex archive;
   - print DLL SHA256.
2. build-all.ps1 include the project.
3. Root README row and install notes.
4. Build and verify:
   ```powershell
   .\build-all.ps1
   ```
   Expected: all modules build, `dist\Modules\NavalBallistaOperator157\...` exists,
   zip exists, DLL hash printed.
5. Install into `G:\Games\Mount & Blade II Bannerlord\Modules\NavalBallistaOperator157`
   and verify installed DLL hash equals built hash.
6. Commit and push.

**Commit:** `build: package and install Naval Ballista Operator`

---

## Acceptance checklist for the user

Run one short naval battle, not a diagnostic replay:

1. Ship with a ballista shows the badge; ship without a ballista shows none.
2. Assign a free companion: portrait appears, hero leaves the pool, hero is
   actually at the ballista at battle start.
3. Assign a captain of another ship as operator: must first return that captain
   to the pool.
4. Assign the player on the flagship: player starts at the ballista, ship is
   AI-steered.
5. Clear a badge, then cancel: slot stays empty for this battle, vanilla crew
   mans the ballista.
6. No manual choice, previous companion operator: preselected and assigned.
7. No previous operator: highest Engineering + Mariner free companion selected.
8. No eligible companion: vanilla behavior unchanged.
9. Save, load and next naval battle: remembered operator still appears.
10. Accuracy, reload, ammo and damage feel unchanged.
11. Leaving the flagship ballista leaves the ship AI-steered; walking to the
    helm and pressing the action button displaces the AI pilot and lets the
    player steer manually.
12. No crash if a patch fails (check log).
13. Existing captain/ship drag-and-drop and the rest of the deployment screen
    still work.

---

## Risks and fallback rules

- **Spawn timing:** prefix runs before `SetDeploymentMode(false)`, so deployment
  mode is active. If `SpawnExistingHero` returns false, log and skip; vanilla
  crew mans the ballista.
- **Player captain helm assignment:** postfix reasserts the player on the
  ballista and lets vanilla assign an AI helm on the next detachment tick.
- **Transpiler mismatch:** log, leave vanilla VM; badge hidden via missing/false
  data source, screen usable.
- **Prefab override load order:** document that this module must load after
  NavalDLC and after any other mod overriding the same prefab.
- **Internal APIs:** only `SpawnExistingHero` is public in NavalDLC 1.3.7;
  `NavalShipAgents` is internal, so avoid patching it. Persistence uses
  public campaign APIs.
- **Ship key collision:** `Ship.RandomValue` collision is theoretically possible
  but negligible; if needed, add `OriginShipId` to the key in a follow-up.
- **No MCM / settings:** version 1 has no settings menu.
