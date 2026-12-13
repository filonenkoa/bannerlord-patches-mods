using System.Collections.Generic;
using System.Text;

namespace ItemMountedTooltip157
{
    internal interface IMountedTooltipLabels
    {
        string Yes { get; }
        string No { get; }
        string FootOnly { get; }
        string MountedOnly { get; }
        string NoShield { get; }
        string Reason(string usageSetId);
    }

    internal static class MountedTooltipComposer
    {
        internal static string Compose(MountedUseResult result, IMountedTooltipLabels labels)
        {
            switch (result.Kind)
            {
                case MountedUseKind.Both:
                    return labels.Yes + Qualifiers(labels, false, result.RequiresNoShield);

                case MountedUseKind.FootOnly:
                    return labels.No + DashReason(labels, result) + Qualifiers(labels, true, result.RequiresNoShield);

                case MountedUseKind.MountedOnly:
                    return labels.MountedOnly + ParenthesizedReason(labels, result) + Qualifiers(labels, false, result.RequiresNoShield);

                default:
                    return null;
            }
        }

        private static string DashReason(IMountedTooltipLabels labels, MountedUseResult result)
        {
            string reason = Reason(labels, result);
            return string.IsNullOrEmpty(reason) ? string.Empty : " \u2014 " + reason;
        }

        private static string ParenthesizedReason(IMountedTooltipLabels labels, MountedUseResult result)
        {
            string reason = Reason(labels, result);
            return string.IsNullOrEmpty(reason) ? string.Empty : " (" + reason + ")";
        }

        private static string Reason(IMountedTooltipLabels labels, MountedUseResult result)
        {
            if (string.IsNullOrEmpty(result.ReasonSetId))
            {
                return string.Empty;
            }

            string reason = labels.Reason(result.ReasonSetId);
            return string.IsNullOrEmpty(reason) ? string.Empty : reason;
        }

        private static string Qualifiers(IMountedTooltipLabels labels, bool footOnly, bool noShield)
        {
            var parts = new List<string>();

            if (footOnly)
            {
                parts.Add(labels.FootOnly);
            }

            if (noShield)
            {
                parts.Add(labels.NoShield);
            }

            if (parts.Count == 0)
            {
                return string.Empty;
            }

            var builder = new StringBuilder(" (");
            for (int i = 0; i < parts.Count; i++)
            {
                if (i > 0)
                {
                    builder.Append(", ");
                }

                builder.Append(parts[i]);
            }

            builder.Append(')');
            return builder.ToString();
        }
    }
}
