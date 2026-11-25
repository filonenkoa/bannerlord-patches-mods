using System;
using System.Collections.Generic;
using System.Reflection;
using SandBox.GauntletUI;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.CharacterDevelopment;
using TaleWorlds.CampaignSystem.ViewModelCollection.CharacterDeveloper;
using TaleWorlds.Core;
using TaleWorlds.InputSystem;
using TaleWorlds.Library;
using TaleWorlds.MountAndBlade;
using TaleWorlds.ScreenSystem;
using CampaignAttributes = TaleWorlds.CampaignSystem.Extensions.Attributes;
using CampaignSkills = TaleWorlds.CampaignSystem.Extensions.Skills;

namespace CompanionRespec157
{
    /// <summary>
    /// Companion Respec and Skill Customizer for Bannerlord 1.5.7.
    ///
    /// Hotkeys (character developer screen, any hero selected):
    ///   Ctrl + R  - perk respec only: clears learned perks; skill levels, XP, attributes and focus are preserved
    ///   Ctrl + T  - perks, attributes and focus are reset together; skill levels and XP are preserved
    ///   Shift + Numpad 8 / 2 / 5 / 3 (without Ctrl) - adjust the inspected skill by +25 / -25 / +100 / -100
    ///
    /// Hotkey (inside a battle):
    ///   Ctrl + Numpad *  - sets every enemy soldier's health to 1, so one hit finishes them off
    ///
    /// Both respec hotkeys ask for confirmation first, for the main hero and companions alike.
    /// </summary>
    public class SubModule : MBSubModuleBase
    {
        private const int BaseAttributeValue = 2;
        private const int BaseAttributePool = 18; // Original mod's level-1 customizer baseline (12 base + 6 free).
        private const int BaseFocusPoints = 5;
        private const int LevelsPerAttributePoint = 4;
        private const int FocusPointsPerLevel = 1;
        private const int MaxSkillLevel = 300;

        protected override void OnSubModuleLoad()
        {
            base.OnSubModuleLoad();
            Debug.Print("[CompanionRespec157] Loaded (Ctrl+R perk respec, Ctrl+T perks/attributes/focus respec, Ctrl+Numpad* enemies at 1 health, confirmation dialogs, main hero supported).");
        }

        protected override void OnApplicationTick(float dt)
        {
            base.OnApplicationTick(dt);

            bool controlDown = Input.IsKeyDown(InputKey.LeftControl) || Input.IsKeyDown(InputKey.RightControl);
            bool shiftDown = Input.IsKeyDown(InputKey.LeftShift) || Input.IsKeyDown(InputKey.RightShift);

            // Battle helper, handled before the character screen check because it works in a mission.
            // Ctrl + * means the numpad multiply key; it has no other binding in the game.
            if (controlDown && Input.IsKeyPressed(InputKey.NumpadMultiply) && Mission.Current != null)
            {
                SetEnemyAgentsToOneHealth();
                return;
            }

            GauntletCharacterDeveloperScreen screen = ScreenManager.TopScreen as GauntletCharacterDeveloperScreen;
            if (screen == null)
            {
                return;
            }

            if (controlDown && Input.IsKeyPressed(InputKey.R))
            {
                RequestPerkRespec(screen);
            }
            else if (controlDown && Input.IsKeyPressed(InputKey.T))
            {
                RequestAttributeAndFocusRespec(screen);
            }

            // Named InputKey values are important: the numeric values from the 1.4.8 build
            // no longer point at the numpad keys in 1.5.7.
            if (shiftDown && !controlDown && Input.IsKeyPressed(InputKey.Numpad8))
            {
                AdjustCurrentSkill(screen, 25);
            }
            else if (shiftDown && !controlDown && Input.IsKeyPressed(InputKey.Numpad2))
            {
                AdjustCurrentSkill(screen, -25);
            }
            else if (shiftDown && !controlDown && Input.IsKeyPressed(InputKey.Numpad5))
            {
                AdjustCurrentSkill(screen, 100);
            }
            else if (shiftDown && !controlDown && Input.IsKeyPressed(InputKey.Numpad3))
            {
                AdjustCurrentSkill(screen, -100);
            }
        }

