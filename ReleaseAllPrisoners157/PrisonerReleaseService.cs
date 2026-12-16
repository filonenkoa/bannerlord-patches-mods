using System.Collections.Generic;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Actions;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Roster;
using TaleWorlds.Core;

namespace ReleaseAllPrisoners157
{
    /// <summary>
    /// Reads the real main-party prison roster and releases only named (hero)
    /// prisoners. Each hero is looped through the same two campaign actions
    /// that the vanilla party-screen "let go" conversation consequence performs,
    /// without opening a conversation scene: EndCaptivityAction.ApplyByReleasedByChoice
    /// followed by ChangeRelationAction.ApplyPlayerRelation(hero, 4). The
    /// relation call applies the game's DiplomacyModel scaling (Charm skill,
    /// perks and traits), so its effective gain matches one-by-one release.
    ///
    /// Regular soldier prisoners are deliberately not touched: they stay in
    /// the roster, healthy and wounded alike. OnPrisonerReleased is raised once
    /// for the released heroes only.
    /// </summary>
    internal static class PrisonerReleaseService
    {
        internal static int CountHeroPrisoners(TroopRoster roster)
        {
            if (roster == null)
            {
                return 0;
            }

            int count = 0;
            for (int i = 0; i < roster.Count; i++)
            {
                TroopRosterElement element = roster.GetElementCopyAtIndex(i);
                if (element.Character != null && element.Character.IsHero && element.Number > 0)
                {
                    count++;
                }
            }

            return count;
        }

        internal static PrisonerReleaseSummary ReleaseAll(PartyBase party)
        {
            if (party == null)
            {
                return new PrisonerReleaseSummary(0);
            }

            TroopRoster roster = party.PrisonRoster;
            if (roster == null || roster.Count == 0)
            {
                return new PrisonerReleaseSummary(0);
            }

            // Snapshot only the hero prisoners before releasing: EndCaptivityAction
            // removes each hero from the roster and the campaign event must not
            // include regular soldiers that stay in the party.
            var releasedSnapshot = new FlattenedTroopRoster();
            var entries = new List<PrisonerReleaseEntry<CharacterObject>>();

            for (int i = 0; i < roster.Count; i++)
            {
                TroopRosterElement element = roster.GetElementCopyAtIndex(i);
                CharacterObject character = element.Character;
                if (character == null || element.Number <= 0 || !character.IsHero)
                {
                    continue;
                }

                entries.Add(new PrisonerReleaseEntry<CharacterObject>(
                    character,
                    true,
                    element.Number));
                releasedSnapshot.Add(character, element.Number, element.WoundedNumber);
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
                RemoveLeftoverHeroStack(troop);
            }

            public void AnnounceReleased(IReadOnlyList<PrisonerReleaseEntry<CharacterObject>> releasedPrisoners)
            {
                // One batch event for the released heroes only, after every hero
                // release. Regular soldiers were not released and are excluded.
                CampaignEventDispatcher.Instance.OnPrisonerReleased(_releasedSnapshot);
            }

            private void RemoveLeftoverHeroStack(CharacterObject troop)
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
