using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Actions;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Party.PartyComponents;
using TaleWorlds.Core;
using TaleWorlds.Library;
using TaleWorlds.MountAndBlade;

namespace WarSailsCrashFix
{
    /// <summary>
    /// War Sails Naval Battle Crash Fix for Bannerlord 1.5.7.
    ///
    /// The War Sails quest "Set Sail and Escort the Fortune Seekers" destroys its special bandit party
    /// again in the retry menu's on_init, after the party was already destroyed when the naval battle
    /// ended. Vanilla party destruction has no idempotency guard, so the second pass reaches
    /// WarPartyComponent.OnFinalize() with the Clan that the first pass had already nulled, and the
    /// game dies with a NullReferenceException right at the end of that battle.
    ///
    /// This module only removes such duplicate teardown calls. Nothing else about parties, quests or
    /// battles is changed, and no behavior is added.
    /// </summary>
    public class SubModule : MBSubModuleBase
    {
        private const string HarmonyId = "com.warsails.crashfix.partydestroy";

        private static bool _patchesApplied;

        // OnSubModuleLoad() is the earliest hook that runs once TaleWorlds.CampaignSystem and the
        // Harmony module (a hard dependency) are both loaded, so the guards are in place long before
        // any campaign code can destroy a party.
        protected override void OnSubModuleLoad()
        {
            base.OnSubModuleLoad();

            if (_patchesApplied)
            {
                return;
            }

            try
            {
                Harmony harmony = new Harmony(HarmonyId);

                TryPatch(
                    harmony,
                    AccessTools.Method(typeof(DestroyPartyAction), "ApplyInternal", new[] { typeof(PartyBase), typeof(MobileParty) }),
                    AccessTools.Method(typeof(DestroyPartyActionPatches), "Prefix"));

                TryPatch(
                    harmony,
                    AccessTools.Method(typeof(MobileParty), "RemoveParty", new Type[] { }),
                    AccessTools.Method(typeof(MobilePartyPatches), "Prefix"));

                TryPatch(
                    harmony,
                    AccessTools.Method(typeof(WarPartyComponent), "OnFinalize"),
                    AccessTools.Method(typeof(WarPartyComponentPatches), "Prefix"));

                _patchesApplied = true;
            }
            catch (Exception ex)
            {
                ReportFailure("Could not install the crash guard: " + ex.Message);
            }
        }

        protected override void OnSubModuleUnloaded()
        {
            base.OnSubModuleUnloaded();

            if (!_patchesApplied)
            {
                return;
            }

            try
            {
                new Harmony(HarmonyId).UnpatchAll(HarmonyId);
                _patchesApplied = false;
            }
            catch
            {
                // Unpatching only matters when the module is disabled mid-session.
            }
        }

        private static void TryPatch(Harmony harmony, MethodBase target, MethodInfo prefix)
        {
            if (target == null)
            {
                ReportFailure("A game method this fix needs is missing in this game version.");
                return;
            }

            if (prefix == null)
            {
                ReportFailure("A guard method of this mod could not be found.");
                return;
            }

            try
            {
                harmony.Patch(target, new HarmonyMethod(prefix));
            }
            catch (Exception ex)
            {
                ReportFailure(string.Format("Could not guard {0}.{1}: {2}", target.DeclaringType.Name, target.Name, ex.Message));
            }
        }

        private static void ReportFailure(string text)
        {
            try
            {
                InformationManager.DisplayMessage(new InformationMessage("[War Sails Fix] " + text, Colors.Red));
            }
            catch
            {
                // Nothing else to do if the message system is not available yet.
            }
        }
    }

    /// <summary>
    /// One notification per reported situation, so a guard can never flood the notification area.
    /// </summary>
    internal static class Guard
    {
        private static readonly HashSet<string> ReportedKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private static readonly object Sync = new object();

        internal static void Report(string key, string message)
        {
            try
            {
                lock (Sync)
                {
                    if (!ReportedKeys.Add(key))
                    {
                        return;
                    }
                }

                InformationManager.DisplayMessage(new InformationMessage(message, Colors.Cyan));
            }
            catch
            {
                // The notification is cosmetic; the guard decision itself already happened.
            }
        }
    }

    /// <summary>
    /// Primary fix, on DestroyPartyAction.ApplyInternal. Vanilla logs "Trying to destroy an inactive
    /// party with id: ...", asserts, and then destroys the party a second time anyway, which is what
    /// crashes the game. A party that is not active has already been fully removed, so the duplicate
    /// call has nothing left to do.
    /// </summary>
    internal static class DestroyPartyActionPatches
    {
        internal static bool Prefix(PartyBase destroyerParty, MobileParty destroyedParty)
        {
            if (destroyedParty == null)
            {
                return false;
            }

            if (destroyedParty == MobileParty.MainParty || destroyedParty.IsActive)
            {
                return true;
            }

            Guard.Report(
                "destroy:" + (destroyedParty.StringId ?? string.Empty),
                string.Format(
                    "[War Sails Fix] A quest tried to destroy the party '{0}' a second time. The duplicate call was skipped, so the game did not crash.",
                    destroyedParty.Name));

            return false;
        }
    }

    /// <summary>
    /// Second layer, on MobileParty.RemoveParty: covers callers that reach the removal directly
    /// instead of through DestroyPartyAction. RemoveParty() clears IsActive on its first statement,
    /// so an inactive party here means the teardown already ran once.
    /// </summary>
    internal static class MobilePartyPatches
    {
        internal static bool Prefix(MobileParty __instance)
        {
            if (__instance == null || !__instance.IsActive)
            {
                return false;
            }

            return true;
        }
    }

    /// <summary>
    /// Last-resort net for the exact crashing instruction: WarPartyComponent.OnFinalize() is
    /// Clan.OnWarPartyRemoved(this), and Clan reads MobileParty.ActualClan, which the first teardown
    /// already set to null.
    /// </summary>
    internal static class WarPartyComponentPatches
    {
        internal static bool Prefix(WarPartyComponent __instance)
        {
            if (__instance == null)
            {
                return false;
            }

            MobileParty mobileParty = __instance.MobileParty;
            if (mobileParty == null || mobileParty.ActualClan == null)
            {
                Guard.Report(
                    "finalize:" + (mobileParty == null ? string.Empty : mobileParty.StringId ?? string.Empty),
                    string.Format(
                        "[War Sails Fix] Blocked a repeated teardown of the party '{0}' after its clan was already cleared.",
                        mobileParty == null ? "unknown" : mobileParty.Name));

                return false;
            }

            return true;
        }
    }
}
