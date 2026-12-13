using System.Collections.Generic;
using TaleWorlds.Core;
using TaleWorlds.MountAndBlade;

namespace ItemMountedTooltip157
{
    /// <summary>
    /// Reads the engine's own usage-set flags for every weapon component of an
    /// item. The same flags drive the mounted-weapon filter, so RBM and other
    /// overrides are reflected automatically without item lists.
    /// </summary>
    internal static class MountedUsageResolver
    {
        internal static bool IsWeapon(ItemObject item)
        {
            if (item == null)
            {
                return false;
            }

            switch (item.Type)
            {
                case ItemObject.ItemTypeEnum.OneHandedWeapon:
                case ItemObject.ItemTypeEnum.TwoHandedWeapon:
                case ItemObject.ItemTypeEnum.Polearm:
                case ItemObject.ItemTypeEnum.Bow:
                case ItemObject.ItemTypeEnum.Crossbow:
                case ItemObject.ItemTypeEnum.Thrown:
                case ItemObject.ItemTypeEnum.Sling:
                case ItemObject.ItemTypeEnum.Pistol:
                case ItemObject.ItemTypeEnum.Musket:
                    return true;
                default:
                    return false;
            }
        }

        internal static MountedUseResult Evaluate(ItemObject item)
        {
            if (!IsWeapon(item) || item.Weapons == null)
            {
                return new MountedUseResult(MountedUseKind.None, null, false);
            }

            var usages = new List<ItemUsageInfo>();

            foreach (WeaponComponentData weapon in item.Weapons)
            {
                if (weapon == null || string.IsNullOrEmpty(weapon.ItemUsage))
                {
                    continue;
                }

                ItemObject.ItemUsageSetFlags flags = MBItem.GetItemUsageSetFlags(weapon.ItemUsage);

                usages.Add(new ItemUsageInfo(
                    weapon.ItemUsage,
                    (flags & ItemObject.ItemUsageSetFlags.RequiresMount) != 0,
                    (flags & ItemObject.ItemUsageSetFlags.RequiresNoMount) != 0,
                    (flags & ItemObject.ItemUsageSetFlags.RequiresNoShield) != 0));
            }

            return MountedUsageEvaluator.Evaluate(usages);
        }
    }
}
