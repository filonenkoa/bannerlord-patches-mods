using System;
using System.Collections.Generic;

namespace ReleaseAllPrisoners157
{
    internal static class Program
    {
        private static int _failures;

        internal static int Main()
        {
            Run("passes the vanilla let-go base relation for heroes", TestHeroesReleasedWithRelation);
            Run("removes regular troops including wounded", TestRegularsRemovedIncludingWounded);
            Run("empty roster is a no-op", TestEmptyRosterNoOp);
            Run("batch release event fires once with every prisoner", TestAnnounceOnceWithAll);
            Run("zero-count entries are ignored", TestZeroCountIgnored);
            Run("gate accepts only the main party normal screen", TestGate);

            Console.WriteLine(_failures == 0 ? "ALL PASS" : _failures + " FAILURE(S)");
            return _failures == 0 ? 0 : 1;
        }

        private static void Run(string name, Action test)
        {
            try
            {
                test();
                Console.WriteLine("PASS: " + name);
            }
            catch (Exception ex)
            {
                _failures++;
                Console.WriteLine("FAIL: " + name + " -> " + ex.Message);
            }
        }

        private static void TestHeroesReleasedWithRelation()
        {
            var actions = new FakeActions();
            var entries = new[]
            {
                Entry("lord_a", isHero: true, number: 1),
                Entry("lord_b", isHero: true, number: 1)
            };

            PrisonerReleaseSummary summary = PrisonerReleaseCoordinator.Release(entries, actions);

            AssertEqual(2, actions.HeroReleases.Count, "hero release count");
            AssertEqual("lord_a:4", actions.HeroReleases[0], "first hero relation");
            AssertEqual("lord_b:4", actions.HeroReleases[1], "second hero relation");
            AssertEqual(2, summary.HeroCount, "summary heroes");
            AssertEqual(0, summary.RegularCount, "summary regulars");
            AssertEqual(2, summary.TotalCount, "summary total");
            Assert(summary.AnyReleased, "summary says something was released");
        }

        private static void TestRegularsRemovedIncludingWounded()
        {
            var actions = new FakeActions();
            var entries = new[]
            {
                Entry("looter", isHero: false, number: 5, woundedNumber: 2)
            };

            PrisonerReleaseSummary summary = PrisonerReleaseCoordinator.Release(entries, actions);

            AssertEqual(1, actions.TroopRemovals.Count, "troop removal count");
            AssertEqual("looter:5:2", actions.TroopRemovals[0], "removal includes wounded");
            AssertEqual(0, summary.HeroCount, "summary heroes");
            AssertEqual(5, summary.RegularCount, "summary regulars");
            AssertEqual(5, summary.TotalCount, "summary total");
        }

        private static void TestEmptyRosterNoOp()
        {
            var actions = new FakeActions();

            PrisonerReleaseSummary summary = PrisonerReleaseCoordinator.Release(
                new PrisonerReleaseEntry<string>[0],
                actions);
            PrisonerReleaseCoordinator.Release<string>(null, actions);

            AssertEqual(0, actions.TotalCalls, "no actions for an empty roster");
            AssertEqual(0, summary.TotalCount, "summary total");
            Assert(!summary.AnyReleased, "nothing released");
        }

        private static void TestAnnounceOnceWithAll()
        {
            var actions = new FakeActions();
            var entries = new[]
            {
                Entry("lord_a", isHero: true, number: 1),
                Entry("looter", isHero: false, number: 3, woundedNumber: 1),
                Entry("lord_b", isHero: true, number: 1)
            };

            PrisonerReleaseSummary summary = PrisonerReleaseCoordinator.Release(entries, actions);

            AssertEqual(1, actions.Announcements.Count, "announcement count");
            AssertEqual("lord_a,looter,lord_b", string.Join(",", actions.Announcements[0]), "announced troops");
            AssertEqual(5, summary.TotalCount, "summary total");
            AssertEqual(3, actions.TotalCalls - 1, "all releases happened before one announcement");
        }

        private static void TestZeroCountIgnored()
        {
            var actions = new FakeActions();
            var entries = new[]
            {
                Entry("empty_lord", isHero: true, number: 0),
                Entry("empty_looter", isHero: false, number: 0)
            };

            PrisonerReleaseSummary summary = PrisonerReleaseCoordinator.Release(entries, actions);

            AssertEqual(0, actions.TotalCalls, "no actions for zero counts");
            Assert(!summary.AnyReleased, "nothing released");
        }

        private static void TestGate()
        {
            Assert(
                PrisonerReleaseGate.IsEligibleScreen(
                    isPartyScreenActive: true,
                    isNormalMode: true,
                    isMainPartyOnlyScreen: true,
                    mainPartyPrisonRosterMatches: true),
                "main party normal screen is eligible");

            Assert(
                !PrisonerReleaseGate.IsEligibleScreen(
                    isPartyScreenActive: false,
                    isNormalMode: true,
                    isMainPartyOnlyScreen: true,
                    mainPartyPrisonRosterMatches: true),
                "inactive party screen is rejected");

            Assert(
                !PrisonerReleaseGate.IsEligibleScreen(
                    isPartyScreenActive: true,
                    isNormalMode: false,
                    isMainPartyOnlyScreen: true,
                    mainPartyPrisonRosterMatches: true),
                "non-normal party screen is rejected");

            Assert(
                !PrisonerReleaseGate.IsEligibleScreen(
                    isPartyScreenActive: true,
                    isNormalMode: true,
                    isMainPartyOnlyScreen: false,
                    mainPartyPrisonRosterMatches: true),
                "a two-party screen is rejected");

            Assert(
                !PrisonerReleaseGate.IsEligibleScreen(
                    isPartyScreenActive: true,
                    isNormalMode: true,
                    isMainPartyOnlyScreen: true,
                    mainPartyPrisonRosterMatches: false),
                "a different prisoner roster is rejected");
        }

        private static PrisonerReleaseEntry<string> Entry(
            string troop,
            bool isHero,
            int number,
            int woundedNumber = 0)
        {
            return new PrisonerReleaseEntry<string>(troop, isHero, number, woundedNumber);
        }

        private static void Assert(bool condition, string message)
        {
            if (!condition)
            {
                throw new Exception(message);
            }
        }

        private static void AssertEqual<T>(T expected, T actual, string message)
        {
            if (!EqualityComparer<T>.Default.Equals(expected, actual))
            {
                throw new Exception(message + ": expected " + expected + ", got " + actual);
            }
        }

        private sealed class FakeActions : IPrisonerReleaseActions<string>
        {
            internal readonly List<string> HeroReleases = new List<string>();
            internal readonly List<string> TroopRemovals = new List<string>();
            internal readonly List<List<string>> Announcements = new List<List<string>>();

            internal int TotalCalls =>
                HeroReleases.Count + TroopRemovals.Count + Announcements.Count;

            public void ReleaseHero(string troop, int letGoBaseRelation)
            {
                HeroReleases.Add(troop + ":" + letGoBaseRelation);
            }

            public void RemoveRegularTroops(string troop, int number, int woundedNumber)
            {
                TroopRemovals.Add(troop + ":" + number + ":" + woundedNumber);
            }

            public void AnnounceReleased(IReadOnlyList<PrisonerReleaseEntry<string>> released)
            {
                var troops = new List<string>();
                foreach (PrisonerReleaseEntry<string> entry in released)
                {
                    troops.Add(entry.Troop);
                }

                Announcements.Add(troops);
            }
        }
    }
}
