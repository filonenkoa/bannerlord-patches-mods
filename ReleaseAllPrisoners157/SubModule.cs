using System;
using System.Collections.Generic;
using HarmonyLib;
using TaleWorlds.Engine.GauntletUI;
using TaleWorlds.MountAndBlade;

namespace ReleaseAllPrisoners157
{
    /// <summary>
    /// Release All Prisoners for Bannerlord 1.5.7.
    ///
    /// Adds one button to the normal party screen that releases every named
    /// (hero) prisoner in the main party, using the same captivity and relation
    /// actions as the vanilla party-screen "let go" conversation. Regular
    /// soldier prisoners are left untouched. The vanilla screen has no
    /// release-all affordance, so the button is injected at runtime into the
    /// generated widget tree (see PartyScreenButtonInjector.cs).
    /// </summary>
    public class SubModule : MBSubModuleBase
    {
        private const string HarmonyId = "com.filonenko.releaseallprisoners.partyscreen";

        private static bool _patchesApplied;

        protected override void OnSubModuleLoad()
        {
            base.OnSubModuleLoad();

            if (_patchesApplied)
            {
                return;
            }

            _patchesApplied = true;

            try
            {
                ApplyPatches();
            }
            catch (Exception ex)
            {
                Log.Write("load failed: " + ex);
            }
        }

        private static void ApplyPatches()
        {
            try
            {
                Harmony harmony = new Harmony(HarmonyId);

                var onActivate = AccessTools.Method(typeof(GauntletLayer), "OnActivate", new Type[] { });
                if (onActivate != null)
                {
                    harmony.Patch(
                        onActivate,
                        postfix: new HarmonyMethod(
                            typeof(PartyScreenButtonInjector),
                            nameof(PartyScreenButtonInjector.PostfixOnActivate)));
                }

                var onDeactivate = AccessTools.Method(typeof(GauntletLayer), "OnDeactivate", new Type[] { });
                if (onDeactivate != null)
                {
                    harmony.Patch(
                        onDeactivate,
                        postfix: new HarmonyMethod(
                            typeof(PartyScreenButtonInjector),
                            nameof(PartyScreenButtonInjector.PostfixOnDeactivate)));
                }

                var onResourceRefreshEnd = AccessTools.Method(
                    typeof(GauntletLayer),
                    "OnResourceRefreshEnd",
                    new Type[] { typeof(List<GauntletMovieIdentifier>) });
                if (onResourceRefreshEnd != null)
                {
                    harmony.Patch(
                        onResourceRefreshEnd,
                        postfix: new HarmonyMethod(
                            typeof(PartyScreenButtonInjector),
                            nameof(PartyScreenButtonInjector.PostfixOnResourceRefreshEnd)));
                }

                Log.Write("patched GauntletLayer so the party screen shows a Release All button.");
            }
            catch (Exception ex)
            {
                Log.Write("patches did not apply: " + ex);
            }
        }
    }
}
