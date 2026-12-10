using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NavalDLC.CharacterDevelopment;
using NavalDLC.Missions.Objects;
using NavalDLC.ViewModelCollection.OrderOfBattle;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.CharacterDevelopment;
using TaleWorlds.CampaignSystem.Naval;
using TaleWorlds.Core;
using TaleWorlds.InputSystem;
using TaleWorlds.Library;
using TaleWorlds.Localization;
using TaleWorlds.MountAndBlade;

namespace NavalBallistaOperator157
{
    /// <summary>
    /// Per-battle state for ballista operator selection on the naval deployment
    /// screen. This state is deliberately mission-scoped: it is never saved.
    ///
    /// Manual assignments are kept separately from automatic assignments so a
    /// fresh auto-resolution cannot mistake an old auto choice for a manual one.
    /// </summary>
    internal static class BallistaOperatorSelectionManager
    {
        internal sealed class OperatorAssignment
        {
            internal int ShipKey;
            internal IAgentOriginBase Origin;
            internal bool IsPlayer;
            internal bool IsManual;
            internal string HeroId;
            internal NavalOrderOfBattleHeroItemVM HeroVm;
        }

        internal static NavalOrderOfBattleVM Screen;
        internal static bool IsSelecting;
        internal static NavalBallistaFormationItemVM ActiveFormation;
        internal static NavalOrderOfBattleHeroItemVM DraggedHero;

        /// <summary>
        /// Manual choices only. An explicit no-operator choice is separate so it
        /// survives auto resolution for this battle.
        /// </summary>
        private static readonly Dictionary<int, OperatorAssignment> ManualAssignments =
            new Dictionary<int, OperatorAssignment>();

        /// <summary>
        /// Current auto-resolver output. Rebuilt from manual state and the current
        /// pool whenever the screen refreshes or the battle starts.
        /// </summary>
        private static readonly Dictionary<int, OperatorAssignment> AutoAssignments =
            new Dictionary<int, OperatorAssignment>();

        private static readonly HashSet<int> NoOperatorShips = new HashSet<int>();

        private static readonly List<OperatorCandidate> Candidates = new List<OperatorCandidate>();

        private static readonly Dictionary<string, IAgentOriginBase> OriginsByHeroId =
            new Dictionary<string, IAgentOriginBase>();

        private static readonly Dictionary<string, NavalOrderOfBattleHeroItemVM> HeroVmByHeroId =
            new Dictionary<string, NavalOrderOfBattleHeroItemVM>();

        private static readonly Dictionary<NavalOrderOfBattleHeroItemVM, bool> OriginalSelection =
            new Dictionary<NavalOrderOfBattleHeroItemVM, bool>();

        private static readonly Dictionary<NavalOrderOfBattleHeroItemVM, bool> OriginalDisabled =
            new Dictionary<NavalOrderOfBattleHeroItemVM, bool>();

        private static readonly HashSet<NavalOrderOfBattleHeroItemVM> TemporarilyAddedHeroes =
            new HashSet<NavalOrderOfBattleHeroItemVM>();

        private static readonly FieldInfo AllHeroesField =
            typeof(NavalOrderOfBattleVM).GetField("_allHeroes", BindingFlags.Instance | BindingFlags.NonPublic);

        internal static void BeginScreen(NavalOrderOfBattleVM screen)
        {
            if (screen == null)
            {
                return;
            }

            if (!ReferenceEquals(Screen, screen))
            {
                Reset();
                Screen = screen;
            }
        }

        internal static void BeginSelection(NavalBallistaFormationItemVM formation)
        {
            if (Screen == null || formation == null || !IsAssignableFormation(formation))
            {
                return;
            }

            CancelSelection();
            ActiveFormation = formation;
            DraggedHero = null;

            Screen.ExecuteClearHeroAndShipSelection();
            IsSelecting = true;
            RefreshCandidateList(Screen);
            EnsureCandidatesVisible(Screen);
            ApplyOperatorState(Screen);
        }

