using System;
using TaleWorlds.CampaignSystem.ViewModelCollection.ClanManagement;

namespace CharacterRenamer157
{
    /// <summary>
    /// Harmony postfix for ClanLordItemVM's constructor.
    ///
    /// Vanilla computes IsFamilyMember as "is a clan lord":
    ///     IsFamilyMember = Hero.MainHero.Clan.AliveLords.Contains(_hero);
    /// That single flag drives the visibility and enabled state of the
    /// "Change Name" button on the clan member detail panel in the Clan
    /// Management screen (the screen opened with the Character hotkey).
    /// As a result, vanilla only lets you rename clan lords - far-away family
    /// members and companions cannot be renamed.
    ///
    /// This postfix forces IsFamilyMember = true for every member, so the
    /// vanilla Change Name button is visible and enabled for everyone. The
    /// rename itself still goes through the vanilla flow:
    /// ExecuteRename() -> text inquiry dialog -> OnNamingHeroOver() ->
    /// Hero.SetName(). This patch does not touch that flow at all.
    ///
    /// IsFamilyMember is used for nothing else in the vanilla clan UI
    /// (verified in the auto-generated screen code: it only feeds the
    /// Change Name button's Enabled / Visible state).
    /// </summary>
    internal static class RenameButtonPatch
    {
        public static void ForceButtonVisible(ClanLordItemVM __instance)
        {
            try
            {
                if (__instance == null)
                {
                    return;
                }

                if (!__instance.IsFamilyMember)
                {
                    __instance.IsFamilyMember = true;
                }
            }
            catch
            {
                // Never let the patch break the member list.
            }
        }
    }
}
