using System;
using System.Reflection;
using HarmonyLib;
using TaleWorlds.Core;
using TaleWorlds.MountAndBlade;

namespace SmithingEssentialsAllItems
{
    /// <summary>
    /// Adds all ordinary bows, crossbows, arrows and bolts from every loaded mod to
    /// Smithing Essentials' Bowyer catalogue, including ammunition above the old
    /// 100 damage cap.
    /// </summary>
    public class SubModule : MBSubModuleBase
    {
        private const string HarmonyId = "com.filonenko.smithingessentials.allitems";

        private static bool _patchesApplied;

        protected override void OnSubModuleLoad()
        {
            base.OnSubModuleLoad();

            if (_patchesApplied)
            {
                return;
            }

            _patchesApplied = true;

            try
            {
                ApplyPatches();
            }
            catch (Exception ex)
            {
                Log.Write("load failed: " + ex);
            }
        }

        private static void ApplyPatches()
        {
            Type bowyer = AccessTools.TypeByName("SmithingEssentials.Bowyer");
            if (bowyer == null)
            {
                Log.Write("SmithingEssentials.Bowyer was not found. Install and enable SmithingEssentials, then restart the game.");
                return;
            }

            MethodInfo isEligible = AccessTools.Method(bowyer, "IsEligible", new[] { typeof(ItemObject) });
            if (isEligible == null)
            {
                Log.Write("SmithingEssentials.Bowyer.IsEligible(ItemObject) was not found; the patch was not applied.");
                return;
            }

            Harmony harmony = new Harmony(HarmonyId);

            harmony.Patch(
                isEligible,
                prefix: new HarmonyMethod(typeof(BowyerEligibilityPatch), nameof(BowyerEligibilityPatch.Prefix)));

            Log.Write("patched " + isEligible.DeclaringType.FullName + "." + isEligible.Name + ".");

            // Bowyer.Catalog is lazy, but reset it anyway in case another mod touched it
            // before this submodule loaded.
            ResetCatalogCache(bowyer);

            TryPatchCatalogLog(harmony, bowyer);
            TryPatchSmeltListDiagnostic(harmony);
        }

        private static void ResetCatalogCache(Type bowyer)
        {
            try
            {
                SetStaticField(bowyer, "_catalog", null);
                SetStaticField(bowyer, "_catalogOwner", null);
                SetStaticField(bowyer, "_starters", null);

                FieldInfo maxTier = bowyer.GetField("_maxTier", BindingFlags.Static | BindingFlags.NonPublic);
                int[] tiers = maxTier == null ? null : maxTier.GetValue(null) as int[];
                if (tiers != null)
                {
                    Array.Clear(tiers, 0, tiers.Length);
                }
            }
            catch (Exception ex)
            {
                Log.Write("catalogue cache reset failed: " + ex.Message);
            }
        }

        private static void TryPatchCatalogLog(Harmony harmony, Type bowyer)
        {
            try
            {
                MethodInfo getter = AccessTools.PropertyGetter(bowyer, "Catalog");
                if (getter == null)
                {
                    Log.Write("Bowyer.Catalog getter was not found; catalogue summary logging is off.");
                    return;
                }

                harmony.Patch(
                    getter,
                    postfix: new HarmonyMethod(typeof(BowyerEligibilityPatch), nameof(BowyerEligibilityPatch.CatalogPostfix)));

                Log.Write("patched Bowyer.Catalog getter for the catalogue summary.");
            }
            catch (Exception ex)
            {
                Log.Write("catalogue summary patch failed: " + ex.Message);
            }
        }

        private static void TryPatchSmeltListDiagnostic(Harmony harmony)
        {
            try
            {
                Type smeltingVM = AccessTools.TypeByName("TaleWorlds.CampaignSystem.ViewModelCollection.WeaponCrafting.Smelting.SmeltingVM");
                if (smeltingVM == null)
                {
                    Log.Write("SmeltingVM was not found; the smelt list diagnostic is off.");
                    return;
                }

                MethodInfo refreshList = AccessTools.Method(smeltingVM, "RefreshList", (Type[])null, (Type[])null);
                if (refreshList == null)
                {
                    Log.Write("SmeltingVM.RefreshList was not found; the smelt list diagnostic is off.");
                    return;
                }

                harmony.Patch(
                    refreshList,
                    postfix: new HarmonyMethod(typeof(SmeltListDiagnosticPatch), nameof(SmeltListDiagnosticPatch.SmeltListPostfix)));

                Log.Write("patched SmeltingVM.RefreshList for the smelt list diagnostic.");
            }
            catch (Exception ex)
            {
                Log.Write("smelt list diagnostic patch failed: " + ex.Message);
            }
        }

        private static void SetStaticField(Type type, string name, object value)
        {
            FieldInfo field = type.GetField(name, BindingFlags.Static | BindingFlags.NonPublic);
            if (field != null)
            {
                field.SetValue(null, value);
            }
        }
    }
}
