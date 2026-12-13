namespace ItemMountedTooltip157
{
    /// <summary>
    /// One weapon usage set of an item, reduced to the flags that decide
    /// whether the engine lets a mounted agent use it.
    /// </summary>
    internal readonly struct ItemUsageInfo
    {
        internal readonly string SetId;
        internal readonly bool RequiresMount;
        internal readonly bool RequiresNoMount;
        internal readonly bool RequiresNoShield;

        internal ItemUsageInfo(
            string setId,
            bool requiresMount,
            bool requiresNoMount,
            bool requiresNoShield)
        {
            SetId = setId;
            RequiresMount = requiresMount;
            RequiresNoMount = requiresNoMount;
            RequiresNoShield = requiresNoShield;
        }
    }

    internal enum MountedUseKind
    {
        None,
        Both,
        MountedOnly,
        FootOnly
    }

    /// <summary>
    /// Result of evaluating all usage sets of an item. ReasonSetId names the
    /// usage set that best explains a foot-only or mounted-only result.
    /// </summary>
    internal readonly struct MountedUseResult
    {
        internal readonly MountedUseKind Kind;
        internal readonly string ReasonSetId;
        internal readonly bool RequiresNoShield;

        internal MountedUseResult(MountedUseKind kind, string reasonSetId, bool requiresNoShield)
        {
            Kind = kind;
            ReasonSetId = reasonSetId;
            RequiresNoShield = requiresNoShield;
        }
    }
}