        internal static void CancelSelection()
        {
            if (!IsSelecting)
            {
                return;
            }

            foreach (var pair in OriginalSelection)
            {
                if (pair.Key != null)
                {
                    try
                    {
                        pair.Key.IsSelected = pair.Value;
                    }
                    catch
                    {
                    }
                }
            }

            OriginalSelection.Clear();
            RestoreDisabledStateAndPool();
            DraggedHero = null;
            IsSelecting = false;
            ActiveFormation = null;

            if (Screen != null)
            {
                ApplyOperatorState(Screen);
            }
        }

        internal static bool AssignDraggedOrSelected(NavalBallistaFormationItemVM formation)
        {
            var hero = DraggedHero ?? Screen?.SelectedHero;
            DraggedHero = null;
            return AssignCompanion(formation, hero);
        }

        internal static bool AssignCompanion(NavalBallistaFormationItemVM formation, NavalOrderOfBattleHeroItemVM heroVm)
        {
            if (Screen == null || formation == null || heroVm == null)
            {
                return false;
            }

            if (!IsAssignableFormation(formation) || !IsFree(heroVm) || IsCaptain(heroVm) || IsOperatorHero(heroVm))
            {
                return false;
            }

            if (!TryGetShipKey(formation, out int key, out Ship campaignShip))
            {
                Log.Write("AssignCompanion: formation has no stable ship key; ship=" + (formation.Ship == null ? "none" : formation.Ship.ShipName));
                return false;
            }

            string heroId = HeroIdOf(heroVm);
            if (string.IsNullOrEmpty(heroId))
            {
                Log.Write("AssignCompanion: hero has no StringId; skipping.");
                return false;
            }

            ManualAssignments[key] = new OperatorAssignment
            {
                ShipKey = key,
                Origin = heroVm.AgentOrigin,
                IsManual = true,
                HeroId = heroId,
                HeroVm = heroVm
            };

            AutoAssignments.Remove(key);
            NoOperatorShips.Remove(key);
            CancelSelection();
            ApplyOperatorState(Screen);

            Log.Write("Manual companion operator assigned: shipKey=" + key
                + ", hero=" + heroId
                + ", ship=" + (campaignShip == null ? "?" : campaignShip.Name.ToString()));
            return true;
        }

        internal static bool AssignPlayer(NavalBallistaFormationItemVM formation)
        {
            if (Screen == null || formation == null || !IsAssignableFormation(formation) || !formation.CanUsePlayerOperator)
            {
                return false;
            }

            if (!TryGetShipKey(formation, out int key, out _))
            {
                Log.Write("AssignPlayer: formation has no stable ship key.");
                return false;
            }

            ManualAssignments[key] = new OperatorAssignment
            {
                ShipKey = key,
                IsPlayer = true,
                IsManual = true
            };

            AutoAssignments.Remove(key);
            NoOperatorShips.Remove(key);
            CancelSelection();
            ApplyOperatorState(Screen);

            Log.Write("Manual player operator assigned: shipKey=" + key);
            return true;
        }

        internal static void ClearAndBegin(NavalBallistaFormationItemVM formation)
        {
            if (Screen == null || formation == null || !IsAssignableFormation(formation))
            {
                return;
            }

            if (TryGetShipKey(formation, out int key, out _))
            {
                ManualAssignments.Remove(key);
                AutoAssignments.Remove(key);
                NoOperatorShips.Add(key);
            }

            BeginSelection(formation);
        }

