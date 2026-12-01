using System;
using System.Collections.Generic;
using System.Linq;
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

        private static readonly Dictionary<int, OperatorAssignment> Assignments =
            new Dictionary<int, OperatorAssignment>();

        private static readonly HashSet<int> NoOperatorShips = new HashSet<int>();

        private static readonly List<OperatorCandidate> Candidates = new List<OperatorCandidate>();

        private static readonly Dictionary<string, IAgentOriginBase> OriginsByHeroId =
            new Dictionary<string, IAgentOriginBase>();

        private static readonly Dictionary<string, NavalOrderOfBattleHeroItemVM> HeroVmByHeroId =
            new Dictionary<string, NavalOrderOfBattleHeroItemVM>();

        private static readonly Dictionary<NavalOrderOfBattleHeroItemVM, bool> OriginalSelection =
            new Dictionary<NavalOrderOfBattleHeroItemVM, bool>();

        private static bool ResolvedOnce;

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
            if (Screen == null || formation == null || !HasBallista(formation))
            {
                return;
            }

            CancelSelection();
            ActiveFormation = formation;
            DraggedHero = null;

            Screen.ExecuteClearHeroAndShipSelection();
            IsSelecting = true;
            HighlightFreeCandidates();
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

            if (!HasBallista(formation) || !IsFree(heroVm) || IsCaptain(heroVm) || IsOperatorHero(heroVm))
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

            Assignments[key] = new OperatorAssignment
            {
                ShipKey = key,
                Origin = heroVm.AgentOrigin,
                IsManual = true,
                HeroId = heroId,
                HeroVm = heroVm
            };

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
            if (Screen == null || formation == null || !HasBallista(formation) || !formation.CanUsePlayerOperator)
            {
                return false;
            }

            if (!TryGetShipKey(formation, out int key, out _))
            {
                Log.Write("AssignPlayer: formation has no stable ship key.");
                return false;
            }

            Assignments[key] = new OperatorAssignment
            {
                ShipKey = key,
                IsPlayer = true,
                IsManual = true
            };

            NoOperatorShips.Remove(key);
            CancelSelection();
            ApplyOperatorState(Screen);

            Log.Write("Manual player operator assigned: shipKey=" + key);
            return true;
        }

        internal static void ClearAndBegin(NavalBallistaFormationItemVM formation)
        {
            if (Screen == null || formation == null || !HasBallista(formation))
            {
                return;
            }

            if (TryGetShipKey(formation, out int key, out _))
            {
                Assignments.Remove(key);
                NoOperatorShips.Add(key);
            }

            BeginSelection(formation);
        }

        internal static void ClearAssignment(NavalBallistaFormationItemVM formation)
        {
            if (Screen == null || formation == null || !HasBallista(formation))
            {
                return;
            }

            if (TryGetShipKey(formation, out int key, out _))
            {
                Assignments.Remove(key);
                NoOperatorShips.Add(key);
            }

            ApplyOperatorState(Screen);
        }

        internal static void ResolveAutoSelection(NavalOrderOfBattleVM screen)
        {
            BeginScreen(screen);
            if (screen == null || screen.AllFormations.Count == 0)
            {
                return;
            }

            if (ResolvedOnce)
            {
                ApplyOperatorState(screen);
                return;
            }

            ResolvedOnce = true;
            Candidates.Clear();
            OriginsByHeroId.Clear();
            HeroVmByHeroId.Clear();

            var captainHeroVms = new HashSet<NavalOrderOfBattleHeroItemVM>();
            foreach (var formation in screen.AllFormations)
            {
                if (formation != null && formation.Captain != null)
                {
                    captainHeroVms.Add(formation.Captain);
                }
            }

            foreach (var heroVm in screen.UnassignedHeroes)
            {
                if (heroVm == null || heroVm.IsDisabled || heroVm.IsMainHero || captainHeroVms.Contains(heroVm))
                {
                    continue;
                }

                var candidate = ToCandidate(heroVm);
                if (candidate != null)
                {
                    Candidates.Add(candidate);
                }
            }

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
            if (Screen == null)
            {
                return;
            }

            ValidateAssignments();

            var slots = BuildSlots(Screen, includeCurrentAssignments: true);
            var freeCandidates = Candidates.Where(c => IsCandidateAvailable(c)).ToList();

            BallistaOperatorResolver.Resolve(
                slots,
                freeCandidates,
                key => GetCampaignBehavior()?.GetRememberedHero(key),
                AssignAuto);

            ApplyOperatorState(Screen);
        }

        internal static void ApplyOperatorState(NavalOrderOfBattleVM screen)
        {
            if (screen == null || screen.AllFormations.Count == 0)
            {
                return;
            }

            Screen = screen;

            ValidateAssignments();

            // Assigned operators must not be selectable as captains.
            foreach (var heroVm in screen.UnassignedHeroes.ToArray())
            {
                if (heroVm != null && IsOperatorHero(heroVm))
                {
                    screen.UnassignedHeroes.Remove(heroVm);
                }
            }

            // Free companions that were temporarily out of the pool return.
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

                if (IsOperatorHero(heroVm) || IsCaptain(heroVm))
                {
                    continue;
                }

                if (heroVm.GetCanBeUnassignedOrMoved() && !screen.UnassignedHeroes.Contains(heroVm))
                {
                    screen.UnassignedHeroes.Add(heroVm);
                }
            }

            foreach (var formation in screen.AllFormations)
            {
                if (formation is NavalBallistaFormationItemVM ballistaFormation)
                {
                    ballistaFormation.SetAcceptingBallistaOperator(IsSelecting && ActiveFormation == ballistaFormation);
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

            foreach (var heroVm in Screen.UnassignedHeroes)
            {
                if (heroVm == null || !IsFree(heroVm) || IsCaptain(heroVm) || IsOperatorHero(heroVm))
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

        internal static void HighlightFreeCandidates()
        {
            OriginalSelection.Clear();
            ApplyHighlights();
        }

        internal static void CancelOnEscapeIfActive()
        {
            if (!IsSelecting)
            {
                return;
            }

            try
            {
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
            Assignments.Clear();
            NoOperatorShips.Clear();
            Candidates.Clear();
            OriginsByHeroId.Clear();
            HeroVmByHeroId.Clear();
            OriginalSelection.Clear();
            IsSelecting = false;
            ActiveFormation = null;
            DraggedHero = null;
            Screen = null;
            ResolvedOnce = false;
        }

        internal static bool HasAssignment(NavalBallistaFormationItemVM formation, out OperatorAssignment assignment)
        {
            assignment = null;
            if (formation == null || !TryGetShipKey(formation, out int key, out _))
            {
                return false;
            }

            return Assignments.TryGetValue(key, out assignment) && assignment != null;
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

        internal static bool CanAssignHero(NavalOrderOfBattleHeroItemVM heroVm)
        {
            return heroVm != null
                && IsFree(heroVm)
                && !IsCaptain(heroVm)
                && !IsOperatorHero(heroVm);
        }

        internal static List<OperatorAssignment> GetAssignmentsSnapshot()
        {
            return Assignments.Values
                .Where(a => a != null)
                .ToList();
        }

        internal static bool IsFree(NavalOrderOfBattleHeroItemVM heroVm)
        {
            return heroVm != null
                && !heroVm.IsDisabled
                && !heroVm.IsMainHero
                && heroVm.GetCanBeUnassignedOrMoved();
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

        private static void ValidateAssignments()
        {
            if (Screen == null)
            {
                return;
            }

            foreach (var key in Assignments.Keys.ToArray())
            {
                if (!Assignments.TryGetValue(key, out var assignment) || assignment == null)
                {
                    continue;
                }

                var formation = FindByKey(Screen, key);
                if (formation == null || !HasBallista(formation))
                {
                    Assignments.Remove(key);
                    Log.Write("Dropped assignment: no ballista formation for shipKey=" + key);
                    continue;
                }

                if (assignment.IsPlayer)
                {
                    continue;
                }

                if (assignment.HeroVm == null || !IsFree(assignment.HeroVm) || IsCaptain(assignment.HeroVm))
                {
                    Assignments.Remove(key);
                    Log.Write("Dropped assignment: hero is no longer free for shipKey=" + key);
                }
            }
        }

        private static bool IsCandidateAvailable(OperatorCandidate candidate)
        {
            if (candidate == null || candidate.IsPlayer)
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

            Assignments[slot.ShipKey] = new OperatorAssignment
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
                if (!(formation is NavalBallistaFormationItemVM ballistaFormation) || !HasBallista(ballistaFormation))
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

                if (includeCurrentAssignments && Assignments.TryGetValue(key, out var assignment) && assignment != null)
                {
                    slot.ManualIsPlayer = assignment.IsPlayer;
                    slot.ManualHeroId = assignment.IsPlayer ? null : assignment.HeroId;
                    slot.AssignedIsPlayer = assignment.IsPlayer;
                    slot.AssignedHeroId = assignment.IsPlayer ? null : assignment.HeroId;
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

            foreach (var assignment in Assignments.Values)
            {
                if (!assignment.IsPlayer && assignment.Origin != null && assignment.Origin == heroVm.AgentOrigin)
                {
                    return true;
                }
            }

            return false;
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
