using TaleWorlds.Core;
using TaleWorlds.Localization;

namespace ItemCultureTooltip157
{
    internal static class CultureTooltipText
    {
        private const string NeutralCultureId = "neutral_culture";

        private static readonly TextObject CultureLabel = new TextObject("{=K6GYskvJ}Culture:");
        private static readonly TextObject NoCulture = new TextObject("{=culture157NoCulture}No culture");
        private static readonly TextObject Neutral = new TextObject("{=3PzgpFGq}Neutral");

        internal static string Label
        {
            get { return Resolve(CultureLabel, "Culture:"); }
        }

        internal static bool IsEquipment(ItemObject item)
        {
            if (item == null)
            {
                return false;
            }

            switch (item.Type)
            {
                case ItemObject.ItemTypeEnum.Horse:
                case ItemObject.ItemTypeEnum.OneHandedWeapon:
                case ItemObject.ItemTypeEnum.TwoHandedWeapon:
                case ItemObject.ItemTypeEnum.Polearm:
                case ItemObject.ItemTypeEnum.Arrows:
                case ItemObject.ItemTypeEnum.Bolts:
                case ItemObject.ItemTypeEnum.SlingStones:
                case ItemObject.ItemTypeEnum.Shield:
                case ItemObject.ItemTypeEnum.Bow:
                case ItemObject.ItemTypeEnum.Crossbow:
                case ItemObject.ItemTypeEnum.Sling:
                case ItemObject.ItemTypeEnum.Thrown:
                case ItemObject.ItemTypeEnum.HeadArmor:
                case ItemObject.ItemTypeEnum.BodyArmor:
                case ItemObject.ItemTypeEnum.LegArmor:
                case ItemObject.ItemTypeEnum.HandArmor:
                case ItemObject.ItemTypeEnum.Pistol:
                case ItemObject.ItemTypeEnum.Musket:
                case ItemObject.ItemTypeEnum.Bullets:
                case ItemObject.ItemTypeEnum.ChestArmor:
                case ItemObject.ItemTypeEnum.Cape:
                case ItemObject.ItemTypeEnum.HorseHarness:
                    return true;
                default:
                    return false;
            }
        }

        internal static string Get(ItemObject item)
        {
            if (item == null)
            {
                return Resolve(NoCulture, "No culture");
            }

            BasicCultureObject culture = item.Culture;
            if (culture == null)
            {
                return Resolve(NoCulture, "No culture");
            }

            if (culture.StringId == NeutralCultureId)
            {
                return Resolve(Neutral, "Neutral");
            }

            if (culture.Name != null)
            {
                string name = culture.Name.ToString();
                if (!string.IsNullOrEmpty(name))
                {
                    return name;
                }
            }

            if (!string.IsNullOrEmpty(culture.StringId))
            {
                return culture.StringId;
            }

            return Resolve(NoCulture, "No culture");
        }

        private static string Resolve(TextObject text, string fallback)
        {
            string value = text.ToString();
            return string.IsNullOrEmpty(value) ? fallback : value;
        }
    }
}
