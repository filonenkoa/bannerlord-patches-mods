using System.Reflection;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Roster;

namespace ReleaseAllPrisoners157
{
    /// <summary>
    /// The party screen keeps a private snapshot of the rosters taken when the
    /// screen opened. Its Reset/Cancel path (PartyScreenData.ResetUsing) clears
    /// and repopulates the real main-party roster from that snapshot. Because
    /// Release All changes the real roster directly, the snapshot must be
    /// updated too; otherwise pressing Reset or Cancel after releasing would
    /// put the released prisoners back into the main party.
    ///
    /// Pending right-to-left transfers already made in the screen are kept in
    /// the snapshot: canceling the screen returns those prisoners to the main
    /// party as before, while prisoners released by the button stay released.
    /// </summary>
    internal static class PartyScreenStateSync
    {
        private static readonly FieldInfo InitialDataField = typeof(PartyScreenLogic).GetField(
            "_initialData",
            BindingFlags.Instance | BindingFlags.NonPublic);

        internal static void CommitRightPrisonerRelease(PartyScreenLogic logic)
        {
            if (logic == null)
            {
                return;
            }

            var initialData = InitialDataField?.GetValue(logic) as PartyScreenData;
            if (initialData == null)
            {
                Log.Write("initial party screen snapshot not found; Cancel/Reset may restore released prisoners.");
                return;
            }

            TroopRoster initialRightPrisoners = initialData.RightPrisonerRoster;
            if (initialRightPrisoners == null)
            {
                Log.Write("initial prisoner snapshot is null; Cancel/Reset may restore released prisoners.");
                return;
            }

            TroopRoster currentRightPrisoners = logic.GetRoster(
                PartyScreenLogic.PartyRosterSide.Right,
                PartyScreenLogic.TroopType.Prisoner);
            TroopRoster pendingLeftPrisoners = logic.GetRoster(
                PartyScreenLogic.PartyRosterSide.Left,
                PartyScreenLogic.TroopType.Prisoner);

            initialRightPrisoners.Clear();

            // What remains in the main party after the release. If the player
            // cancels, this is what the roster must be restored to.
            AppendRoster(currentRightPrisoners, initialRightPrisoners);

            // Prisoners queued on the left were never part of the release; cancel
            // must still return them to the main party. In a normal one-party
            // screen this roster is normally empty.
            if (pendingLeftPrisoners != null && !ReferenceEquals(pendingLeftPrisoners, currentRightPrisoners))
            {
                AppendRoster(pendingLeftPrisoners, initialRightPrisoners);
            }
        }

        private static void AppendRoster(TroopRoster source, TroopRoster destination)
        {
            if (source == null)
            {
                return;
            }

            for (int i = 0; i < source.Count; i++)
            {
                TroopRosterElement element = source.GetElementCopyAtIndex(i);
                if (element.Character == null || element.Number <= 0)
                {
                    continue;
                }

                destination.AddToCounts(
                    element.Character,
                    element.Number,
                    false,
                    element.WoundedNumber,
                    element.Xp);
            }
        }
    }
}
