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
    /// Mission-end hooks. The actual end-of-mission work is owned by
    /// BallistaOperatorMissionBehavior, so this class only exposes the persistence
    /// helper and keeps the patch bootstrap symmetrical.
    /// </summary>
    internal static class NavalMissionPatches
    {
        internal static void Install(Harmony harmony)
        {
        }
    }

    /// <summary>
    /// Writes the last companion ballista operator per campaign ship at the end
    /// of every naval battle. The player choice is never persisted.
    /// </summary>
    internal static class BallistaOperatorPersistence
    {
        internal static void SaveRememberedOperators()
        {
            try
            {
                Mission mission = Mission.Current;
                if (mission == null)
                {
                    return;
                }

                NavalShipsLogic shipsLogic = mission.GetMissionBehavior<NavalShipsLogic>();
                NavalBallistaOperatorCampaignBehavior campaignBehavior =
                    Campaign.Current?.GetCampaignBehavior<NavalBallistaOperatorCampaignBehavior>();

                if (shipsLogic == null || campaignBehavior == null)
                {
                    Log.Write("Persistence: ships logic or campaign behavior missing.");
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
                    if (troop == null)
                    {
                        continue;
                    }

                    Hero hero = troop.HeroObject;
                    if (hero == null || troop.IsPlayerCharacter)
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
