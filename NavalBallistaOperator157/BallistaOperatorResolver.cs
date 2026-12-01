using System;
using System.Collections.Generic;
using System.Linq;

namespace NavalBallistaOperator157
{
    /// <summary>
    /// Pure candidate record used by the resolver. No game types.
    /// </summary>
    internal sealed class OperatorCandidate
    {
        public string HeroId;
        public int Engineering;
        public int Mariner;
        public bool IsPlayer;
        public bool IsMainHero;

        public int Score => Engineering + Mariner;
    }

    /// <summary>
    /// Pure slot record used by the resolver. No game types.
    /// </summary>
    internal sealed class OperatorSlot
    {
        public int ShipKey;
        public bool NoOperator;
        public string ManualHeroId;
        public bool ManualIsPlayer;
        public string RememberedHeroId;
        public string AssignedHeroId;
        public bool AssignedIsPlayer;

        public bool HasManual => ManualIsPlayer || !string.IsNullOrEmpty(ManualHeroId);
        public bool HasAssignment => AssignedIsPlayer || !string.IsNullOrEmpty(AssignedHeroId);
    }

    /// <summary>
    /// Deterministic three-pass resolver. Manual assignment wins over remembered,
    /// remembered wins over the best free companion.
    /// </summary>
    internal static class BallistaOperatorResolver
    {
        internal static void Resolve(
            IList<OperatorSlot> slots,
            IReadOnlyList<OperatorCandidate> candidates,
            Func<int, string> getRememberedHeroId,
            Action<OperatorSlot, OperatorCandidate> assignAuto)
        {
            if (slots == null)
            {
                return;
            }

            var reserved = new HashSet<string>(StringComparer.Ordinal);

            // Pass 1: manual assignments reserve their candidates first.
            foreach (var slot in slots)
            {
                if (slot.NoOperator || !slot.HasManual)
                {
                    continue;
                }

                if (slot.ManualIsPlayer)
                {
                    slot.AssignedIsPlayer = true;
                    slot.AssignedHeroId = null;
                    continue;
                }

                var manual = Find(candidates, slot.ManualHeroId);
                if (manual != null)
                {
                    reserved.Add(manual.HeroId);
                }
            }

            // Pass 2: remembered companion operators, one per ship.
            foreach (var slot in slots)
            {
                if (slot.NoOperator || slot.HasManual || slot.AssignedIsPlayer || !string.IsNullOrEmpty(slot.AssignedHeroId))
                {
                    continue;
                }

                string remembered = slot.RememberedHeroId;
                if (string.IsNullOrEmpty(remembered) && getRememberedHeroId != null)
                {
                    remembered = getRememberedHeroId(slot.ShipKey);
                }

                if (string.IsNullOrEmpty(remembered))
                {
                    continue;
                }

                var candidate = Find(candidates, remembered);
                if (candidate == null || reserved.Contains(candidate.HeroId))
                {
                    continue;
                }

                reserved.Add(candidate.HeroId);
                assignAuto(slot, candidate);
            }

            // Pass 3: best free companions fill the remaining ships.
            foreach (var slot in slots)
            {
                if (slot.NoOperator || slot.HasManual || slot.AssignedIsPlayer || !string.IsNullOrEmpty(slot.AssignedHeroId))
                {
                    continue;
                }

                var best = candidates
                    .Where(c => c != null && !c.IsPlayer && !c.IsMainHero && !reserved.Contains(c.HeroId))
                    .OrderByDescending(c => c.Score)
                    .ThenByDescending(c => c.Engineering)
                    .ThenByDescending(c => c.Mariner)
                    .ThenBy(c => c.HeroId, StringComparer.Ordinal)
                    .FirstOrDefault();

                if (best == null)
                {
                    continue;
                }

                reserved.Add(best.HeroId);
                assignAuto(slot, best);
            }
        }

        private static OperatorCandidate Find(IReadOnlyList<OperatorCandidate> candidates, string heroId)
        {
            if (candidates == null || string.IsNullOrEmpty(heroId))
            {
                return null;
            }

            foreach (var candidate in candidates)
            {
                if (candidate != null && string.Equals(candidate.HeroId, heroId, StringComparison.Ordinal))
                {
                    return candidate;
                }
            }

            return null;
        }
    }
}
