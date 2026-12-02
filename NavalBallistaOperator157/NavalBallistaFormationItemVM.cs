using System;
using System.Collections.Generic;
using System.Linq;
using NavalDLC.ViewModelCollection.OrderOfBattle;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.CharacterDevelopment;
using TaleWorlds.Core;
using TaleWorlds.Core.ViewModelCollection.ImageIdentifiers;
using TaleWorlds.Core.ViewModelCollection.Information;
using TaleWorlds.Library;
using TaleWorlds.Localization;
using TaleWorlds.MountAndBlade;
using NavalDLC.Missions.Objects;
using NavalDLC.CharacterDevelopment;

namespace NavalBallistaOperator157
{
    /// <summary>
    /// Adds a ballista operator slot to a naval formation card. The subclass is
    /// instantiated by a Harmony transpiler in NavalOrderOfBattleVM.RefreshFormations.
    /// </summary>
    public class NavalBallistaFormationItemVM : NavalOrderOfBattleFormationItemVM
    {
        private bool _isAcceptingBallistaOperator;

        private readonly BasicTooltipViewModel _ballistaOperatorTooltip;

        private readonly HintViewModel _assignBallistaOperatorHint;

        public NavalBallistaFormationItemVM(
            Formation formation,
            Action<NavalOrderOfBattleFormationItemVM> onSelected,
            Action<NavalOrderOfBattleFormationItemVM> onClassChanged,
            Action<NavalOrderOfBattleFormationItemVM> onFilterToggled)
            : base(formation, onSelected, onClassChanged, onFilterToggled)
        {
            _ballistaOperatorTooltip = new BasicTooltipViewModel(() => BuildBallistaOperatorTooltip());
            _assignBallistaOperatorHint = new HintViewModel(new TextObject("Drop a free companion here"), null);
        }

        [DataSourceProperty]
        public bool HasBallista
        {
            get
            {
                return Ship != null
                    && Ship.MissionShip != null
                    && Ship.MissionShip.ShipSiegeWeapon != null;
            }
        }

        [DataSourceProperty]
        public bool HasBallistaOperator
        {
            get
            {
                return BallistaOperatorSelectionManager.HasAssignment(this, out _);
            }
        }

        [DataSourceProperty]
        public bool IsEmptyBallistaOperatorSlot
        {
            get
            {
                return HasBallista && !HasBallistaOperator;
            }
        }

        [DataSourceProperty]
        public bool IsAcceptingBallistaOperator
        {
            get
            {
                return _isAcceptingBallistaOperator;
            }
            set
            {
                if (value != _isAcceptingBallistaOperator)
                {
                    _isAcceptingBallistaOperator = value;
                    OnPropertyChangedWithValue(value, "IsAcceptingBallistaOperator");
                }
            }
        }

        [DataSourceProperty]
        public bool CanUsePlayerOperator
        {
            get
            {
                return HasBallista && Ship != null && Ship.IsFlagship;
            }
        }

        [DataSourceProperty]
        public bool ShowPlayerOperatorField
        {
            get
            {
                return IsAcceptingBallistaOperator && CanUsePlayerOperator;
            }
        }

        [DataSourceProperty]
        public bool IsPlayerBallistaOperator
        {
            get
            {
                return BallistaOperatorSelectionManager.HasAssignment(this, out var assignment)
                    && assignment != null
                    && assignment.IsPlayer;
            }
        }

        [DataSourceProperty]
        public bool IsCompanionBallistaOperator
        {
            get
            {
                return HasBallistaOperator && !IsPlayerBallistaOperator;
            }
        }

        [DataSourceProperty]
        public CharacterImageIdentifierVM BallistaOperatorImageIdentifier
        {
            get
            {
                if (BallistaOperatorSelectionManager.HasAssignment(this, out var assignment)
                    && assignment != null
                    && !assignment.IsPlayer
                    && assignment.HeroVm != null)
                {
                    return assignment.HeroVm.ImageIdentifier;
                }

                return null;
            }
        }

        [DataSourceProperty]
        public string BallistaOperatorLabel
        {
            get
            {
                if (!BallistaOperatorSelectionManager.HasAssignment(this, out var assignment)
                    || assignment == null)
                {
                    return string.Empty;
                }

                if (assignment.IsPlayer)
                {
                    return "You";
                }

                var troop = assignment.HeroVm?.AgentOrigin?.Troop;
                return troop?.Name?.ToString() ?? string.Empty;
            }
        }

