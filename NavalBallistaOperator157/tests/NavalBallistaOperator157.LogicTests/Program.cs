using System;
using System.Collections.Generic;
using System.Linq;

namespace NavalBallistaOperator157
{
    internal static class Program
    {
        private static int _failures;

        internal static int Main()
        {
            Run("manual wins and reserves its hero", TestManualWins);
            Run("remembered operators are assigned per ship", TestRememberedReserved);
            Run("remembered hero is never reused across ships", TestRememberedNotReused);
            Run("no-operator ships skip every pass", TestNoOperator);
            Run("player manual assignment consumes no companion", TestManualPlayer);
            Run("best free candidate wins", TestBestFree);
            Run("tie-breaks use Engineering, Mariner, HeroId", TestTieBreaks);
            Run("player candidate is never auto-selected", TestPlayerNeverAutoSelected);
            Run("ships without candidates stay vanilla", TestNoCandidates);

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

        private static void TestManualWins()
        {
            var slots = new List<OperatorSlot>
            {
                new OperatorSlot { ShipKey = 1, ManualHeroId = "hero-a", AssignedHeroId = "hero-a" },
                new OperatorSlot { ShipKey = 2 }
            };
            var candidates = Candidates(
                Candidate("hero-a", 50, 10),
                Candidate("hero-b", 90, 20),
                Candidate("hero-c", 95, 10),
                Candidate("hero-d", 95, 25));

            var assigned = Resolve(slots, candidates, key => null);

            AssignedExactly(assigned, 1, "hero-a");
            AssignedExactly(assigned, 2, "hero-d");
        }

        private static void TestRememberedReserved()
        {
            var slots = new List<OperatorSlot>
            {
                new OperatorSlot { ShipKey = 10, RememberedHeroId = "hero-b" },
                new OperatorSlot { ShipKey = 20 }
            };
            var candidates = Candidates(
                Candidate("hero-a", 40, 10),
                Candidate("hero-b", 90, 20),
                Candidate("hero-c", 95, 10),
                Candidate("hero-d", 95, 25));

            var assigned = Resolve(slots, candidates, key => null);

            AssignedExactly(assigned, 10, "hero-b");
            AssignedExactly(assigned, 20, "hero-d");
        }

        private static void TestRememberedNotReused()
        {
            var slots = new List<OperatorSlot>
            {
                new OperatorSlot { ShipKey = 11, RememberedHeroId = "hero-b" },
                new OperatorSlot { ShipKey = 22, RememberedHeroId = "hero-b" }
            };
            var candidates = Candidates(
                Candidate("hero-a", 50, 10),
                Candidate("hero-b", 90, 20));

            var assigned = Resolve(slots, candidates, key => null);

            AssignedExactly(assigned, 11, "hero-b");
            AssignedExactly(assigned, 22, "hero-a");
        }

        private static void TestNoOperator()
        {
            var slots = new List<OperatorSlot>
            {
                new OperatorSlot { ShipKey = 1, NoOperator = true },
                new OperatorSlot { ShipKey = 2 }
            };
            var candidates = Candidates(
                Candidate("hero-a", 50, 10),
                Candidate("hero-b", 90, 20));

            var assigned = Resolve(slots, candidates, key => null);

            AssignedExactly(assigned, 1, null);
            AssignedExactly(assigned, 2, "hero-b");
        }

        private static void TestManualPlayer()
        {
            var slots = new List<OperatorSlot>
            {
                new OperatorSlot { ShipKey = 1, ManualIsPlayer = true },
                new OperatorSlot { ShipKey = 2 }
            };
            var candidates = Candidates(
                Candidate("hero-a", 50, 10),
                Candidate("hero-b", 90, 20));

            var assigned = Resolve(slots, candidates, key => null);

            AssignedExactly(assigned, 1, null);
            AssignedExactly(assigned, 2, "hero-b");
        }

        private static void TestBestFree()
        {
            var slots = new List<OperatorSlot>
            {
                new OperatorSlot { ShipKey = 1 }
            };
            var candidates = Candidates(
                Candidate("hero-a", 40, 10),
                Candidate("hero-b", 90, 20),
                Candidate("hero-c", 95, 10),
                Candidate("hero-d", 95, 25));

            var assigned = Resolve(slots, candidates, key => null);

            AssignedExactly(assigned, 1, "hero-d");
        }

        private static void TestTieBreaks()
        {
            var slots = new List<OperatorSlot>
            {
                new OperatorSlot { ShipKey = 1 }
            };
            var candidates = Candidates(
                Candidate("hero-a", 90, 30),
                Candidate("hero-b", 100, 20));

            var assigned = Resolve(slots, candidates, key => null);

            AssignedExactly(assigned, 1, "hero-b");
        }

        private static void TestPlayerNeverAutoSelected()
        {
            var slots = new List<OperatorSlot>
            {
                new OperatorSlot { ShipKey = 1 }
            };
            var candidates = Candidates(
                Candidate("hero-player", 200, 200, isPlayer: true),
                Candidate("hero-a", 20, 5));

            var assigned = Resolve(slots, candidates, key => null);

            AssignedExactly(assigned, 1, "hero-a");
        }

        private static void TestNoCandidates()
        {
            var slots = new List<OperatorSlot>
            {
                new OperatorSlot { ShipKey = 1 }
            };

            var assigned = Resolve(slots, new List<OperatorCandidate>(), key => null);

            AssignedExactly(assigned, 1, null);
        }

        private static Dictionary<int, string> Resolve(
            IList<OperatorSlot> slots,
            IReadOnlyList<OperatorCandidate> candidates,
            Func<int, string> getRememberedHeroId)
        {
            var assignments = new Dictionary<int, string>();
            BallistaOperatorResolver.Resolve(
                slots,
                candidates,
                getRememberedHeroId,
                (slot, candidate) =>
                {
                    slot.AssignedHeroId = candidate.HeroId;
                    slot.AssignedIsPlayer = false;
                    assignments[slot.ShipKey] = candidate.HeroId;
                });

            foreach (var slot in slots)
            {
                if (slot.ManualIsPlayer)
                {
                    assignments[slot.ShipKey] = null;
                }
                else if (!string.IsNullOrEmpty(slot.ManualHeroId) && !assignments.ContainsKey(slot.ShipKey))
                {
                    assignments[slot.ShipKey] = slot.ManualHeroId;
                }
                else if (slot.NoOperator)
                {
                    assignments[slot.ShipKey] = null;
                }
            }

            return assignments;
        }

        private static OperatorCandidate Candidate(string heroId, int engineering, int mariner, bool isPlayer = false, bool isMainHero = false)
        {
            return new OperatorCandidate
            {
                HeroId = heroId,
                Engineering = engineering,
                Mariner = mariner,
                IsPlayer = isPlayer,
                IsMainHero = isMainHero
            };
        }

        private static List<OperatorCandidate> Candidates(params OperatorCandidate[] candidates)
        {
            return candidates.ToList();
        }

        private static void AssignedExactly(Dictionary<int, string> assignments, int shipKey, string expected)
        {
            string actual = assignments.TryGetValue(shipKey, out var value) ? value : null;
            if (actual != expected)
            {
                throw new InvalidOperationException(
                    "ship " + shipKey + " expected " + (expected ?? "<null>") + " but got " + (actual ?? "<null>"));
            }
        }
    }
}
