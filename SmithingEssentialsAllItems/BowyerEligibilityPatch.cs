using System;
using System.Collections.Generic;
using HarmonyLib;
using TaleWorlds.Core;

namespace SmithingEssentialsAllItems
{
    /// <summary>
    /// Harmony prefix for SmithingEssentials.Bowyer.IsEligible(ItemObject).
    ///
    /// The prefix only ever widens eligibility. If the expanded rules do not match,
    /// the original method runs unchanged, so items that Smithing Essentials already
    /// accepted keep working exactly as before.
    /// </summary>
    internal static class BowyerEligibilityPatch
    {
        private static readonly HashSet<string> LoggedIds = new HashSet<string>(StringComparer.Ordinal);
        private static readonly object LoggedLock = new object();
        private static List<ItemObject> _loggedCatalog;

        public static bool Prefix(ItemObject item, ref bool __result)
        {
            try
            {
                RangedItemFacts facts;
                if (!TryDescribe(item, out facts))
                {
                    return true;
                }

                if (!EligibilityRules.ShouldInclude(facts))
                {
                    return true;
                }

                __result = true;

                if (!EligibilityRules.WasEligibleBefore(facts))
                {
                    LogAllowOnce(facts);
                }

                return false;
            }
            catch (Exception ex)
            {
                Log.Write("eligibility prefix failed: " + ex);
                return true;
            }
        }

        public static void CatalogPostfix(List<ItemObject> __result)
        {
            try
            {
                if (__result == null || __result.Count == 0)
                {
                    return;
                }

                // Catalog is a cached property that the UI reads often. Log the summary
                // once per catalogue instance, not on every property access.
                lock (LoggedLock)
                {
                    if (ReferenceEquals(_loggedCatalog, __result))
                    {
                        return;
                    }

                    _loggedCatalog = __result;
                }

                int bows = 0;
                int crossbows = 0;
                int arrows = 0;
                int bolts = 0;
                int other = 0;

                foreach (ItemObject item in __result)
                {
                    if (item == null)
                    {
                        continue;
                    }

                    switch (item.ItemType)
                    {
                        case ItemObject.ItemTypeEnum.Bow:
                            bows++;
                            break;
                        case ItemObject.ItemTypeEnum.Crossbow:
                            crossbows++;
                            break;
                        case ItemObject.ItemTypeEnum.Arrows:
                            arrows++;
                            break;
                        case ItemObject.ItemTypeEnum.Bolts:
                            bolts++;
                            break;
                        default:
                            other++;
                            break;
                    }
                }

                string summary = "catalogue after patch: " + bows + " bows, " + crossbows + " crossbows, " +
                                 arrows + " arrows, " + bolts + " bolts";
                if (other > 0)
                {
                    summary += ", " + other + " other";
                }

                Log.Write(summary + ".");
            }
            catch (Exception ex)
            {
                Log.Write("catalogue summary failed: " + ex.Message);
            }
        }

        internal static bool TryDescribe(ItemObject item, out RangedItemFacts facts)
        {
            facts = null;

            if (item == null || item.ItemComponent == null)
            {
                return false;
            }

            WeaponComponentData primary = item.PrimaryWeapon;
            if (primary == null)
            {
                return false;
            }

            facts = new RangedItemFacts
            {
                Id = item.StringId,
                Kind = MapKind(item.ItemType),
                WeaponClass = MapWeaponClass(primary.WeaponClass),
                NotMerchandise = item.NotMerchandise,
                IsUnique = item.IsUniqueItem,
                IsCraftedByPlayer = item.IsCraftedByPlayer,
                IsCraftedWeapon = item.IsCraftedWeapon,
                IsMultiplayer = item.MultiplayerItem,
                ThrustDamage = primary.ThrustDamage
            };

            return true;
        }

        private static RangedItemKind MapKind(ItemObject.ItemTypeEnum type)
        {
            switch (type)
            {
                case ItemObject.ItemTypeEnum.Bow:
                    return RangedItemKind.Bow;
                case ItemObject.ItemTypeEnum.Crossbow:
                    return RangedItemKind.Crossbow;
                case ItemObject.ItemTypeEnum.Arrows:
                    return RangedItemKind.Arrows;
                case ItemObject.ItemTypeEnum.Bolts:
                    return RangedItemKind.Bolts;
                default:
                    return RangedItemKind.Other;
            }
        }

        private static RangedWeaponClass MapWeaponClass(WeaponClass weaponClass)
        {
            switch (weaponClass)
            {
                case WeaponClass.Bow:
                    return RangedWeaponClass.Bow;
                case WeaponClass.Crossbow:
                    return RangedWeaponClass.Crossbow;
                case WeaponClass.Arrow:
                    return RangedWeaponClass.Arrow;
                case WeaponClass.Bolt:
                    return RangedWeaponClass.Bolt;
                default:
                    return RangedWeaponClass.Other;
            }
        }

        private static void LogAllowOnce(RangedItemFacts facts)
        {
            lock (LoggedLock)
            {
                if (!LoggedIds.Add(facts.Id))
                {
                    return;
                }
            }

            Log.Write("allow " + facts.Id + " (" + facts.Kind + ", class=" + facts.WeaponClass +
                      ", damage=" + facts.ThrustDamage + ", merchandise=" + (!facts.NotMerchandise) + ")");
        }
    }
}
