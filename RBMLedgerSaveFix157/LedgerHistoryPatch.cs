using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using HarmonyLib;

namespace RBMLedgerSaveFix157
{
    /// <summary>
    /// Postfix for RBMCampaign.RBMTownLedger.AppendStr. RBM packs its finance and
    /// settlement history as comma-separated columns in one string per series.
    /// Bannerlord save entries store their length as a signed 16-bit value, so a
    /// string above 32767 UTF-8 bytes wraps negative and makes the save unloadable.
    /// This postfix keeps every appended history string below that limit by
    /// replacing the oldest columns with "-", which RBM already uses for an empty
    /// day column, while preserving the column count and newest columns.
    /// </summary>
    internal static class LedgerHistoryPatch
    {
        internal const string TargetTypeName = "RBMCampaign.RBMTownLedger";
        internal const string TargetMethodName = "AppendStr";

        internal static void Install(Harmony harmony)
        {
            Type targetType = AccessTools.TypeByName(TargetTypeName);
            if (targetType == null)
            {
                Log.Write(TargetTypeName + " was not found. Enable RBM and place RBMLedgerSaveFix157 after it, then restart the game.");
                return;
            }

            MethodInfo targetMethod = AccessTools.Method(
                targetType,
                TargetMethodName,
                new[] { typeof(Dictionary<string, string>), typeof(string), typeof(string) });

            if (targetMethod == null)
            {
                Log.Write(TargetTypeName + "." + TargetMethodName + "(Dictionary<string, string>, string, string) was not found; the patch was not applied.");
                return;
            }

            harmony.Patch(
                targetMethod,
                postfix: new HarmonyMethod(typeof(LedgerHistoryPatch), nameof(Postfix)));

            Log.Write("patched " + TargetTypeName + "." + TargetMethodName + ". History strings are capped at "
                + HistoryColumnTrimmer.DefaultMaxUtf8Bytes + " UTF-8 bytes.");
        }

        [HarmonyPostfix]
        private static void Postfix(Dictionary<string, string> __0, string __1)
        {
            try
            {
                if (__0 == null || string.IsNullOrEmpty(__1))
                {
                    return;
                }

                string current;
                if (!__0.TryGetValue(__1, out current) || string.IsNullOrEmpty(current))
                {
                    return;
                }

                int before = Encoding.UTF8.GetByteCount(current);
                if (before <= HistoryColumnTrimmer.DefaultMaxUtf8Bytes)
                {
                    return;
                }

                string trimmed = HistoryColumnTrimmer.TrimToUtf8ByteLimit(current, HistoryColumnTrimmer.DefaultMaxUtf8Bytes);
                if (ReferenceEquals(trimmed, current))
                {
                    return;
                }

                __0[__1] = trimmed;
                int after = Encoding.UTF8.GetByteCount(trimmed);
                Log.Write("trimmed history '" + __1 + "' from " + before + " to " + after + " UTF-8 bytes.");
            }
            catch (Exception ex)
            {
                Log.Write("AppendStr postfix failed: " + ex.Message);
            }
        }
    }
}
