using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using NavalDLC.ViewModelCollection.OrderOfBattle;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.CharacterDevelopment;
using TaleWorlds.Core;
using TaleWorlds.Core.ViewModelCollection.Information;
using TaleWorlds.Library;
using TaleWorlds.Localization;
using TaleWorlds.MountAndBlade;

namespace NavalBallistaOperator157
{
    /// <summary>
    /// Harmony patches for the naval deployment screen: class substitution,
    /// operator selection, pool state and tooltips.
    /// </summary>
    internal static class NavalOrderOfBattlePatches
    {
        internal static void Install(Harmony harmony)
        {
            TryPatchRefreshFormations(harmony);
            TryPatchRefreshAll(harmony);
            TryPatchFinalizeInitialization(harmony);
            TryPatchHeroExecuteSelect(harmony);
            TryPatchHeroExecuteToggleSelect(harmony);
            TryPatchHeroGetTooltip(harmony);
            TryPatchFormationExecuteSelect(harmony);
            TryPatchClearHeroAndShipSelection(harmony);
        }

        private static void TryPatchRefreshFormations(Harmony harmony)
        {
            try
            {
                MethodInfo target = AccessTools.Method(typeof(NavalOrderOfBattleVM), "RefreshFormations");
                if (target == null || !RefreshFormationsIlMatches(target))
                {
                    Log.Write("RefreshFormations IL did not match; leaving vanilla formation VM. ");
                    return;
                }

                MethodInfo transpiler = AccessTools.Method(typeof(NavalOrderOfBattlePatches), "RefreshFormationsTranspiler");
                harmony.Patch(target, transpiler: new HarmonyMethod(transpiler));
                Log.Write("RefreshFormations transpiler installed.");
            }
            catch (Exception ex)
            {
                Log.Write("RefreshFormations patch failed: " + ex.Message);
            }
        }

        private static void TryPatchRefreshAll(Harmony harmony)
        {
            try
            {
                MethodInfo target = AccessTools.Method(typeof(NavalOrderOfBattleVM), "RefreshAll");
                MethodInfo postfix = AccessTools.Method(typeof(NavalOrderOfBattlePatches), "RefreshAllPostfix");
                harmony.Patch(target, postfix: new HarmonyMethod(postfix));
                Log.Write("RefreshAll postfix installed.");
            }
            catch (Exception ex)
            {
                Log.Write("RefreshAll patch failed: " + ex.Message);
            }
        }

        private static void TryPatchFinalizeInitialization(Harmony harmony)
        {
            try
            {
                MethodInfo target = AccessTools.Method(typeof(NavalOrderOfBattleVM), "FinalizeInitialization");
                MethodInfo postfix = AccessTools.Method(typeof(NavalOrderOfBattlePatches), "FinalizeInitializationPostfix");
                harmony.Patch(target, postfix: new HarmonyMethod(postfix));
                Log.Write("FinalizeInitialization postfix installed.");
            }
            catch (Exception ex)
            {
                Log.Write("FinalizeInitialization patch failed: " + ex.Message);
            }
        }

        private static void TryPatchHeroExecuteSelect(Harmony harmony)
        {
            try
            {
                MethodInfo target = AccessTools.Method(typeof(NavalOrderOfBattleHeroItemVM), "ExecuteSelect");
                MethodInfo prefix = AccessTools.Method(typeof(NavalOrderOfBattlePatches), "HeroExecuteSelectPrefix");
                harmony.Patch(target, prefix: new HarmonyMethod(prefix));
                Log.Write("Hero ExecuteSelect prefix installed.");
            }
            catch (Exception ex)
            {
                Log.Write("Hero ExecuteSelect patch failed: " + ex.Message);
            }
        }

        private static void TryPatchHeroExecuteToggleSelect(Harmony harmony)
        {
            try
            {
                MethodInfo target = AccessTools.Method(typeof(NavalOrderOfBattleHeroItemVM), "ExecuteToggleSelect");
                MethodInfo prefix = AccessTools.Method(typeof(NavalOrderOfBattlePatches), "HeroExecuteToggleSelectPrefix");
                harmony.Patch(target, prefix: new HarmonyMethod(prefix));
                Log.Write("Hero ExecuteToggleSelect prefix installed.");
            }
            catch (Exception ex)
            {
                Log.Write("Hero ExecuteToggleSelect patch failed: " + ex.Message);
            }
        }

