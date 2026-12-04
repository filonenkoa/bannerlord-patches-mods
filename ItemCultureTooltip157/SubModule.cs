using System;
using HarmonyLib;
using TaleWorlds.MountAndBlade;

namespace ItemCultureTooltip157
{
    /// <summary>
    /// Item Culture Tooltip for Bannerlord 1.5.7.
    ///
    /// Adds a localized "Culture" line to item tooltips for weapons, armor,
    /// horses and horse harnesses. It covers the inventory/trade tooltip
    /// (ItemMenuVM) and the generic ItemObject tooltip used by the Retinues
    /// equipment editor, tournament rewards and smelting.
    /// </summary>
    public class SubModule : MBSubModuleBase
    {
        internal const string HarmonyId = "com.filonenko.itemculturetooltip157";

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
                    ItemMenuCulturePatch.Install(_harmony);
                }
                catch (Exception ex)
                {
                    Log.Write("ItemMenu patch installation failed: " + ex);
                }

                try
                {
                    ItemTooltipCulturePatch.Install(_harmony);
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
