using System;
using System.Reflection;
using HarmonyLib;
using TaleWorlds.CampaignSystem.ViewModelCollection;
using TaleWorlds.Core;
using TaleWorlds.Core.ViewModelCollection.Information;
using TaleWorlds.Library;
using TaleWorlds.Localization;

namespace ItemCultureTooltip157
{
    /// <summary>
    /// Generic ItemObject tooltip used by InformationManager.ShowTooltip.
    /// This is the path taken by CharacterEquipmentItemVM, which Retinues uses
    /// for equipment slots and equipment-list rows, and by tournament rewards
    /// and the smelting screen.
    /// </summary>
    internal static class ItemTooltipCulturePatch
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
                Log.Write("TooltipRefresherCollection.RefreshItemTooltip was not found; Retinues and generic item tooltips will not show culture.");
                return;
            }

            harmony.Patch(
                method,
                postfix: new HarmonyMethod(typeof(ItemTooltipCulturePatch), nameof(Postfix)));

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

                if (Game.Current != null && Game.Current.IsDevelopmentMode)
                {
                    // Vanilla already prints Culture: <StringId> in development mode.
                    return;
                }

                if (args == null || args.Length == 0 || !(args[0] is EquipmentElement))
                {
                    return;
                }

                ItemObject item = ((EquipmentElement)args[0]).Item;
                if (!CultureTooltipText.IsEquipment(item))
                {
                    return;
                }

                MBBindingList<TooltipProperty> properties = propertyBasedTooltipVM.TooltipPropertyList;
                if (properties == null)
                {
                    return;
                }

                int index = FindInsertIndex(properties);
                TooltipProperty culture = new TooltipProperty(
                    CultureTooltipText.Label,
                    CultureTooltipText.Get(item),
                    0,
                    UIColors.Gold);

                properties.Insert(index, culture);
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