        private static void TryPatchHeroGetTooltip(Harmony harmony)
        {
            try
            {
                MethodInfo target = AccessTools.Method(typeof(NavalOrderOfBattleHeroItemVM), "GetTooltip");
                MethodInfo postfix = AccessTools.Method(typeof(NavalOrderOfBattlePatches), "HeroGetTooltipPostfix");
                harmony.Patch(target, postfix: new HarmonyMethod(postfix));
                Log.Write("Hero GetTooltip postfix installed.");
            }
            catch (Exception ex)
            {
                Log.Write("Hero GetTooltip patch failed: " + ex.Message);
            }
        }

        private static void TryPatchFormationExecuteSelect(Harmony harmony)
        {
            try
            {
                MethodInfo target = AccessTools.Method(typeof(NavalOrderOfBattleFormationItemVM), "ExecuteSelect");
                MethodInfo prefix = AccessTools.Method(typeof(NavalOrderOfBattlePatches), "FormationExecuteSelectPrefix");
                harmony.Patch(target, prefix: new HarmonyMethod(prefix));
                Log.Write("Formation ExecuteSelect prefix installed.");
            }
            catch (Exception ex)
            {
                Log.Write("Formation ExecuteSelect patch failed: " + ex.Message);
            }
        }

        private static void TryPatchClearHeroAndShipSelection(Harmony harmony)
        {
            try
            {
                MethodInfo target = AccessTools.Method(typeof(NavalOrderOfBattleVM), "ExecuteClearHeroAndShipSelection");
                MethodInfo prefix = AccessTools.Method(typeof(NavalOrderOfBattlePatches), "ClearSelectionPrefix");
                harmony.Patch(target, prefix: new HarmonyMethod(prefix));
                Log.Write("ExecuteClearHeroAndShipSelection prefix installed.");
            }
            catch (Exception ex)
            {
                Log.Write("ExecuteClearHeroAndShipSelection patch failed: " + ex.Message);
            }
        }

        private static bool RefreshFormationsIlMatches(MethodInfo method)
        {
            try
            {
                var body = method.GetMethodBody();
                if (body == null)
                {
                    return false;
                }

                var il = body.GetILAsByteArray();
                if (il == null)
                {
                    return false;
                }

                for (int i = 0; i < il.Length; i++)
                {
                    // 0x73 = newobj
                    if (il[i] != 0x73)
                    {
                        continue;
                    }

                    try
                    {
                        int token = BitConverter.ToInt32(il, i + 1);
                        var resolved = method.Module.ResolveMethod(token, null, null);
                        if (resolved is ConstructorInfo ctor && ctor.DeclaringType == typeof(NavalOrderOfBattleFormationItemVM))
                        {
                            return true;
                        }
                    }
                    catch
                    {
                    }
                }
            }
            catch
            {
            }

            return false;
        }

        private static IEnumerable<CodeInstruction> RefreshFormationsTranspiler(IEnumerable<CodeInstruction> instructions)
        {
            ConstructorInfo replacement = null;

            try
            {
                replacement = AccessTools.Constructor(
                    typeof(NavalBallistaFormationItemVM),
                    new Type[]
                    {
                        typeof(Formation),
                        typeof(Action<NavalOrderOfBattleFormationItemVM>),
                        typeof(Action<NavalOrderOfBattleFormationItemVM>),
                        typeof(Action<NavalOrderOfBattleFormationItemVM>)
                    });
            }
            catch (Exception ex)
            {
                Log.Write("Replacement constructor lookup failed: " + ex.Message);
            }

            if (replacement == null)
            {
                Log.Write("Replacement constructor missing; vanilla formation VM remains active.");
                return instructions;
            }

            var matched = false;
            var list = instructions.ToList();

            foreach (var code in list)
            {
                if (code.opcode == OpCodes.Newobj && code.operand is MethodBase method && method.DeclaringType == typeof(NavalOrderOfBattleFormationItemVM))
                {
                    code.operand = replacement;
                    matched = true;
                }
            }

            Log.Write("RefreshFormations transpiler matched=" + matched);
            return list;
        }

