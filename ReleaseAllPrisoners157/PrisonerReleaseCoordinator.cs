using System.Collections.Generic;

namespace ReleaseAllPrisoners157
{
    internal interface IPrisonerReleaseActions<T>
        where T : class
    {
        void ReleaseHero(T troop, int relationBonus);

        void RemoveRegularTroops(T troop, int number, int woundedNumber);

        void AnnounceReleased(IReadOnlyList<PrisonerReleaseEntry<T>> releasedPrisoners);
    }

    internal sealed class PrisonerReleaseSummary
    {
        internal PrisonerReleaseSummary(int heroCount, int regularCount)
        {
            HeroCount = heroCount;
            RegularCount = regularCount;
        }

        internal int HeroCount { get; }

        internal int RegularCount { get; }

        internal int TotalCount => HeroCount + RegularCount;

        internal bool AnyReleased => TotalCount > 0;
    }

    /// <summary>
    /// Applies the same release rules the party-screen conversation uses: each
    /// hero is released by choice (with the +4 relation bonus), regular troops
    /// are removed from the roster including their wounded, and the campaign is
    /// told once, after everything, through OnPrisonerReleased.
    /// </summary>
    internal static class PrisonerReleaseCoordinator
    {
        internal const int RelationBonus = 4;

        internal static PrisonerReleaseSummary Release<T>(
            IReadOnlyList<PrisonerReleaseEntry<T>> entries,
            IPrisonerReleaseActions<T> actions)
            where T : class
        {
            if (entries == null || entries.Count == 0 || actions == null)
            {
                return new PrisonerReleaseSummary(0, 0);
            }

            var released = new List<PrisonerReleaseEntry<T>>(entries.Count);
            int heroCount = 0;
            int regularCount = 0;

            for (int i = 0; i < entries.Count; i++)
            {
                PrisonerReleaseEntry<T> entry = entries[i];
                if (entry == null || entry.Number <= 0)
                {
                    continue;
                }

                if (entry.IsHero)
                {
                    actions.ReleaseHero(entry.Troop, RelationBonus);
                    heroCount++;
                }
                else
                {
                    actions.RemoveRegularTroops(entry.Troop, entry.Number, entry.WoundedNumber);
                    regularCount += entry.Number;
                }

                released.Add(entry);
            }

            if (released.Count > 0)
            {
                actions.AnnounceReleased(released);
            }

            return new PrisonerReleaseSummary(heroCount, regularCount);
        }
    }
}
