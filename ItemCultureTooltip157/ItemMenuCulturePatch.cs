using System;
using System.Reflection;
using HarmonyLib;
using TaleWorlds.CampaignSystem.ViewModelCollection;
using TaleWorlds.CampaignSystem.ViewModelCollection.Inventory;
using TaleWorlds.Core;
using TaleWorlds.Core.ViewModelCollection;
using TaleWorlds.Library;

namespace ItemCultureTooltip157
{
    /// <summary>
    /// Inventory and trade item tooltips are built by ItemMenuVM. The general
    /// section is filled before the armor/weapon/horse sections, so a postfix
    /// here adds Culture at the end of the general section and keeps the target
    /// and compared columns aligned.
    /// </summary>
    internal static class ItemMenuCulturePatch
    {
        private static FieldInfo _targetItemField;
        private static FieldInfo _comparedItemField;

        internal static void Install(Harmony harmony)
        {
            MethodInfo method = AccessTools.Method(typeof(ItemMenuVM), "SetGeneralComponentTooltip");
            if (method == null)
            {
                Log.Write("ItemMenuVM.SetGeneralComponentTooltip was not found; inventory tooltips will not show culture.");
                return;
            }

            _targetItemField = AccessTools.Field(typeof(ItemMenuVM), "_targetItem");
            _comparedItemField = AccessTools.Field(typeof(ItemMenuVM), "_comparedItem");
            if (_targetItemField == null || _comparedItemField == null)
            {
                Log.Write("ItemMenuVM item fields were not found; inventory tooltips will not show culture.");
                return;
            }

            harmony.Patch(
                method,
                postfix: new HarmonyMethod(typeof(ItemMenuCulturePatch), nameof(Postfix)));

            Log.Write("patched ItemMenuVM.SetGeneralComponentTooltip.");
        }

        private static void Postfix(ItemMenuVM __instance)
        {
            try
            {
                if (__instance == null)
                {
                    return;
                }

                if (Game.Current != null && Game.Current.IsDevelopmentMode)
                {
                    // Vanilla already prints Culture: <StringId> in development mode.
                    return;
                }

                ItemObject targetItem = GetItem(_targetItemField, __instance);
                if (!CultureTooltipText.IsEquipment(targetItem))
                {
                    return;
                }

                Add(
                    __instance.TargetItemProperties,
                    CultureTooltipText.Label,
                    CultureTooltipText.Get(targetItem));

                if (!__instance.IsComparing)
                {
                    return;
                }

                ItemObject comparedItem = GetItem(_comparedItemField, __instance);
                string comparedCulture = CultureTooltipText.IsEquipment(comparedItem)
                    ? CultureTooltipText.Get(comparedItem)
                    : string.Empty;

                Add(__instance.ComparedItemProperties, " ", comparedCulture);
            }
            catch (Exception ex)
            {
                Log.Write("ItemMenuVM postfix failed: " + ex.Message);
            }
        }

        private static ItemObject GetItem(FieldInfo field, ItemMenuVM instance)
        {
            ItemVM itemVm = field.GetValue(instance) as ItemVM;
            if (itemVm == null)
            {
                return null;
            }

            return itemVm.ItemRosterElement.EquipmentElement.Item;
        }

        private static void Add(
            MBBindingList<ItemMenuTooltipPropertyVM> list,
            string definition,
            string value)
        {
            if (list == null)
            {
                return;
            }

            list.Add(new ItemMenuTooltipPropertyVM(definition, value, 0, UIColors.Gold));
        }
    }
}