        private static void RefreshAllPostfix(NavalOrderOfBattleVM __instance)
        {
            try
            {
                if (BallistaOperatorSelectionManager.IsSelecting)
                {
                    BallistaOperatorSelectionManager.BeginScreen(__instance);
                    BallistaOperatorSelectionManager.ApplyOperatorState(__instance);
                }
                else
                {
                    // Rebuild auto state every refresh so pool changes, new captains
                    // and disabled formations do not leave old auto choices behind.
                    BallistaOperatorSelectionManager.ResolveAutoSelection(__instance);
                }
            }
            catch (Exception ex)
            {
                Log.Write("RefreshAll postfix failed: " + ex.Message);
            }
        }

        private static void FinalizeInitializationPostfix(NavalOrderOfBattleVM __instance)
        {
            try
            {
                BallistaOperatorSelectionManager.BeginScreen(__instance);
                BallistaOperatorSelectionManager.ResolveAutoSelection(__instance);
            }
            catch (Exception ex)
            {
                Log.Write("FinalizeInitialization postfix failed: " + ex.Message);
            }
        }

        private static bool HeroExecuteSelectPrefix(NavalOrderOfBattleHeroItemVM __instance)
        {
            try
            {
                if (!BallistaOperatorSelectionManager.IsSelecting)
                {
                    return true;
                }

                if (BallistaOperatorSelectionManager.CanAssignHero(__instance))
                {
                    BallistaOperatorSelectionManager.DraggedHero = __instance;
                }

                return false;
            }
            catch (Exception ex)
            {
                Log.Write("Hero ExecuteSelect prefix failed: " + ex.Message);
                return false;
            }
        }

        private static bool HeroExecuteToggleSelectPrefix(NavalOrderOfBattleHeroItemVM __instance)
        {
            try
            {
                if (!BallistaOperatorSelectionManager.IsSelecting)
                {
                    return true;
                }

                if (BallistaOperatorSelectionManager.CanAssignHero(__instance))
                {
                    var formation = BallistaOperatorSelectionManager.ActiveFormation;
                    if (formation != null)
                    {
                        BallistaOperatorSelectionManager.AssignCompanion(formation, __instance);
                    }
                }

                return false;
            }
            catch (Exception ex)
            {
                Log.Write("Hero ExecuteToggleSelect prefix failed: " + ex.Message);
                return false;
            }
        }

        private static void HeroGetTooltipPostfix(NavalOrderOfBattleHeroItemVM __instance, ref List<TooltipProperty> __result)
        {
            try
            {
                if (__result == null || __instance == null)
                {
                    return;
                }

                var troop = __instance.AgentOrigin?.Troop as CharacterObject;
                var hero = troop?.HeroObject;
                if (hero == null)
                {
                    return;
                }

                var engineering = hero.GetSkillValue(DefaultSkills.Engineering);
                var row = new TooltipProperty("Engineering", engineering.ToString(), 0, false, TooltipProperty.TooltipPropertyFlags.None, null);
                __result.Insert(Math.Min(2, __result.Count), row);
            }
            catch (Exception ex)
            {
                Log.Write("Hero GetTooltip postfix failed: " + ex.Message);
            }
        }

        private static bool FormationExecuteSelectPrefix(NavalOrderOfBattleFormationItemVM __instance)
        {
            try
            {
                if (BallistaOperatorSelectionManager.IsSelecting
                    && BallistaOperatorSelectionManager.ActiveFormation != __instance)
                {
                    BallistaOperatorSelectionManager.CancelSelection();
                }
            }
            catch (Exception ex)
            {
                Log.Write("Formation ExecuteSelect prefix failed: " + ex.Message);
            }

            return true;
        }

        private static bool ClearSelectionPrefix(NavalOrderOfBattleVM __instance)
        {
            try
            {
                if (BallistaOperatorSelectionManager.IsSelecting)
                {
                    BallistaOperatorSelectionManager.CancelSelection();
                }
            }
            catch (Exception ex)
            {
                Log.Write("ClearSelectionPrefix failed: " + ex.Message);
            }

            return true;
        }
    }
}
