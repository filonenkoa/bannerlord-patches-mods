using System;
using HarmonyLib;
using TaleWorlds.MountAndBlade;

namespace ItemMountedTooltip157
{
    /// <summary>
    /// Item Mounted Tooltip for Bannerlord 1.5.7.
    ///
    /// Adds a localized "Mounted" line to weapon tooltips. It covers the
    /// inventory/trade/equipment tooltip (ItemMenuVM) and the generic
    /// ItemObject tooltip used by the Retinues equipment editor, tournament
    /// rewards and smelting. The decision comes from the same item usage set
    /// flags that the engine uses to filter weapons for mounted agents.
    /// </summary>
    public class SubModule : MBSubModuleBase
    {
        internal const string HarmonyId = "com.filonenko.itemmountedtooltip157";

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

                try
                {
                    ItemMenuMountedPatch.Install(_harmony);
                }
                catch (Exception ex)
                {
                    Log.Write("ItemMenu patch installation failed: " + ex);
                }

                try
                {
                    ItemTooltipMountedPatch.Install(_harmony);
                }
                catch (Exception ex)
                {
                    Log.Write("Item tooltip patch installation failed: " + ex);
                }

                Log.Write("Harmony patches installed.");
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