        /// <summary>
        /// Ctrl+R: clears learned perks only. Skill levels and skill XP are untouched,
        /// and attributes/focus keep their current values (minus the permanent bonuses
        /// that the cleared perks had granted, which ClearPerks reverts by itself).
        /// Works for companions and for the main hero.
        /// </summary>
        public static void ExecutePerkRespec(GauntletCharacterDeveloperScreen devScreen)
        {
            CharacterDeveloperVM dataSource;
            CharacterDeveloperHeroItemVM currentCharacter;
            Hero hero;
            HeroDeveloper heroDeveloper;

            if (!TryGetCurrentHero(devScreen, out dataSource, out currentCharacter, out hero, out heroDeveloper))
            {
                return;
            }

            PerformPerkRespec(hero, heroDeveloper, currentCharacter, dataSource);
        }

        /// <summary>
        /// Ctrl+T: clears perks together with attributes and focus points, then grants the
        /// respec point pools. Skill levels and skill XP are deliberately left untouched.
        /// Works for companions and for the main hero.
        /// </summary>
        public static void ExecuteAttributeAndFocusRespec(GauntletCharacterDeveloperScreen devScreen)
        {
            CharacterDeveloperVM dataSource;
            CharacterDeveloperHeroItemVM currentCharacter;
            Hero hero;
            HeroDeveloper heroDeveloper;

            if (!TryGetCurrentHero(devScreen, out dataSource, out currentCharacter, out hero, out heroDeveloper))
            {
                return;
            }

            PerformAttributeAndFocusRespec(hero, heroDeveloper, currentCharacter, dataSource);
        }

        /// <summary>
        /// Shows a confirmation dialog before clearing perks, for every hero (main hero included).
        /// </summary>
        private static void RequestPerkRespec(GauntletCharacterDeveloperScreen devScreen)
        {
            CharacterDeveloperVM dataSource;
            CharacterDeveloperHeroItemVM currentCharacter;
            Hero hero;
            HeroDeveloper heroDeveloper;

            if (!TryGetCurrentHero(devScreen, out dataSource, out currentCharacter, out hero, out heroDeveloper))
            {
                return;
            }

            if (InformationManager.IsAnyInquiryActive())
            {
                return;
            }

            InquiryData inquiry = new InquiryData(
                "Perk Respec",
                string.Format(
                    "Reset all learned perks for {0} (Lv. {1})?\n\nSkill levels and skill XP are preserved. Attributes and focus points keep their current values, except the permanent bonuses that the cleared perks had granted.",
                    hero.Name,
                    Math.Max(1, hero.Level)),
                true,
                true,
                "Respec",
                "Cancel",
                delegate { PerformPerkRespec(hero, heroDeveloper, currentCharacter, dataSource); },
                null);

            InformationManager.ShowInquiry(inquiry, true);
        }

        /// <summary>
        /// Shows a confirmation dialog before resetting perks, attributes and focus, for every hero.
        /// </summary>
        private static void RequestAttributeAndFocusRespec(GauntletCharacterDeveloperScreen devScreen)
        {
            CharacterDeveloperVM dataSource;
            CharacterDeveloperHeroItemVM currentCharacter;
            Hero hero;
            HeroDeveloper heroDeveloper;

            if (!TryGetCurrentHero(devScreen, out dataSource, out currentCharacter, out hero, out heroDeveloper))
            {
                return;
            }

            if (InformationManager.IsAnyInquiryActive())
            {
                return;
            }

            int level = Math.Max(1, hero.Level);

            InquiryData inquiry = new InquiryData(
                "Full Respec",
                string.Format(
                    "Reset perks, attributes and focus points for {0} (Lv. {1})?\n\nAttributes will be set to {2} and the respec point pools will be granted. Skill levels and skill XP are preserved.",
                    hero.Name,
                    level,
                    BaseAttributeValue),
                true,
                true,
                "Respec",
                "Cancel",
                delegate { PerformAttributeAndFocusRespec(hero, heroDeveloper, currentCharacter, dataSource); },
                null);

            InformationManager.ShowInquiry(inquiry, true);
        }