        internal static void ResolveAutoSelection(NavalOrderOfBattleVM screen)
        {
            BeginScreen(screen);
            if (screen == null || screen.AllFormations.Count == 0)
            {
                return;
            }

            ValidateManualAssignments();
            ClearAutoAssignments();
            RefreshCandidateList(screen);

            var slots = BuildSlots(screen, includeCurrentAssignments: true);
            var freeCandidates = Candidates.Where(c => IsCandidateAvailable(c)).ToList();

            BallistaOperatorResolver.Resolve(
                slots,
                freeCandidates,
                key => GetCampaignBehavior()?.GetRememberedHero(key),
                AssignAuto);

            ApplyOperatorState(screen);
            Log.Write("Auto-selection resolved: candidates=" + freeCandidates.Count + ", ships=" + slots.Count);
        }

        internal static void ResolveForBattleStart()
        {
            // Battle start runs after the deployment screen has been torn down:
            // NavalOrderOfBattleVM.OnFinalize clears AllFormations/_allHeroes/_allShips
            // and disables the VM before DefaultNavalMissionAgentSpawnLogic.OnDeploymentFinished
            // fires. Re-validating or re-resolving against that VM here dropped every
            // manual assignment ("no selectable ballista formation") and wiped auto
            // state, which made the whole battle-start path a no-op: vanilla put the
            // player back at the helm and the ballista kept the deployment-time pilot.
            //
            // The manual + auto state resolved while the screen was alive is the
            // authoritative per-battle choice (auto is rebuilt on every RefreshAll).
            // ApplyAssignments re-checks every assignment against live mission state
            // (ship exists, ballista present, not sinking, valid origin, not a captain
            // of another ship) and skips anything invalid, so no screen validation is
            // needed here.
            var snapshot = GetAssignmentsSnapshot();
            Log.Write("Battle start: applying " + snapshot.Count + " assignment(s) (manual="
                + ManualAssignments.Count + ", auto=" + AutoAssignments.Count + ").");
        }

        internal static void ApplyOperatorState(NavalOrderOfBattleVM screen)
        {
            if (screen == null || screen.AllFormations.Count == 0)
            {
                return;
            }

            Screen = screen;

            ValidateManualAssignments();
            ValidateAutoAssignments();

            RemoveOperatorHeroesFromPool(screen);

            if (IsSelecting)
            {
                RefreshCandidateList(screen);
                EnsureCandidatesVisible(screen);
            }

            foreach (var formation in screen.AllFormations)
            {
                if (formation is NavalBallistaFormationItemVM ballistaFormation)
                {
                    ballistaFormation.SetAcceptingBallistaOperator(
                        IsSelecting && ActiveFormation == ballistaFormation && IsAssignableFormation(ballistaFormation));
                    ballistaFormation.RefreshBallistaState();
                }
            }

            if (IsSelecting)
            {
                ApplyHighlights();
            }
        }

        internal static void ApplyHighlights()
        {
            if (Screen == null || !IsSelecting)
            {
                return;
            }

            foreach (var candidate in Candidates)
            {
                if (candidate == null || candidate.IsMainHero)
                {
                    continue;
                }

                if (!HeroVmByHeroId.TryGetValue(candidate.HeroId, out var heroVm) || heroVm == null)
                {
                    continue;
                }

                if (IsCaptain(heroVm) || IsOperatorHero(heroVm))
                {
                    continue;
                }

                if (!OriginalSelection.ContainsKey(heroVm))
                {
                    OriginalSelection[heroVm] = heroVm.IsSelected;
                }

                heroVm.IsSelected = true;
            }
        }

        internal static void CancelOnEscapeIfActive()
        {
            if (!IsSelecting)
            {
                return;
            }

            try
            {
                // The static Input API in 1.5.7 has IsKeyReleased, not the
                // Gauntlet screen-layer IsHotKeyReleased used by the deployment view.
                if (Input.IsKeyReleased(InputKey.Escape))
                {
                    CancelSelection();
                }
            }
            catch
            {
            }
        }

