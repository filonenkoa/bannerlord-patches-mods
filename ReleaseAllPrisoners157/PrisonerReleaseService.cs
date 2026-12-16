using System.Collections.Generic;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Actions;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Roster;
using TaleWorlds.Core;

namespace ReleaseAllPrisoners157
{
    /// <summary>
    /// Reads the real main-party prison roster and releases every prisoner.
    /// Each hero is looped through the same two campaign actions that the
    /// vanilla party-screen "let go" conversation consequence performs, without
    /// opening a conversation scene: EndCaptivityAction.ApplyByReleasedByChoice
    /// followed by ChangeRelationAction.ApplyPlayerRelation(hero, 4). The
    /// relation call applies the game's DiplomacyModel scaling (Charm skill,
    /// perks and traits), so its effective gain matches one-by-one release.
    /// Regular troops cannot be released through conversation; they are removed
    /// from the roster with their wounded, and OnPrisonerReleased is raised once.
    /// </summary>
    internal static class PrisonerReleaseService
    {
        internal static PrisonerReleaseSummary ReleaseAll(PartyBase party)
        {
            if (party == null)
            {
                return new PrisonerReleaseSummary(0, 0);
            }

            TroopRoster roster = party.PrisonRoster;
            if (roster == null || roster.Count == 0)
            {
                return new PrisonerReleaseSummary(0, 0);
            }

            // Snapshot before releasing: the per-hero release removes the hero
            // from the roster and the campaign event needs the full list.
            var releasedSnapshot = new FlattenedTroopRoster(roster);
            var entries = new List<PrisonerReleaseEntry<CharacterObject>>(roster.Count);

            for (int i = 0; i < roster.Count; i++)
            {
                TroopRosterElement element = roster.GetElementCopyAtIndex(i);
                CharacterObject character = element.Character;
                if (character == null || element.Number <= 0)
                {
                    continue;
                }

                entries.Add(new PrisonerReleaseEntry<CharacterObject>(
                    character,
                    character.IsHero,
                    element.Number,
                    element.WoundedNumber));
            }

            var actions = new TroopRosterPrisonerReleaseActions(roster, releasedSnapshot);
            return PrisonerReleaseCoordinator.Release(entries, actions);
        }

        private sealed class TroopRosterPrisonerReleaseActions
            : IPrisonerReleaseActions<CharacterObject>
        {
            private readonly TroopRoster _roster;
            private readonly FlattenedTroopRoster _releasedSnapshot;

            internal TroopRosterPrisonerReleaseActions(
                TroopRoster roster,
                FlattenedTroopRoster releasedSnapshot)
            {
                _roster = roster;
                _releasedSnapshot = releasedSnapshot;
            }

            public void ReleaseHero(CharacterObject troop, int letGoBaseRelation)
            {
                Hero hero = troop.HeroObject;
                if (hero != null)
                {
                    // Same calls as LordConversationsCampaignBehavior's
                    // conversation_player_let_prisoner_go_on_consequence, but
                    // invoked directly for each hero without a conversation scene.
                    EndCaptivityAction.ApplyByReleasedByChoice(hero, Hero.MainHero);
                    ChangeRelationAction.ApplyPlayerRelation(hero, letGoBaseRelation);
                }

                // EndCaptivityAction normally removes the hero itself. Remove a
                // leftover stack defensively so a released hero cannot stay in
                // the roster if the hero's prisoner party was already null.
                RemoveLeftoverStack(troop);
            }

            public void RemoveRegularTroops(CharacterObject troop, int number, int woundedNumber)
            {
                // RemoveTroop only removes healthy troops, so use AddToCounts
                // with a negative wounded count to clear wounded prisoners too.
                int index = _roster.FindIndexOfTroop(troop);
                if (index < 0)
                {
                    return;
                }

                TroopRosterElement current = _roster.GetElementCopyAtIndex(index);
                int numberToRemove = System.Math.Min(number, current.Number);
                int woundedToRemove = System.Math.Min(
                    woundedNumber,
                    System.Math.Min(current.WoundedNumber, numberToRemove));
                if (numberToRemove <= 0)
                {
                    return;
                }

                _roster.AddToCounts(troop, -numberToRemove, false, -woundedToRemove);
            }

            public void AnnounceReleased(IReadOnlyList<PrisonerReleaseEntry<CharacterObject>> releasedPrisoners)
            {
                // One batch event, exactly like the party-screen Done handler.
                CampaignEventDispatcher.Instance.OnPrisonerReleased(_releasedSnapshot);
            }

            private void RemoveLeftoverStack(CharacterObject troop)
            {
                int index = _roster.FindIndexOfTroop(troop);
                if (index < 0)
                {
                    return;
                }

                TroopRosterElement element = _roster.GetElementCopyAtIndex(index);
                if (element.Number <= 0)
                {
                    return;
                }

                _roster.AddToCounts(troop, -element.Number, false, -element.WoundedNumber);
            }
        }
    }
}
