using TaleWorlds.Core;
using TaleWorlds.Localization;

namespace ItemMountedTooltip157
{
    internal static class MountedTooltipText
    {
        private static readonly TextObject LabelText = new TextObject("{=mounted157Label}Mounted:");
        private static readonly TextObject YesText = new TextObject("{=mounted157Yes}yes");
        private static readonly TextObject NoText = new TextObject("{=mounted157No}no");
        private static readonly TextObject FootOnlyText = new TextObject("{=mounted157FootOnly}on foot only");
        private static readonly TextObject MountedOnlyText = new TextObject("{=mounted157MountedOnly}mounted only");
        private static readonly TextObject NoShieldText = new TextObject("{=mounted157NoShield}requires a free left hand");

        private static readonly TextObject PikeText = new TextObject("{=mounted157ReasonPike}pike");
        private static readonly TextObject BracingText = new TextObject("{=mounted157ReasonBracing}bracing");
        private static readonly TextObject LongBowText = new TextObject("{=mounted157ReasonLongBow}long bow");
        private static readonly TextObject ThrownPolearmText = new TextObject("{=mounted157ReasonThrownPolearm}thrown polearm");
        private static readonly TextObject CouchText = new TextObject("{=mounted157ReasonCouch}couched lance");
        private static readonly TextObject DaggerText = new TextObject("{=mounted157ReasonDagger}dagger");

        private static readonly IMountedTooltipLabels Labels = new LabelsImpl();

        internal static string Label
        {
            get { return Resolve(LabelText, "Mounted:"); }
        }

        internal static string Get(ItemObject item)
        {
            return MountedTooltipComposer.Compose(MountedUsageResolver.Evaluate(item), Labels);
        }

        private static string Resolve(TextObject text, string fallback)
        {
            string value = text.ToString();
            return string.IsNullOrEmpty(value) ? fallback : value;
        }

        private sealed class LabelsImpl : IMountedTooltipLabels
        {
            public string Yes
            {
                get { return Resolve(YesText, "yes"); }
            }

            public string No
            {
                get { return Resolve(NoText, "no"); }
            }

            public string FootOnly
            {
                get { return Resolve(FootOnlyText, "on foot only"); }
            }

            public string MountedOnly
            {
                get { return Resolve(MountedOnlyText, "mounted only"); }
            }

            public string NoShield
            {
                get { return Resolve(NoShieldText, "requires a free left hand"); }
            }

            public string Reason(string usageSetId)
            {
                switch (usageSetId)
                {
                    case "polearm_pike":
                        return Resolve(PikeText, "pike");
                    case "polearm_bracing":
                        return Resolve(BracingText, "bracing");
                    case "long_bow":
                        return Resolve(LongBowText, "long bow");
                    case "polearm_thrown":
                        return Resolve(ThrownPolearmText, "thrown polearm");
                    case "polearm_couch":
                        return Resolve(CouchText, "couched lance");
                    case "onehanded_shield_dagger":
                        return Resolve(DaggerText, "dagger");
                    default:
                        return null;
                }
            }
        }
    }
}
