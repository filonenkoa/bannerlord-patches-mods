namespace ReleaseAllPrisoners157
{
    /// <summary>
    /// The release-all action belongs to the one-party normal main-party screen
    /// only. Trade, loot and manage screens can also use Normal mode or bind the
    /// main party's prisoner roster, so the gate checks that there is no left
    /// party and that the right prisoner roster is the real main-party roster.
    /// </summary>
    internal static class PrisonerReleaseGate
    {
        internal static bool IsEligibleScreen(
            bool isPartyScreenActive,
            bool isNormalMode,
            bool isMainPartyOnlyScreen,
            bool mainPartyPrisonRosterMatches)
        {
            return isPartyScreenActive
                && isNormalMode
                && isMainPartyOnlyScreen
                && mainPartyPrisonRosterMatches;
        }
    }
}