        [DataSourceProperty]
        public BasicTooltipViewModel BallistaOperatorTooltip
        {
            get
            {
                return _ballistaOperatorTooltip;
            }
        }

        [DataSourceProperty]
        public HintViewModel AssignBallistaOperatorHint
        {
            get
            {
                return _assignBallistaOperatorHint;
            }
        }

        [DataSourceProperty]
        public string PlayerOperatorLabel => "Player";

        [DataSourceProperty]
        public string CancelOperatorLabel => "X";

        [DataSourceProperty]
        public bool IsBallistaOperatorBadgeVisible => BallistaOperatorSelectionManager.IsAssignableFormation(this);

        [DataSourceProperty]
        public bool IsBallistaOperatorBadgeEnabled => HasBallista && (HasBallistaOperator || IsAcceptingBallistaOperator);

        [DataSourceProperty]
        public bool IsBallistaOperatorBadgeInteractionEnabled
        {
            get
            {
                return BallistaOperatorSelectionManager.IsAssignableFormation(this);
            }
        }

        public override void RefreshValues()
        {
            base.RefreshValues();
            RefreshBallistaState();
        }

        public void ExecuteBallistaOperatorBadgeClick()
        {
            try
            {
                if (!BallistaOperatorSelectionManager.IsAssignableFormation(this))
                {
                    return;
                }

                if (BallistaOperatorSelectionManager.IsSelecting)
                {
                    BallistaOperatorSelectionManager.CancelSelection();
                    return;
                }

                BallistaOperatorSelectionManager.BeginSelection(this);
            }
            catch (Exception ex)
            {
                Log.Write("ExecuteBallistaOperatorBadgeClick failed: " + ex.Message);
            }
        }

        public void ExecuteBeginBallistaOperatorSelection()
        {
            try
            {
                BallistaOperatorSelectionManager.BeginSelection(this);
            }
            catch (Exception ex)
            {
                Log.Write("ExecuteBeginBallistaOperatorSelection failed: " + ex.Message);
            }
        }

        public void ExecuteAcceptBallistaOperator()
        {
            try
            {
                BallistaOperatorSelectionManager.AssignDraggedOrSelected(this);
            }
            catch (Exception ex)
            {
                Log.Write("ExecuteAcceptBallistaOperator failed: " + ex.Message);
            }
        }

        public void ExecuteAcceptPlayerOperator()
        {
            try
            {
                BallistaOperatorSelectionManager.AssignPlayer(this);
            }
            catch (Exception ex)
            {
                Log.Write("ExecuteAcceptPlayerOperator failed: " + ex.Message);
            }
        }

        public void ExecuteClearBallistaOperator()
        {
            try
            {
                BallistaOperatorSelectionManager.ClearAndBegin(this);
            }
            catch (Exception ex)
            {
                Log.Write("ExecuteClearBallistaOperator failed: " + ex.Message);
            }
        }

        public void ExecuteCancelBallistaOperatorSelection()
        {
            try
            {
                BallistaOperatorSelectionManager.CancelSelection();
            }
            catch (Exception ex)
            {
                Log.Write("ExecuteCancelBallistaOperatorSelection failed: " + ex.Message);
            }
        }

        internal void SetAcceptingBallistaOperator(bool value)
        {
            IsAcceptingBallistaOperator = value;
        }

        internal void RefreshBallistaState()
        {
            OnPropertyChangedWithValue(HasBallista, "HasBallista");
            OnPropertyChangedWithValue(HasBallistaOperator, "HasBallistaOperator");
            OnPropertyChangedWithValue(IsEmptyBallistaOperatorSlot, "IsEmptyBallistaOperatorSlot");
            OnPropertyChangedWithValue(IsAcceptingBallistaOperator, "IsAcceptingBallistaOperator");
            OnPropertyChangedWithValue(CanUsePlayerOperator, "CanUsePlayerOperator");
            OnPropertyChangedWithValue(ShowPlayerOperatorField, "ShowPlayerOperatorField");
            OnPropertyChangedWithValue(IsPlayerBallistaOperator, "IsPlayerBallistaOperator");
            OnPropertyChangedWithValue(IsCompanionBallistaOperator, "IsCompanionBallistaOperator");
            OnPropertyChangedWithValue(BallistaOperatorImageIdentifier, "BallistaOperatorImageIdentifier");
            OnPropertyChangedWithValue(BallistaOperatorLabel, "BallistaOperatorLabel");
            OnPropertyChangedWithValue(IsBallistaOperatorBadgeVisible, "IsBallistaOperatorBadgeVisible");
            OnPropertyChangedWithValue(IsBallistaOperatorBadgeEnabled, "IsBallistaOperatorBadgeEnabled");
            OnPropertyChangedWithValue(IsBallistaOperatorBadgeInteractionEnabled, "IsBallistaOperatorBadgeInteractionEnabled");
            OnPropertyChangedWithValue(AssignBallistaOperatorHint, "AssignBallistaOperatorHint");
            OnPropertyChangedWithValue(BallistaOperatorTooltip, "BallistaOperatorTooltip");
            OnPropertyChangedWithValue(PlayerOperatorLabel, "PlayerOperatorLabel");
            OnPropertyChangedWithValue(CancelOperatorLabel, "CancelOperatorLabel");
        }

