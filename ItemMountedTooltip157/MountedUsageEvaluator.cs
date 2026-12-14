using System.Collections.Generic;

namespace ItemMountedTooltip157
{
    internal static class MountedUsageEvaluator
    {
        // Preferred explanation when several usage sets share the same
        // limitation. Pike is the most recognizable foot-only reason, and
        // bracing comes with every pike anyway.
        private static readonly string[] FootOnlyReasonPriority =
        {
            "polearm_pike",
            "polearm_bracing",
            "long_bow"
        };

        private static readonly string[] MountedOnlyReasonPriority =
        {
            "polearm_couch"
        };

        internal static MountedUseResult Evaluate(IEnumerable<ItemUsageInfo> usages)
        {
            if (usages == null)
            {
                return new MountedUseResult(MountedUseKind.None, null, false);
            }

            var list = new List<ItemUsageInfo>();
            foreach (ItemUsageInfo usage in usages)
            {
                list.Add(usage);
            }

            if (list.Count == 0)
            {
                return new MountedUseResult(MountedUseKind.None, null, false);
            }

            var mountedUsable = new List<ItemUsageInfo>();
            bool footUsable = false;

            // A usage set with both RequiresMount and RequiresNoMount would be
            // contradictory; vanilla and RBM never produce one. Such a set is
            // treated as neither mounted-usable nor foot-usable, so an item
            // with only such sets is reported FootOnly. This is defensive only.
            foreach (ItemUsageInfo usage in list)
            {
                if (!usage.RequiresNoMount)
                {
                    mountedUsable.Add(usage);
                }

                if (!usage.RequiresMount)
                {
                    footUsable = true;
                }
            }

            if (mountedUsable.Count == 0)
            {
                return new MountedUseResult(
                    MountedUseKind.FootOnly,
                    PickReason(list, FootOnlyReasonPriority),
                    AllRequireNoShield(list));
            }

            if (!footUsable)
            {
                return new MountedUseResult(
                    MountedUseKind.MountedOnly,
                    PickReason(mountedUsable, MountedOnlyReasonPriority),
                    AllRequireNoShield(mountedUsable));
            }

            return new MountedUseResult(
                MountedUseKind.Both,
                null,
                AllRequireNoShield(mountedUsable));
        }

        private static bool AllRequireNoShield(List<ItemUsageInfo> usages)
        {
            foreach (ItemUsageInfo usage in usages)
            {
                if (!usage.RequiresNoShield)
                {
                    return false;
                }
            }

            return true;
        }

        private static string PickReason(List<ItemUsageInfo> usages, string[] priority)
        {
            foreach (string preferred in priority)
            {
                foreach (ItemUsageInfo usage in usages)
                {
                    if (usage.SetId == preferred)
                    {
                        return preferred;
                    }
                }
            }

            return usages[0].SetId;
        }
    }
}
