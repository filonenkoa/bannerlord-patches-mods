using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using TaleWorlds.Core;

namespace SmithingEssentialsAllItems
{
    /// <summary>
    /// Read-only diagnostic for Smithing Essentials' smelt list.
    ///
    /// After the list is rebuilt (and locked rows are hidden by Smithing Essentials),
    /// it logs exactly what happened for the current tab: how many eligible rows are
    /// visible, and which eligible rows were dropped (locked rows, or filtered out
    /// by the "only unknown crafts" checkbox). This never touches the list, the
    /// settings, the lock state or any Smithing Essentials internals - it only reads.
    /// </summary>
    internal static class SmeltListDiagnosticPatch
    {
        private static bool _loggedFailure;

        public static void SmeltListPostfix(object __instance)
        {
            try
            {
                if (__instance == null)
                {
                    return;
                }

                Type vmType = __instance.GetType();

                int tab = -1;
                bool onlyUnknown = false;
                try
                {
                    Type mixinType = AccessTools.TypeByName("SmithingEssentials.BowyerSmeltMixin");
                    if (mixinType != null)
                    {
                        MethodInfo forMethod = AccessTools.Method(mixinType, "For");
                        object mixin = forMethod != null ? forMethod.Invoke(null, new object[] { __instance }) : null;
                        if (mixin != null)
                        {
                            FieldInfo tabField = mixinType.GetField("Tab");
                            tab = tabField != null && tabField.GetValue(mixin) is int t ? t : -1;
                        }

                        FieldInfo onlyUnknownField = mixinType.GetField("OnlyUnknown", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
                        onlyUnknown = onlyUnknownField != null && onlyUnknownField.GetValue(null) is bool uo && uo;
                    }
                }
                catch
                {
                    // Mixin lookup failed; the log line still comes out with the
                    // visible-list state, which is the most important part.
                }

                var visibleKeys = new HashSet<string>(StringComparer.Ordinal);
                int visibleRowCount = 0;
                try
                {
                    PropertyInfo listProp = vmType.GetProperty("SmeltableItemList");
                    var list = listProp?.GetValue(__instance) as System.Collections.IEnumerable;
                    if (list != null)
                    {
                        foreach (object row in list)
                        {
                            if (row == null)
                            {
                                continue;
                            }

                            visibleRowCount++;

                            var el = row.GetType().GetProperty("EquipmentElement")?.GetValue(row);
                            if (el == null)
                            {
                                continue;
                            }

                            string key = BuildKey(el);
                            if (!string.IsNullOrEmpty(key))
                            {
                                visibleKeys.Add(key);
                            }
                        }
                    }
                }
                catch
                {
                }

                List<string> hidden = new List<string>();
                List<string> filteredUnknown = new List<string>();
                int eligible = 0;
                try
                {
                    Type mobilePartyType = AccessTools.TypeByName("TaleWorlds.CampaignSystem.Party.MobileParty");
                    object party = mobilePartyType?.GetProperty("MainParty")?.GetValue(null);
                    object roster = party?.GetType().GetProperty("ItemRoster")?.GetValue(party);
                    int count = roster != null ? (int)roster.GetType().GetProperty("Count").GetValue(roster) : 0;
                    if (count > 500)
                    {
                        count = 500;
                    }

                    if (count > 0)
                    {
                        MethodInfo getElement = roster.GetType().GetMethod("GetElementCopyAtIndex", new Type[] { typeof(int) });
                        MethodInfo isLockedMethod = AccessTools.Method(vmType, "IsItemLocked", (Type[])null, (Type[])null);
                        MethodInfo isKnownMethod = TryGetStaticMethod("SmithingEssentials.Learning", "IsKnown", typeof(ItemObject));

                        for (int i = 0; i < count; i++)
                        {
                            try
                            {
                                object elementObj = getElement?.Invoke(roster, new object[] { i });
                                if (elementObj == null)
                                {
                                    continue;
                                }

                                if ((int)elementObj.GetType().GetProperty("Amount").GetValue(elementObj) <= 0)
                                {
                                    continue;
                                }

                                object equipmentElement = elementObj.GetType().GetProperty("EquipmentElement")?.GetValue(elementObj);
                                if (equipmentElement == null)
                                {
                                    continue;
                                }

                                object item = equipmentElement.GetType().GetProperty("Item")?.GetValue(equipmentElement);
                                if (item == null)
                                {
                                    continue;
                                }

                                ItemObject itemObject = item as ItemObject;
                                if (itemObject == null)
                                {
                                    continue;
                                }

                                RangedItemFacts facts;
                                if (!BowyerEligibilityPatch.TryDescribe(itemObject, out facts))
                                {
                                    continue;
                                }

                                if (!EligibilityRules.ShouldInclude(facts))
                                {
                                    continue;
                                }

                                if (!MatchesTab(facts, tab))
                                {
                                    continue;
                                }

                                eligible++;

                                string id = facts.Id;

                                if (visibleKeys.Contains(BuildKey(equipmentElement)))
                                {
                                    continue;
                                }

                                // Never report a known item as "hidden" when the
                                // user asked for unknown crafts only: SE filters
                                // it out, which is not a lock hiding.
                                if (onlyUnknown && IsKnown(isKnownMethod, itemObject))
                                {
                                    filteredUnknown.Add(id);
                                    continue;
                                }

                                bool locked = TryLockStatus(isLockedMethod, __instance, equipmentElement);
                                hidden.Add(locked ? id + " (locked)" : id + " (unlocked)");
                            }
                            catch
                            {
                                // Skip this row, keep scanning.
                            }
                        }
                    }
                }
                catch
                {
                    // Roster scan unavailable; the visible-list state is still logged.
                }

                string tabName = tab == -1 ? "unknown" : tab <= 0 ? "All" : tab == 1 ? "Bows & Crossbows" : tab == 2 ? "Ammo" : "armour tab " + tab;
                string line = "smelt list: tab=" + tabName + " (tab " + tab + ") eligible=" + eligible +
                              " visible=" + visibleRowCount + " hidden=" + hidden.Count +
                              " [" + JoinCapped(hidden) + "]";
                if (filteredUnknown.Count > 0)
                {
                    line += " filtered-by-only-unknown=" + filteredUnknown.Count + " [" + JoinCapped(filteredUnknown) + "]";
                }

                Log.Write(line);
            }
            catch (Exception ex)
            {
                if (!_loggedFailure)
                {
                    _loggedFailure = true;
                    Log.Write("smelt list diagnostic failed (once): " + ex.Message);
                }
            }
        }

        private static string BuildKey(object equipmentElement)
        {
            if (equipmentElement == null)
            {
                return string.Empty;
            }

            var item = equipmentElement.GetType().GetProperty("Item")?.GetValue(equipmentElement);
            var itemId = item?.GetType().GetProperty("StringId")?.GetValue(item) as string;
            if (string.IsNullOrEmpty(itemId))
            {
                return string.Empty;
            }

            var modifier = equipmentElement.GetType().GetProperty("ItemModifier")?.GetValue(equipmentElement);
            var modifierId = modifier?.GetType().GetProperty("StringId")?.GetValue(modifier) as string;
            return itemId + "|" + (modifierId ?? string.Empty);
        }

        private static string JoinCapped(List<string> values)
        {
            const int cap = 10;
            if (values == null || values.Count == 0)
            {
                return "";
            }

            string head = string.Join(", ", values.GetRange(0, Math.Min(values.Count, cap)).ToArray());
            return values.Count > cap ? head + " (+" + (values.Count - cap) + " more)" : head;
        }

        private static bool MatchesTab(RangedItemFacts facts, int tab)
        {
            if (tab <= 0)
            {
                return true;
            }

            switch (tab)
            {
                case 1:
                    return facts.Kind == RangedItemKind.Bow || facts.Kind == RangedItemKind.Crossbow;
                case 2:
                    return facts.Kind == RangedItemKind.Arrows || facts.Kind == RangedItemKind.Bolts;
                default:
                    return false;
            }
        }

        private static bool IsKnown(MethodInfo isKnownMethod, ItemObject item)
        {
            if (isKnownMethod == null || item == null)
            {
                return false;
            }

            try
            {
                return (bool)isKnownMethod.Invoke(null, new object[] { item });
            }
            catch
            {
                return false;
            }
        }

        private static bool TryLockStatus(MethodInfo isLockedMethod, object vm, object equipmentElement)
        {
            if (isLockedMethod == null || equipmentElement == null)
            {
                return false;
            }

            try
            {
                return (bool)isLockedMethod.Invoke(vm, new object[] { equipmentElement });
            }
            catch
            {
                return false;
            }
        }

        private static MethodInfo TryGetStaticMethod(string typeName, string methodName, Type parameterType)
        {
            try
            {
                Type type = AccessTools.TypeByName(typeName);
                if (type == null)
                {
                    return null;
                }

                return AccessTools.Method(type, methodName, new Type[] { parameterType });
            }
            catch
            {
                return null;
            }
        }
    }
}