        private static void PerformPerkRespec(
            Hero hero,
            HeroDeveloper heroDeveloper,
            CharacterDeveloperHeroItemVM currentCharacter,
            CharacterDeveloperVM dataSource)
        {
            try
            {
                int level = Math.Max(1, hero.Level);

                // Hero.ClearPerks -> PerkHelper.ClearPerksForSkill also removes the permanent
                // attribute/focus bonuses those perks granted (the same reversal the vanilla
                // arena perk reset does), so re-picking perks cannot stack the bonuses twice.
                hero.ClearPerks();
                hero.UpdatePowerModifier();

                int unspentAttributePoints = heroDeveloper.UnspentAttributePoints;
                int unspentFocusPoints = heroDeveloper.UnspentFocusPoints;

                RefreshCharacterUI(currentCharacter, dataSource, unspentAttributePoints, unspentFocusPoints);

                InformationManager.DisplayMessage(new InformationMessage(
                    string.Format(
                        "[CompanionRespec157] {0} (Lv. {1}): perks reset. Skill levels, XP, attributes and focus preserved.",
                        hero.Name,
                        level),
                    Colors.Green));
            }
            catch (Exception ex)
            {
                InformationManager.DisplayMessage(new InformationMessage(
                    "[CompanionRespec157] Perk respec error: " + ex.Message,
                    Colors.Red));
            }
        }

        private static void PerformAttributeAndFocusRespec(
            Hero hero,
            HeroDeveloper heroDeveloper,
            CharacterDeveloperHeroItemVM currentCharacter,
            CharacterDeveloperVM dataSource)
        {
            try
            {
                int level = Math.Max(1, hero.Level);
                int unspentAttributePoints = CalculateUnspentAttributePoints(level);
                int unspentFocusPoints = CalculateUnspentFocusPoints(level);

                // Perks are cleared now, so their permanent attribute/focus bonuses are
                // reverted as well. Skills are never touched: no SetInitialSkillLevel here.
                hero.ClearPerks();
                hero.ClearAttributes();

                foreach (CharacterAttribute attribute in CampaignAttributes.All)
                {
                    if (attribute != null)
                    {
                        heroDeveloper.AddAttribute(attribute, BaseAttributeValue, false);
                    }
                }

                foreach (SkillObject skill in CampaignSkills.All)
                {
                    if (skill == null)
                    {
                        continue;
                    }

                    int focus = heroDeveloper.GetFocus(skill);
                    if (focus > 0)
                    {
                        heroDeveloper.RemoveFocus(skill, focus);
                    }
                }

                // Perks were just cleared, so there are no permanent perk bonuses to re-apply.
                hero.UpdatePowerModifier();

                heroDeveloper.UnspentAttributePoints = unspentAttributePoints;
                heroDeveloper.UnspentFocusPoints = unspentFocusPoints;

                RefreshCharacterUI(currentCharacter, dataSource, unspentAttributePoints, unspentFocusPoints);

                InformationManager.DisplayMessage(new InformationMessage(
                    string.Format(
                        "[CompanionRespec157] {0} (Lv. {1}): perks, attributes and focus reset. Skill levels and XP preserved. Granted {2} attribute points and {3} focus points.",
                        hero.Name,
                        level,
                        unspentAttributePoints,
                        unspentFocusPoints),
                    Colors.Green));
            }
            catch (Exception ex)
            {
                InformationManager.DisplayMessage(new InformationMessage(
                    "[CompanionRespec157] Attribute/focus respec error: " + ex.Message,
                    Colors.Red));
            }
        }