        internal static void Reset()
        {
            ManualAssignments.Clear();
            AutoAssignments.Clear();
            NoOperatorShips.Clear();
            Candidates.Clear();
            OriginsByHeroId.Clear();
            HeroVmByHeroId.Clear();
            OriginalSelection.Clear();
            OriginalDisabled.Clear();
            TemporarilyAddedHeroes.Clear();
            IsSelecting = false;
            ActiveFormation = null;
            DraggedHero = null;
            Screen = null;
        }

        internal static bool HasAssignment(NavalBallistaFormationItemVM formation, out OperatorAssignment assignment)
        {
            assignment = null;
            if (formation == null || !TryGetShipKey(formation, out int key, out _))
            {
                return false;
            }

            if (ManualAssignments.TryGetValue(key, out assignment) && assignment != null)
            {
                return true;
            }

            return AutoAssignments.TryGetValue(key, out assignment) && assignment != null;
        }

        internal static bool IsNoOperatorShip(NavalBallistaFormationItemVM formation)
        {
            if (formation == null || !TryGetShipKey(formation, out int key, out _))
            {
                return false;
            }

            return NoOperatorShips.Contains(key);
        }

        internal static bool TryGetShipKey(NavalBallistaFormationItemVM formation, out int key, out Ship campaignShip)
        {
            key = 0;
            campaignShip = null;

            if (formation == null || formation.Ship == null || formation.Ship.ShipOrigin == null)
            {
                return false;
            }

            campaignShip = formation.Ship.ShipOrigin as Ship;
            if (campaignShip == null)
            {
                return false;
            }

            if (formation.Ship.MissionShip == null)
            {
                return false;
            }

            key = campaignShip.RandomValue;
            return true;
        }

        internal static bool HasBallista(NavalBallistaFormationItemVM formation)
        {
            return formation != null
                && formation.Ship != null
                && formation.Ship.MissionShip != null
                && formation.Ship.MissionShip.ShipSiegeWeapon != null;
        }

        internal static bool IsAssignableFormation(NavalBallistaFormationItemVM formation)
        {
            return HasBallista(formation) && formation.IsEnabled && formation.IsSelectable;
        }

        internal static bool CanAssignHero(NavalOrderOfBattleHeroItemVM heroVm)
        {
            return heroVm != null
                && IsFree(heroVm)
                && !IsCaptain(heroVm)
                && !IsOperatorHero(heroVm);
        }

        internal static List<OperatorAssignment> GetAssignmentsSnapshot()
        {
            var snapshot = new List<OperatorAssignment>();
            var seen = new HashSet<int>();

            // Manual choices win over auto choices for the same ship.
            foreach (var pair in ManualAssignments)
            {
                if (pair.Value != null && !seen.Contains(pair.Key))
                {
                    snapshot.Add(pair.Value);
                    seen.Add(pair.Key);
                }
            }

            foreach (var pair in AutoAssignments)
            {
                if (pair.Value != null && !seen.Contains(pair.Key))
                {
                    snapshot.Add(pair.Value);
                    seen.Add(pair.Key);
                }
            }

            return snapshot;
        }

        internal static bool IsFree(NavalOrderOfBattleHeroItemVM heroVm)
        {
            return heroVm != null
                && !heroVm.IsMainHero
                && !IsCaptain(heroVm)
                && !IsOperatorHero(heroVm);
        }

        internal static string HeroIdOf(NavalOrderOfBattleHeroItemVM heroVm)
        {
            if (heroVm == null)
            {
                return null;
            }

            var troop = heroVm.AgentOrigin?.Troop as CharacterObject;
            return troop?.HeroObject?.StringId;
        }

        private static NavalBallistaFormationItemVM FindByKey(NavalOrderOfBattleVM screen, int key)
        {
            foreach (var formation in screen.AllFormations)
            {
                if (formation is NavalBallistaFormationItemVM ballistaFormation
                    && TryGetShipKey(ballistaFormation, out int candidateKey, out _)
                    && candidateKey == key)
                {
                    return ballistaFormation;
                }
            }

            return null;
        }

