namespace ReleaseAllPrisoners157
{
    /// <summary>
    /// One prisoner stack as read from a party's prison roster. The coordinator
    /// works on this small snapshot so the release rules can be tested without
    /// the game assemblies.
    /// </summary>
    internal sealed class PrisonerReleaseEntry<T>
        where T : class
    {
        internal PrisonerReleaseEntry(T troop, bool isHero, int number)
        {
            Troop = troop;
            IsHero = isHero;
            Number = number;
        }

        internal T Troop { get; }

        internal bool IsHero { get; }

        internal int Number { get; }
    }
}
