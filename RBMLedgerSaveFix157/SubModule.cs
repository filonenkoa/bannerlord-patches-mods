using System;
using HarmonyLib;
using TaleWorlds.MountAndBlade;

namespace RBMLedgerSaveFix157
{
    /// <summary>
    /// RBM Ledger Save Fix for Bannerlord 1.5.7 and RBM Campaign 4.8.2.
    ///
    /// Keeps RBM's packed finance/settlement history strings inside Bannerlord's
    /// per-string save limit so large ledgers do not make the save unloadable.
    /// It does not change gold, economy, ledger totals or any gameplay values.
    /// </summary>
    public class SubModule : MBSubModuleBase
    {
        internal const string HarmonyId = "com.filonenko.rbmledgersavefix157";

        private static bool _patchesApplied;

        private Harmony _harmony;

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
                _harmony = new Harmony(HarmonyId);
                LedgerHistoryPatch.Install(_harmony);
            }
            catch (Exception ex)
            {
                Log.Write("load failed: " + ex);
            }
        }

        protected override void OnSubModuleUnloaded()
        {
            base.OnSubModuleUnloaded();

            try
            {
                _harmony?.UnpatchAll(HarmonyId);
                _patchesApplied = false;
            }
            catch
            {
                // Only meaningful when the module is disabled mid-session.
            }
        }
    }
}