        private static void ValidateManualAssignments()
        {
            if (Screen == null)
            {
                return;
            }

            foreach (var key in ManualAssignments.Keys.ToArray())
            {
                if (!ManualAssignments.TryGetValue(key, out var assignment) || assignment == null)
                {
                    continue;
                }

                var formation = FindByKey(Screen, key);
                if (formation == null || !IsAssignableFormation(formation))
                {
                    ManualAssignments.Remove(key);
                    Log.Write("Dropped manual assignment: no selectable ballista formation for shipKey=" + key);
                    continue;
                }

                if (assignment.IsPlayer)
                {
                    continue;
                }

                if (assignment.HeroVm == null
                    || assignment.HeroVm.IsMainHero
                    || IsCaptain(assignment.HeroVm)
                    || !string.Equals(HeroIdOf(assignment.HeroVm), assignment.HeroId, StringComparison.Ordinal))
                {
                    ManualAssignments.Remove(key);
                    Log.Write("Dropped manual assignment: hero is no longer free for shipKey=" + key);
                }
            }
        }

        private static void ValidateAutoAssignments()
        {
            if (Screen == null)
            {
                return;
            }

            foreach (var key in AutoAssignments.Keys.ToArray())
            {
                if (!AutoAssignments.TryGetValue(key, out var assignment) || assignment == null)
                {
                    continue;
                }

                var formation = FindByKey(Screen, key);
                if (formation == null || !IsAssignableFormation(formation))
                {
                    AutoAssignments.Remove(key);
                    Log.Write("Dropped auto assignment: no selectable ballista formation for shipKey=" + key);
                    continue;
                }

                if (assignment.IsPlayer)
                {
                    AutoAssignments.Remove(key);
                    continue;
                }

                if (assignment.HeroVm == null
                    || assignment.HeroVm.IsMainHero
                    || IsCaptain(assignment.HeroVm)
                    || !string.Equals(HeroIdOf(assignment.HeroVm), assignment.HeroId, StringComparison.Ordinal))
                {
                    AutoAssignments.Remove(key);
                    Log.Write("Dropped auto assignment: hero is no longer free for shipKey=" + key);
                }
            }
        }

        private static bool IsCandidateAvailable(OperatorCandidate candidate)
        {
            if (candidate == null || candidate.IsPlayer || candidate.IsMainHero)
            {
                return false;
            }

            if (!HeroVmByHeroId.TryGetValue(candidate.HeroId, out var heroVm) || heroVm == null)
            {
                return false;
            }

            return IsFree(heroVm)
                && !IsCaptain(heroVm)
                && !IsOperatorHero(heroVm);
        }

        private static OperatorCandidate ToCandidate(NavalOrderOfBattleHeroItemVM heroVm)
        {
            var troop = heroVm?.AgentOrigin?.Troop as CharacterObject;
            var hero = troop?.HeroObject;
            if (hero == null)
            {
                return null;
            }

            string heroId = hero.StringId;
            if (string.IsNullOrEmpty(heroId))
            {
                return null;
            }

            var candidate = new OperatorCandidate
            {
                HeroId = heroId,
                Engineering = hero.GetSkillValue(DefaultSkills.Engineering),
                Mariner = hero.GetSkillValue(NavalSkills.Mariner),
                IsPlayer = false,
                IsMainHero = heroVm.IsMainHero
            };

            OriginsByHeroId[heroId] = heroVm.AgentOrigin;
            HeroVmByHeroId[heroId] = heroVm;
            return candidate;
        }

