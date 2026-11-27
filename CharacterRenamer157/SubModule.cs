using System;
using System.Reflection;
using System.Collections.Generic;
using HarmonyLib;
using TaleWorlds.Engine.GauntletUI;
using TaleWorlds.MountAndBlade;

namespace CharacterRenamer157
{
    /// <summary>
    /// Character Renamer for Bannerlord 1.5.7.
    ///
    /// Injects a clickable "Rename" button into the Character Developer screen
    /// (the "Character [C]" menu). The button opens the same vanilla text inquiry
    /// the vanilla clan screen uses ("Change Name"), so the rename is validated
    /// and applied by the game's own code.
    ///
    /// The vanilla screen has no rename affordance, so the button is injected at
    /// runtime into the generated widget tree (see RenameButtonInjector.cs).
    /// </summary>
    public class SubModule : MBSubModuleBase
    {
        private const string HarmonyId = "com.filonenko.characterrenamer.characterdeveloper";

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
                        postfix: new HarmonyMethod(typeof(RenameButtonInjector), nameof(RenameButtonInjector.PostfixOnActivate)));
                }

                var onDeactivate = AccessTools.Method(typeof(GauntletLayer), "OnDeactivate", new Type[] { });
                if (onDeactivate != null)
                {
                    harmony.Patch(
                        onDeactivate,
                        postfix: new HarmonyMethod(typeof(RenameButtonInjector), nameof(RenameButtonInjector.PostfixOnDeactivate)));
                }

                var onResourceRefreshEnd = AccessTools.Method(
                    typeof(GauntletLayer),
                    "OnResourceRefreshEnd",
                    new Type[] { typeof(List<GauntletMovieIdentifier>) });
                if (onResourceRefreshEnd != null)
                {
                    harmony.Patch(
                        onResourceRefreshEnd,
                        postfix: new HarmonyMethod(typeof(RenameButtonInjector), nameof(RenameButtonInjector.PostfixOnResourceRefreshEnd)));
                }

                Log.Write("patched GauntletLayer so the Character Developer screen shows a Rename button.");
            }
            catch (Exception ex)
            {
                Log.Write("patches did not apply: " + ex);
            }
        }
    }
}
