using System;
using System.Reflection;
using HarmonyLib;
using TaleWorlds.CampaignSystem.ViewModelCollection;
using TaleWorlds.Core;
using TaleWorlds.Core.ViewModelCollection.Information;
using TaleWorlds.Library;
using TaleWorlds.Localization;

namespace ItemMountedTooltip157
{
    /// <summary>
    /// Generic ItemObject tooltip used by InformationManager.ShowTooltip.
    /// This covers Retinues equipment slots and rows, tournament rewards and
    /// the smelting screen.
    /// </summary>
    internal static class ItemTooltipMountedPatch
    {
        private static readonly TextObject TypeLabel = new TextObject("{=zMMqgxb1}Type");

        internal static void Install(Harmony harmony)
        {
            MethodInfo method = AccessTools.Method(
                typeof(TooltipRefresherCollection),
                "RefreshItemTooltip",
                new[] { typeof(PropertyBasedTooltipVM), typeof(object[]) });

            if (method == null)
            {
                Log.Write("TooltipRefresherCollection.RefreshItemTooltip was not found; Retinues and generic item tooltips will not show mounted usage.");
                return;
            }

            harmony.Patch(
                method,
                postfix: new HarmonyMethod(typeof(ItemTooltipMountedPatch), nameof(Postfix)));

            Log.Write("patched TooltipRefresherCollection.RefreshItemTooltip.");
        }

        private static void Postfix(PropertyBasedTooltipVM propertyBasedTooltipVM, object[] args)
        {
            try
            {
                if (propertyBasedTooltipVM == null)
                {
                    return;
                }

                if (args == null || args.Length == 0 || !(args[0] is EquipmentElement))
                {
                    return;
                }

                ItemObject item = ((EquipmentElement)args[0]).Item;
                string value = MountedTooltipText.Get(item);
                if (string.IsNullOrEmpty(value))
                {
                    return;
                }

                MBBindingList<TooltipProperty> properties = propertyBasedTooltipVM.TooltipPropertyList;
                if (properties == null)
                {
                    return;
                }

                int index = FindInsertIndex(properties);
                properties.Insert(
                    index,
                    new TooltipProperty(MountedTooltipText.Label, value, 0, UIColors.Gold));
            }
            catch (Exception ex)
            {
                Log.Write("RefreshItemTooltip postfix failed: " + ex.Message);
            }
        }

        private static int FindInsertIndex(MBBindingList<TooltipProperty> properties)
        {
            string typeLabel = TypeLabel.ToString();

            for (int i = 0; i < properties.Count; i++)
            {
                if (properties[i].DefinitionLabel != typeLabel)
                {
                    continue;
                }

                int index = i + 1;
                if (index < properties.Count
                    && properties[index].DefinitionLabel == " "
                    && properties[index].ValueLabel == " ")
                {
                    index++;
                }

                return index;
            }

            return properties.Count;
        }
    }
}