        private static void AssignAuto(OperatorSlot slot, OperatorCandidate candidate)
        {
            if (slot == null || candidate == null || slot.HasManual || slot.NoOperator)
            {
                return;
            }

            if (!OriginsByHeroId.TryGetValue(candidate.HeroId, out var origin) || origin == null)
            {
                return;
            }

            HeroVmByHeroId.TryGetValue(candidate.HeroId, out var heroVm);

            AutoAssignments[slot.ShipKey] = new OperatorAssignment
            {
                ShipKey = slot.ShipKey,
                Origin = origin,
                IsManual = false,
                HeroId = candidate.HeroId,
                HeroVm = heroVm
            };

            slot.AssignedHeroId = candidate.HeroId;
            slot.AssignedIsPlayer = false;
        }

        private static List<OperatorSlot> BuildSlots(NavalOrderOfBattleVM screen, bool includeCurrentAssignments)
        {
            var slots = new List<OperatorSlot>();

            foreach (var formation in screen.AllFormations)
            {
                if (!(formation is NavalBallistaFormationItemVM ballistaFormation) || !IsAssignableFormation(ballistaFormation))
                {
                    continue;
                }

                if (!TryGetShipKey(ballistaFormation, out int key, out _))
                {
                    continue;
                }

                var slot = new OperatorSlot
                {
                    ShipKey = key,
                    NoOperator = NoOperatorShips.Contains(key)
                };

                if (includeCurrentAssignments
                    && ManualAssignments.TryGetValue(key, out var assignment)
                    && assignment != null)
                {
                    slot.ManualIsPlayer = assignment.IsPlayer;
                    slot.ManualHeroId = assignment.IsPlayer ? null : assignment.HeroId;
                }

                var campaign = GetCampaignBehavior();
                slot.RememberedHeroId = campaign?.GetRememberedHero(key);

                slots.Add(slot);
            }

            return slots;
        }

        internal static List<OperatorCandidate> GetTopCandidates(int count)
        {
            if (Screen == null)
            {
                return new List<OperatorCandidate>();
            }

            return Candidates
                .Where(c => IsCandidateAvailable(c))
                .OrderByDescending(c => c.Score)
                .ThenByDescending(c => c.Engineering)
                .ThenByDescending(c => c.Mariner)
                .ThenBy(c => c.HeroId, StringComparer.Ordinal)
                .Take(count)
                .ToList();
        }

        private static bool IsCaptain(NavalOrderOfBattleHeroItemVM heroVm)
        {
            if (heroVm == null || Screen == null)
            {
                return false;
            }

            foreach (var formation in Screen.AllFormations)
            {
                if (formation != null && formation.Captain == heroVm)
                {
                    return true;
                }
            }

            return false;
        }

        private static bool IsOperatorHero(NavalOrderOfBattleHeroItemVM heroVm)
        {
            if (heroVm == null)
            {
                return false;
            }

            foreach (var assignment in ManualAssignments.Values)
            {
                if (assignment != null
                    && !assignment.IsPlayer
                    && assignment.Origin != null
                    && assignment.Origin == heroVm.AgentOrigin)
                {
                    return true;
                }
            }

            foreach (var assignment in AutoAssignments.Values)
            {
                if (assignment != null
                    && !assignment.IsPlayer
                    && assignment.Origin != null
                    && assignment.Origin == heroVm.AgentOrigin)
                {
                    return true;
                }
            }

            return false;
        }

        private static void ClearAutoAssignments()
        {
            AutoAssignments.Clear();
        }

        /// <summary>
        /// Rebuild the candidate list from every hero VM, not just the
        /// UnassignedHeroes pool. Vanilla removes disabled companions from that
        /// pool when the player is not the general; operators are still allowed
        /// for those heroes through the mod's custom badge.
        /// </summary>
        private static void RefreshCandidateList(NavalOrderOfBattleVM screen)
        {
            Candidates.Clear();
            OriginsByHeroId.Clear();
            HeroVmByHeroId.Clear();

            foreach (var heroVm in GetAllHeroes(screen))
            {
                if (heroVm == null
                    || heroVm.IsMainHero
                    || IsCaptain(heroVm)
                    || IsOperatorHero(heroVm))
                {
                    continue;
                }

                var candidate = ToCandidate(heroVm);
                if (candidate != null)
                {
                    Candidates.Add(candidate);
                }
            }
        }

