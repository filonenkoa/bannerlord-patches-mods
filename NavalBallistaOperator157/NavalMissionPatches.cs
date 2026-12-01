using System;
using HarmonyLib;
using NavalDLC.Missions.MissionLogics;
using NavalDLC.Missions.Objects;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Naval;
using TaleWorlds.Core;
using TaleWorlds.MountAndBlade;

namespace NavalBallistaOperator157
{
    /// <summary>
    /// Mission-end hooks. Vanilla NavalShipsLogic.OnEndMission removes every ship
    /// from AllShips, so persistence must run before that removal rather than in a
    /// later mission behavior callback.
    /// </summary>
    internal static class NavalMissionPatches
    {
        internal static void Install(Harmony harmony)
        {
            try
            {
                var target = AccessTools.Method(typeof(NavalShipsLogic), "OnEndMission");
                if (target == null)
                {
                    Log.Write("NavalShipsLogic.OnEndMission not found; operator persistence disabled.");
                    return;
                }

                var prefix = AccessTools.Method(typeof(NavalMissionPatches), "SaveRememberedOperatorsOnEndMissionPrefix");
                harmony.Patch(target, prefix: new HarmonyMethod(prefix));
                Log.Write("NavalShipsLogic.OnEndMission persistence prefix installed.");
            }
            catch (Exception ex)
            {
                Log.Write("NavalShipsLogic.OnEndMission persistence patch failed: " + ex.Message);
            }
        }

        private static void SaveRememberedOperatorsOnEndMissionPrefix(NavalShipsLogic __instance)
        {
            try
            {
                BallistaOperatorPersistence.SaveRememberedOperators(__instance);
            }
            catch (Exception ex)
            {
                Log.Write("OnEndMission persistence prefix failed: " + ex.Message);
            }
        }
    }

    /// <summary>
    /// Writes the last companion ballista operator per campaign ship at the end
    /// of every naval battle. The player choice is never persisted.
    /// </summary>
    internal static class BallistaOperatorPersistence
    {
        internal static void SaveRememberedOperators(NavalShipsLogic shipsLogic)
        {
            try
            {
                if (shipsLogic == null)
                {
                    Log.Write("Persistence: ships logic missing.");
                    return;
                }

                NavalBallistaOperatorCampaignBehavior campaignBehavior =
                    Campaign.Current?.GetCampaignBehavior<NavalBallistaOperatorCampaignBehavior>();

                if (campaignBehavior == null)
                {
                    Log.Write("Persistence: campaign behavior missing.");
                    return;
                }

                foreach (MissionShip ship in shipsLogic.AllShips)
                {
                    if (ship == null || ship.ShipSiegeWeapon == null || !(ship.ShipOrigin is Ship campaignShip))
                    {
                        continue;
                    }

                    Agent pilot = ship.ShipSiegeWeapon.PilotAgent;
                    if (pilot == null)
                    {
                        continue;
                    }

                    CharacterObject troop = pilot.Origin?.Troop as CharacterObject;
                    if (troop == null || troop.IsPlayerCharacter)
                    {
                        continue;
                    }

                    Hero hero = troop.HeroObject;
                    if (hero == null)
                    {
                        continue;
                    }

                    campaignBehavior.SetRememberedHero(campaignShip.RandomValue, hero.StringId);
                    Log.Write("Persistence saved: shipKey=" + campaignShip.RandomValue + ", hero=" + hero.StringId);
                }
            }
            catch (Exception ex)
            {
                Log.Write("SaveRememberedOperators failed: " + ex.Message);
            }
        }
    }
}