        /// <summary>
        /// Shift + numpad skill adjustment, preserving the original mod's behavior.
        /// </summary>
        public static void AdjustCurrentSkill(GauntletCharacterDeveloperScreen devScreen, int amount)
        {
            try
            {
                CharacterDeveloperVM dataSource;
                CharacterDeveloperHeroItemVM currentCharacter;
                Hero hero;
                HeroDeveloper heroDeveloper;

                if (!TryGetCurrentHero(devScreen, out dataSource, out currentCharacter, out hero, out heroDeveloper))
                {
                    return;
                }

                SkillVM currentSkill = currentCharacter.CurrentSkill;
                if (currentSkill == null || currentSkill.Skill == null)
                {
                    return;
                }

                SkillObject skill = currentSkill.Skill;
                int oldValue = hero.GetSkillValue(skill);
                int newValue = oldValue + amount;

                if (newValue < 0)
                {
                    newValue = 0;
                }
                else if (newValue > MaxSkillLevel)
                {
                    newValue = MaxSkillLevel;
                }

                if (newValue == oldValue)
                {
                    return;
                }

                int currentFocusLevel = currentSkill.CurrentFocusLevel;

                hero.SetSkillValue(skill, newValue);
                heroDeveloper.SetInitialSkillLevel(skill, newValue);

                currentSkill.Level = newValue;
                currentSkill.InitializeValues();
                currentSkill.CurrentFocusLevel = currentFocusLevel;
                currentSkill.RefreshWithCurrentValues();

                currentCharacter.SetCurrentSkill(currentSkill);
                currentSkill.ExecuteInspect();

                MethodInfo refreshPerksMethod = typeof(CharacterDeveloperHeroItemVM).GetMethod(
                    "RefreshPerksOfSkill",
                    BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);

                if (refreshPerksMethod != null)
                {
                    refreshPerksMethod.Invoke(currentCharacter, new object[] { skill });
                }

                currentCharacter.RefreshCharacterValues();

                string sign = amount > 0 ? "+" : string.Empty;
                InformationManager.DisplayMessage(new InformationMessage(
                    string.Format(
                        "[CompanionRespec157] {0}: {1} -> {2} ({3}{4})",
                        skill.Name,
                        oldValue,
                        newValue,
                        sign,
                        amount),
                    Colors.Green));
            }
            catch (Exception ex)
            {
                InformationManager.DisplayMessage(new InformationMessage(
                    "[CompanionRespec157] Skill adjustment error: " + ex.Message,
                    Colors.Red));
            }
        }

        /// <summary>
        /// Ctrl + Numpad *: sets the health of every enemy in the current battle to 1, so one hit finishes them
        /// off. The player, allied troops, mounts and already dying agents are left untouched, and
        /// nobody is healed: agents at or below 1 health are skipped.
        /// </summary>
        public static void SetEnemyAgentsToOneHealth()
        {
            try
            {
                Mission mission = Mission.Current;
                if (mission == null || mission.MissionEnded || mission.IsMissionEnding)
                {
                    return;
                }

                Team playerTeam = mission.PlayerTeam;
                Team enemyTeam = mission.PlayerEnemyTeam;
                Agent mainAgent = mission.MainAgent;

                List<Agent> targets = new List<Agent>();

                foreach (Agent agent in mission.AllAgents)
                {
                    if (agent == null || agent == mainAgent || agent.IsMount)
                    {
                        continue;
                    }

                    Team team = agent.Team;
                    if (team == null)
                    {
                        continue;
                    }

                    if (enemyTeam != null)
                    {
                        if (team != enemyTeam)
                        {
                            continue;
                        }
                    }
                    else if (team == playerTeam)
                    {
                        continue;
                    }

                    if (agent.Health > 1f)
                    {
                        targets.Add(agent);
                    }
                }

                foreach (Agent agent in targets)
                {
                    agent.Health = 1f;
                }

                InformationManager.DisplayMessage(new InformationMessage(
                    string.Format(
                        "[CompanionRespec157] {0} enemies set to 1 health. One hit kills them now.",
                        targets.Count),
                    targets.Count > 0 ? Colors.Green : Colors.Yellow));
            }
            catch (Exception ex)
            {
                InformationManager.DisplayMessage(new InformationMessage(
                    "[CompanionRespec157] Enemy health error: " + ex.Message,
                    Colors.Red));
            }
        }

