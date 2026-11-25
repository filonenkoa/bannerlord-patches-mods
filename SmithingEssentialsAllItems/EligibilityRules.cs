using System;

namespace SmithingEssentialsAllItems
{
    /// <summary>
    /// The four ranged item families that Smithing Essentials already manages.
    /// </summary>
    public enum RangedItemKind
    {
        Other = 0,
        Bow = 1,
        Crossbow = 2,
        Arrows = 3,
        Bolts = 4
    }

    /// <summary>
    /// The weapon class that must match the item type. This keeps siege projectiles
    /// and other lookalikes out even when a mod marks them as merchandise.
    /// </summary>
    public enum RangedWeaponClass
    {
        Other = 0,
        Bow = 1,
        Crossbow = 2,
        Arrow = 3,
        Bolt = 4
    }

    /// <summary>
    /// A game-independent snapshot of the ItemObject fields used by the eligibility
    /// rules. The Harmony patch fills this from the live ItemObject.
    /// </summary>
    public sealed class RangedItemFacts
    {
        public string Id;
        public RangedItemKind Kind;
        public RangedWeaponClass WeaponClass;
        public bool NotMerchandise;
        public bool IsUnique;
        public bool IsCraftedByPlayer;
        public bool IsCraftedWeapon;
        public bool IsMultiplayer;
        public int ThrustDamage;
    }

    /// <summary>
    /// Expanded replacement for Smithing Essentials' Bowyer.IsEligible().
    ///
    /// The original method rejects every arrow/bolt with ThrustDamage > 100 and every
    /// item whose id contains "blunt". Those two filters exclude most RBM ammunition
    /// even though it is ordinary merchandise. This rule keeps all of the original
    /// structural/safety checks but removes the artificial damage and "blunt" limits.
    /// </summary>
    public static class EligibilityRules
    {
        public static bool ShouldInclude(RangedItemFacts facts)
        {
            if (facts == null)
            {
                return false;
            }

            if (facts.Kind == RangedItemKind.Other)
            {
                return false;
            }

            if (facts.WeaponClass != ExpectedWeaponClass(facts.Kind))
            {
                return false;
            }

            if (string.IsNullOrWhiteSpace(facts.Id))
            {
                return false;
            }

            if (facts.NotMerchandise || facts.IsUnique || facts.IsCraftedByPlayer || facts.IsCraftedWeapon || facts.IsMultiplayer)
            {
                return false;
            }

            string id = facts.Id.ToLowerInvariant();
            if (id.StartsWith("mp_", StringComparison.Ordinal))
            {
                return false;
            }

            if (Contains(id, "tournament") || Contains(id, "practice") || Contains(id, "training") ||
                Contains(id, "ballista") || Contains(id, "boulder"))
            {
                return false;
            }

            return true;
        }

        private static bool Contains(string value, string fragment)
        {
            return value.IndexOf(fragment, StringComparison.Ordinal) >= 0;
        }

        /// <summary>
        /// Reproduces the original Smithing Essentials 3.4.0 decision. It is used only
        /// to log which items this patch newly added, so the log stays readable.
        /// </summary>
        public static bool WasEligibleBefore(RangedItemFacts facts)
        {
            if (facts == null || facts.Kind == RangedItemKind.Other || string.IsNullOrWhiteSpace(facts.Id))
            {
                return false;
            }

            if (facts.NotMerchandise || facts.IsUnique || facts.IsCraftedByPlayer || facts.IsCraftedWeapon)
            {
                return false;
            }

            string id = facts.Id.ToLowerInvariant();
            if (id.StartsWith("mp_", StringComparison.Ordinal))
            {
                return false;
            }

            if (Contains(id, "tournament") || Contains(id, "practice") || Contains(id, "training") ||
                Contains(id, "ballista") || Contains(id, "boulder") || Contains(id, "blunt"))
            {
                return false;
            }

            if ((facts.Kind == RangedItemKind.Arrows || facts.Kind == RangedItemKind.Bolts) && facts.ThrustDamage > 100)
            {
                return false;
            }

            return true;
        }

        private static RangedWeaponClass ExpectedWeaponClass(RangedItemKind kind)
        {
            switch (kind)
            {
                case RangedItemKind.Bow:
                    return RangedWeaponClass.Bow;
                case RangedItemKind.Crossbow:
                    return RangedWeaponClass.Crossbow;
                case RangedItemKind.Arrows:
                    return RangedWeaponClass.Arrow;
                case RangedItemKind.Bolts:
                    return RangedWeaponClass.Bolt;
                default:
                    return RangedWeaponClass.Other;
            }
        }
    }
}