        private List<TooltipProperty> BuildBallistaOperatorTooltip()
        {
            var list = new List<TooltipProperty>();

            list.Add(new TooltipProperty("Ballista Operator", string.Empty, 0, false, TooltipProperty.TooltipPropertyFlags.None, null));

            if (!HasBallista)
            {
                list.Add(new TooltipProperty("No ballista", "This ship has no ballista.", 0, false, TooltipProperty.TooltipPropertyFlags.None, null));
                return list;
            }

            if (BallistaOperatorSelectionManager.HasAssignment(this, out var assignment) && assignment != null)
            {
                if (assignment.IsPlayer)
                {
                    list.Add(new TooltipProperty("Operator", "You", 0, false, TooltipProperty.TooltipPropertyFlags.None, null));
                    AddSkillRows(list, Hero.MainHero);
                }
                else
                {
                    var heroVm = assignment.HeroVm;
                    var troop = heroVm?.AgentOrigin?.Troop as CharacterObject;
                    list.Add(new TooltipProperty("Operator", troop?.Name?.ToString() ?? "Unknown", 0, false, TooltipProperty.TooltipPropertyFlags.None, null));
                    AddSkillRows(list, troop?.HeroObject);
                }
            }
            else if (BallistaOperatorSelectionManager.IsNoOperatorShip(this))
            {
                list.Add(new TooltipProperty("Operator", "No operator for this battle", 0, false, TooltipProperty.TooltipPropertyFlags.None, null));
                list.Add(new TooltipProperty("Vanilla crew", "The slot was explicitly cleared, so the vanilla crew mans the ballista.", 0, false, TooltipProperty.TooltipPropertyFlags.None, null));
            }
            else
            {
                list.Add(new TooltipProperty("Operator", "No operator assigned", 0, false, TooltipProperty.TooltipPropertyFlags.None, null));
                list.Add(new TooltipProperty("Vanilla crew", "The vanilla crew mans the ballista if no operator is selected.", 0, false, TooltipProperty.TooltipPropertyFlags.None, null));

                var top = BallistaOperatorSelectionManager.GetTopCandidates(3);
                if (top.Count > 0)
                {
                    list.Add(new TooltipProperty("Training candidates", "Engineering + Mariner", 0, false, TooltipProperty.TooltipPropertyFlags.None, null));

                    foreach (var candidate in top)
                    {
                        list.Add(new TooltipProperty(
                            candidate.HeroId,
                            "Engineering " + candidate.Engineering + ", Mariner " + candidate.Mariner + ", total " + candidate.Score,
                            0,
                            false,
                            TooltipProperty.TooltipPropertyFlags.None,
                            null));
                    }
                }
            }

            list.Add(new TooltipProperty("Selection", "Click or drag a free companion onto this badge.", 0, false, TooltipProperty.TooltipPropertyFlags.None, null));
            list.Add(new TooltipProperty("No operator", "Clearing the badge and cancelling leaves the slot empty for this battle.", 0, false, TooltipProperty.TooltipPropertyFlags.None, null));

            return list;
        }

        private static void AddSkillRows(List<TooltipProperty> list, Hero hero)
        {
            if (hero == null)
            {
                return;
            }

            try
            {
                list.Add(new TooltipProperty("Engineering", hero.GetSkillValue(DefaultSkills.Engineering).ToString(), 0, false, TooltipProperty.TooltipPropertyFlags.None, null));
                list.Add(new TooltipProperty("Mariner", hero.GetSkillValue(NavalSkills.Mariner).ToString(), 0, false, TooltipProperty.TooltipPropertyFlags.None, null));
            }
            catch
            {
            }
        }
    }
}
