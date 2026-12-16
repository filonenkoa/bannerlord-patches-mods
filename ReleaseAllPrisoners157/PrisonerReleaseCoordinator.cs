using System.Collections.Generic;

namespace ReleaseAllPrisoners157
{
    internal interface IPrisonerReleaseActions<T>
        where T : class
    {
        void ReleaseHero(T troop, int letGoBaseRelation);

        void AnnounceReleased(IReadOnlyList<PrisonerReleaseEntry<T>> releasedPrisoners);
    }

    internal sealed class PrisonerReleaseSummary
    {
        internal PrisonerReleaseSummary(int heroCount)
        {
            HeroCount = heroCount;
        }

        internal int HeroCount { get; }

        internal int TotalCount => HeroCount;

        internal bool AnyReleased => HeroCount > 0;
    }

    /// <summary>
    /// Applies the release-all rule: only named (hero) prisoners are released,
    /// using the vanilla let-go base relation input. Regular soldier prisoners
    /// are never touched by this coordinator. The campaign is told once, after
    /// all hero releases, through OnPrisonerReleased with only released heroes.
    /// </summary>
    internal static class PrisonerReleaseCoordinator
    {
        // Vanilla LordConversationsCampaignBehavior's let-go consequence passes
        // 4 to ChangeRelationAction.ApplyPlayerRelation. That action then runs
        // DiplomacyModel.GetEffectiveRelationChange, so 4 is a base input, not
        // a flat final gain: Charm skill, perks and traits scale it.
        internal const int LetGoBaseRelation = 4;

        internal static PrisonerReleaseSummary Release<T>(
            IReadOnlyList<PrisonerReleaseEntry<T>> entries,
            IPrisonerReleaseActions<T> actions)
            where T : class
        {
            if (entries == null || entries.Count == 0 || actions == null)
            {
                return new PrisonerReleaseSummary(0);
            }

            var released = new List<PrisonerReleaseEntry<T>>(entries.Count);
            int heroCount = 0;

            for (int i = 0; i < entries.Count; i++)
            {
                PrisonerReleaseEntry<T> entry = entries[i];
                if (entry == null || entry.Number <= 0 || !entry.IsHero)
                {
                    continue;
                }

                actions.ReleaseHero(entry.Troop, LetGoBaseRelation);
                heroCount++;
                released.Add(entry);
            }

            if (released.Count > 0)
            {
                actions.AnnounceReleased(released);
            }

            return new PrisonerReleaseSummary(heroCount);
        }
    }
}