        private static List<NavalOrderOfBattleHeroItemVM> GetAllHeroes(NavalOrderOfBattleVM screen)
        {
            if (screen == null)
            {
                return new List<NavalOrderOfBattleHeroItemVM>();
            }

            try
            {
                if (AllHeroesField != null)
                {
                    var value = AllHeroesField.GetValue(screen) as List<NavalOrderOfBattleHeroItemVM>;
                    if (value != null && value.Count > 0)
                    {
                        return value;
                    }
                }
            }
            catch (Exception ex)
            {
                Log.Write("All heroes reflection failed: " + ex.Message);
            }

            // Fallback keeps the feature usable, but disabled companions will not
            // be reachable when the player is not the general.
            return screen.UnassignedHeroes.ToList();
        }

        /// <summary>
        /// Temporarily clear IsDisabled for free candidates while selection mode is
        /// active, and put them in the pool if vanilla's non-general rule removed
        /// them. The original values are restored on cancel/assign.
        /// </summary>
        private static void EnsureCandidatesVisible(NavalOrderOfBattleVM screen)
        {
            foreach (var candidate in Candidates)
            {
                if (candidate == null || candidate.IsMainHero)
                {
                    continue;
                }

                if (!HeroVmByHeroId.TryGetValue(candidate.HeroId, out var heroVm) || heroVm == null)
                {
                    continue;
                }

                if (IsCaptain(heroVm) || IsOperatorHero(heroVm))
                {
                    continue;
                }

                bool wasDisabled = heroVm.IsDisabled;
                if (wasDisabled)
                {
                    if (!OriginalDisabled.ContainsKey(heroVm))
                    {
                        OriginalDisabled[heroVm] = true;
                    }

                    heroVm.IsDisabled = false;
                }

                if (!screen.UnassignedHeroes.Contains(heroVm))
                {
                    screen.UnassignedHeroes.Add(heroVm);
                    TemporarilyAddedHeroes.Add(heroVm);
                }
                else if (wasDisabled && !TemporarilyAddedHeroes.Contains(heroVm))
                {
                    // Already visible but disabled; the disabled value is tracked
                    // separately and restored on cancel, without removing it from
                    // the pool it already belonged to.
                    Log.Write("Candidate was already in pool and disabled; temporary visibility applied.");
                }
            }
        }

        private static void RestoreDisabledStateAndPool()
        {
            if (Screen != null && Screen.UnassignedHeroes != null)
            {
                foreach (var heroVm in TemporarilyAddedHeroes)
                {
                    if (heroVm != null)
                    {
                        if (Screen.UnassignedHeroes.Contains(heroVm))
                        {
                            Screen.UnassignedHeroes.Remove(heroVm);
                        }
                    }
                }
            }

            foreach (var pair in OriginalDisabled)
            {
                if (pair.Key != null)
                {
                    try
                    {
                        pair.Key.IsDisabled = pair.Value;
                    }
                    catch
                    {
                    }
                }
            }

            TemporarilyAddedHeroes.Clear();
            OriginalDisabled.Clear();
        }

        private static void RemoveOperatorHeroesFromPool(NavalOrderOfBattleVM screen)
        {
            if (screen == null || screen.UnassignedHeroes == null)
            {
                return;
            }

            foreach (var heroVm in screen.UnassignedHeroes.ToArray())
            {
                if (heroVm != null && IsOperatorHero(heroVm))
                {
                    screen.UnassignedHeroes.Remove(heroVm);
                }
            }
        }

        private static NavalBallistaOperatorCampaignBehavior GetCampaignBehavior()
        {
            try
            {
                return Campaign.Current?.GetCampaignBehavior<NavalBallistaOperatorCampaignBehavior>();
            }
            catch
            {
                return null;
            }
        }
    }
}
