using System;
using System.Reflection;
using HarmonyLib;
using TaleWorlds.CampaignSystem.ViewModelCollection;
using TaleWorlds.CampaignSystem.ViewModelCollection.Inventory;
using TaleWorlds.Core;
using TaleWorlds.Core.ViewModelCollection;
using TaleWorlds.Library;

namespace ItemMountedTooltip157
{
    /// <summary>
    /// Inventory, trade and equipment tooltips. SetGeneralComponentTooltip
    /// fills the general section, so a postfix appends the Mounted line there
    /// and keeps the hovered and compared columns aligned.
    /// </summary>
    internal static class ItemMenuMountedPatch
    {
        private static FieldInfo _targetItemField;
        private static FieldInfo _comparedItemField;

        internal static void Install(Harmony harmony)
        {
            MethodInfo method = AccessTools.Method(typeof(ItemMenuVM), "SetGeneralComponentTooltip");
            if (method == null)
            {
                Log.Write("ItemMenuVM.SetGeneralComponentTooltip was not found; inventory tooltips will not show mounted usage.");
                return;
            }

            _targetItemField = AccessTools.Field(typeof(ItemMenuVM), "_targetItem");
            _comparedItemField = AccessTools.Field(typeof(ItemMenuVM), "_comparedItem");
            if (_targetItemField == null || _comparedItemField == null)
            {
                Log.Write("ItemMenuVM item fields were not found; inventory tooltips will not show mounted usage.");
                return;
            }

            harmony.Patch(
                method,
                postfix: new HarmonyMethod(typeof(ItemMenuMountedPatch), nameof(Postfix)));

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

                ItemObject targetItem = GetItem(_targetItemField, __instance);
                string targetValue = MountedTooltipText.Get(targetItem);
                if (string.IsNullOrEmpty(targetValue))
                {
                    return;
                }

                Add(__instance.TargetItemProperties, MountedTooltipText.Label, targetValue);

                if (!__instance.IsComparing)
                {
                    return;
                }

                ItemObject comparedItem = GetItem(_comparedItemField, __instance);
                string comparedValue = MountedTooltipText.Get(comparedItem);

                if (string.IsNullOrEmpty(comparedValue))
                {
                    Add(__instance.ComparedItemProperties, " ", " ");
                }
                else
                {
                    Add(__instance.ComparedItemProperties, MountedTooltipText.Label, comparedValue);
                }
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