        private static bool TryGetCurrentHero(
            GauntletCharacterDeveloperScreen devScreen,
            out CharacterDeveloperVM dataSource,
            out CharacterDeveloperHeroItemVM currentCharacter,
            out Hero hero,
            out HeroDeveloper heroDeveloper)
        {
            dataSource = null;
            currentCharacter = null;
            hero = null;
            heroDeveloper = null;

            try
            {
                FieldInfo dataSourceField = typeof(GauntletCharacterDeveloperScreen).GetField(
                    "_dataSource",
                    BindingFlags.Instance | BindingFlags.NonPublic);

                if (dataSourceField == null)
                {
                    return false;
                }

                dataSource = dataSourceField.GetValue(devScreen) as CharacterDeveloperVM;
                if (dataSource == null || dataSource.CurrentCharacter == null)
                {
                    return false;
                }

                currentCharacter = dataSource.CurrentCharacter;
                hero = currentCharacter.Hero;
                if (hero == null)
                {
                    return false;
                }

                heroDeveloper = hero.HeroDeveloper;
                return heroDeveloper != null;
            }
            catch (Exception ex)
            {
                InformationManager.DisplayMessage(new InformationMessage(
                    "[CompanionRespec157] Error: " + ex.Message,
                    Colors.Red));
                return false;
            }
        }

        private static int CalculateUnspentAttributePoints(int level)
        {
            int attributeCount = 0;
            foreach (CharacterAttribute attribute in CampaignAttributes.All)
            {
                if (attribute != null)
                {
                    attributeCount++;
                }
            }

            int points = BaseAttributePool
                + (level - 1) / LevelsPerAttributePoint
                - BaseAttributeValue * attributeCount;

            return points < 6 ? 6 : points;
        }

        private static int CalculateUnspentFocusPoints(int level)
        {
            return BaseFocusPoints + (level - 1) * FocusPointsPerLevel;
        }

        private static void RefreshCharacterUI(
            CharacterDeveloperHeroItemVM currentCharacter,
            CharacterDeveloperVM dataSource,
            int unspentAttributePoints,
            int unspentFocusPoints)
        {
            SetOriginalUnspentPoints(currentCharacter, unspentAttributePoints, unspentFocusPoints);

            currentCharacter.UnspentAttributePoints = unspentAttributePoints;
            currentCharacter.UnspentCharacterPoints = unspentFocusPoints;
            currentCharacter.ResetChanges(false);

            // ResetChanges restores the skill VMs' old focus values. Reinitialize each VM so
            // the focus display and perk list reflect the new hero state immediately.
            foreach (SkillVM skillVm in currentCharacter.Skills)
            {
                if (skillVm != null)
                {
                    skillVm.InitializeValues();
                }
            }

            currentCharacter.UnspentAttributePoints = unspentAttributePoints;
            currentCharacter.UnspentCharacterPoints = unspentFocusPoints;
            currentCharacter.RefreshCharacterValues();
            dataSource.RefreshValues();
        }

        private static void SetOriginalUnspentPoints(
            CharacterDeveloperHeroItemVM currentCharacter,
            int unspentAttributePoints,
            int unspentFocusPoints)
        {
            try
            {
                // The properties have private setters in 1.5.7. Write the backing fields
                // directly, matching what the original 1.4.8 mod did.
                FieldInfo focusField = typeof(CharacterDeveloperHeroItemVM).GetField(
                    "<OrgUnspentFocusPoints>k__BackingField",
                    BindingFlags.Instance | BindingFlags.NonPublic);

                if (focusField != null)
                {
                    focusField.SetValue(currentCharacter, unspentFocusPoints);
                }

                FieldInfo attributeField = typeof(CharacterDeveloperHeroItemVM).GetField(
                    "<OrgUnspentAttributePoints>k__BackingField",
                    BindingFlags.Instance | BindingFlags.NonPublic);

                if (attributeField != null)
                {
                    attributeField.SetValue(currentCharacter, unspentAttributePoints);
                }
            }
            catch
            {
                // The visual "reset" baseline is non-critical; the hero data is already changed.
            }
        }
    }
}
