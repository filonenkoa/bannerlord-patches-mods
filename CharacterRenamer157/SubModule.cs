using System;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using TaleWorlds.CampaignSystem.ViewModelCollection.ClanManagement;
using TaleWorlds.Core;
using TaleWorlds.MountAndBlade;

namespace CharacterRenamer157
{
    /// <summary>
    /// Makes the vanilla "Change Name" button in the Clan Management screen
    /// (the screen opened by the Character hotkey) work for every clan member,
    /// not just clan lords.
    /// </summary>
    public class SubModule : MBSubModuleBase
    {
        private const string HarmonyId = "com.filonenko.characterrenamer.clanmembers";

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
            Type memberType = typeof(ClanLordItemVM);
            if (memberType == null)
            {
                Log.Write("ClanLordItemVM was not found; the patch was not applied.");
                return;
            }

            ConstructorInfo ctor = memberType.GetConstructors().FirstOrDefault(
                c => c.GetParameters().Length == 6);
            if (ctor == null)
            {
                Log.Write("ClanLordItemVM constructor was not found; the patch was not applied.");
                return;
            }

            Harmony harmony = new Harmony(HarmonyId);
            harmony.Patch(
                ctor,
                postfix: new HarmonyMethod(typeof(RenameButtonPatch), nameof(RenameButtonPatch.ForceButtonVisible)));

            Log.Write("patched ClanLordItemVM constructor so the Change Name button is enabled for every clan member.");
        }
    }
}
