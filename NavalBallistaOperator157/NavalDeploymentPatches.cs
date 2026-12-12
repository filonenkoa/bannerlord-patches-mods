using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using NavalDLC.Missions.MissionLogics;
using NavalDLC.Missions.Objects;
using TaleWorlds.CampaignSystem.Naval;
using TaleWorlds.MountAndBlade;

namespace NavalBallistaOperator157
{
    /// <summary>
    /// Battle-start integration. The prefix runs while deployment mode is still
    /// active, so heroes can be spawned onto ships and placed on the ballista.
    /// The postfix compensates for vanilla captain-to-helm assignment when the
    /// player is the ballista operator of the flagship.
    /// </summary>
    internal static class NavalDeploymentPatches
    {
        internal static void Install(Harmony harmony)
        {
            try
            {
                var target = AccessTools.Method(typeof(DefaultNavalMissionAgentSpawnLogic), "OnDeploymentFinished");
                if (target == null)
                {
                    Log.Write("DefaultNavalMissionAgentSpawnLogic.OnDeploymentFinished not found.");
                    return;
                }

                var prefix = AccessTools.Method(typeof(NavalDeploymentPatches), "Prefix");
                var postfix = AccessTools.Method(typeof(NavalDeploymentPatches), "Postfix");
                harmony.Patch(target, prefix: new HarmonyMethod(prefix), postfix: new HarmonyMethod(postfix));
                Log.Write("DefaultNavalMissionAgentSpawnLogic.OnDeploymentFinished prefix/postfix installed.");
            }
            catch (Exception ex)
            {
                Log.Write("Deployment patch failed: " + ex.Message);
            }
        }

        private static void Prefix(DefaultNavalMissionAgentSpawnLogic __instance)
        {
            try
            {
                Apply(__instance);
            }
            catch (Exception ex)
            {
                Log.Write("Deployment prefix failed: " + ex.Message);
            }
        }

        private static void Postfix(DefaultNavalMissionAgentSpawnLogic __instance)
        {
            try
            {
                ReassertPlayerOperators();
            }
            catch (Exception ex)
            {
                Log.Write("Deployment postfix failed: " + ex.Message);
            }
        }

        private static void Apply(DefaultNavalMissionAgentSpawnLogic instance)
        {
            Mission mission = Mission.Current;
            if (mission == null)
            {
                return;
            }

            var shipsLogic = mission.GetMissionBehavior<NavalShipsLogic>();
            var agentsLogic = mission.GetMissionBehavior<NavalAgentsLogic>();
            if (shipsLogic == null || agentsLogic == null)
            {
                Log.Write("Deployment prefix: NavalShipsLogic or NavalAgentsLogic missing.");
                return;
            }

            BallistaOperatorSelectionManager.ResolveForBattleStart();
            ApplyAssignments(shipsLogic, agentsLogic);
        }

        /// <summary>
        /// ShipOrder.ManageShipDetachments prefix hook. During deployment this
        /// keeps a designated operator attached before vanilla random crew
        /// selection runs. Outside deployment mode it is deliberately a no-op so
        /// the player can later take the helm from an AI-controlled flagship.
        /// </summary>
        internal static void EnsureAssignedOperatorsForDeployment()
        {
            try
            {
                Mission mission = Mission.Current;
                if (mission == null)
                {
                    return;
                }

                var shipsLogic = mission.GetMissionBehavior<NavalShipsLogic>();
                var agentsLogic = mission.GetMissionBehavior<NavalAgentsLogic>();
                if (shipsLogic == null || agentsLogic == null)
                {
                    return;
                }

                if (!shipsLogic.IsDeploymentMode)
                {
                    return;
                }

                ApplyAssignments(shipsLogic, agentsLogic);
            }
            catch (Exception ex)
            {
                Log.Write("Deployment operator reassert failed: " + ex.Message);
            }
        }

        private static void ApplyAssignments(NavalShipsLogic shipsLogic, NavalAgentsLogic agentsLogic)
        {
            foreach (var assignment in BallistaOperatorSelectionManager.GetAssignmentsSnapshot())
            {
                if (assignment == null)
                {
                    continue;
                }

                MissionShip ship = FindShip(shipsLogic, assignment.ShipKey);
                if (ship == null || ship.ShipSiegeWeapon == null || ship.IsSinking)
                {
                    continue;
                }

                if (assignment.IsPlayer)
                {
                    AssignPlayer(ship);
                }
                else
                {
                    AssignCompanion(agentsLogic, ship, assignment);
                }
            }
        }

        private static void AssignPlayer(MissionShip ship)
        {
            try
            {
                var player = Agent.Main;
                if (player == null)
                {
                    Log.Write("Player assignment: Agent.Main is null; falling back to vanilla.");
                    return;
                }

                // Place first: the player agent has no HumanAIComponent, so the
                // AI detachment path must not be used. Formation AI control is a
                // separate concern and must not block the placement itself.
                bool placed = AssignToBallista(ship, player);
                SetFormationAiControl(ship);
                if (placed)
                {
                    Log.Write("Player operator placed on flagship ballista: shipKey=" + campaignKey(ship));
                }
                else
                {
                    Log.Write("Player operator placement skipped for shipKey=" + campaignKey(ship));
                }
            }
            catch (Exception ex)
            {
                Log.Write("Player assignment failed: " + ex);
            }
        }

        private static void SetFormationAiControl(MissionShip ship)
        {
            var formation = ship?.Formation;
            if (formation == null || formation.IsAIControlled)
            {
                return;
            }

            try
            {
                // The ship must keep sailing while the player mans the ballista.
                formation.SetControlledByAI(true, false);
            }
            catch (Exception ex)
            {
                Log.Write("Player assignment: formation AI control failed: " + ex);
            }
        }

        private static void AssignCompanion(NavalAgentsLogic agentsLogic, MissionShip ship, BallistaOperatorSelectionManager.OperatorAssignment assignment)
        {
            try
            {
                if (assignment.Origin == null)
                {
                    Log.Write("Companion assignment has no origin for shipKey=" + assignment.ShipKey);
                    return;
                }

                Agent agent = null;
                MissionShip onShip = null;

                if (agentsLogic.IsAgentOnAnyShip(assignment.Origin, out agent, out onShip))
                {
                    if (agent == null)
                    {
                        Log.Write("Companion origin was found on a ship, but agent was null.");
                        return;
                    }

                    if (onShip != null && onShip != ship)
                    {
                        if (onShip.Formation != null && onShip.Formation.Captain == agent)
                        {
                            Log.Write("Companion is a captain of another ship; operator skipped for shipKey=" + assignment.ShipKey);
                            return;
                        }

                        agentsLogic.TransferAgentToShip(agent, ship);
                    }
                }
                else
                {
                    if (!agentsLogic.SpawnExistingHero(assignment.Origin, ship, out agent) || agent == null)
                    {
                        Log.Write("Companion spawn failed for hero=" + assignment.HeroId + ", shipKey=" + assignment.ShipKey);
                        return;
                    }
                }

                bool placed = AssignToBallista(ship, agent);
                if (placed)
                {
                    Log.Write("Companion operator placed on ballista: hero=" + assignment.HeroId + ", shipKey=" + assignment.ShipKey);
                }
                else
                {
                    Log.Write("Companion operator placement skipped: hero=" + assignment.HeroId + ", shipKey=" + assignment.ShipKey);
                }
            }
            catch (Exception ex)
            {
                Log.Write("Companion assignment failed: " + ex.Message);
            }
        }

        private static bool AssignToBallista(MissionShip ship, Agent agent)
        {
            var weapon = ship.ShipSiegeWeapon;
            if (weapon == null || agent == null)
            {
                return false;
            }

            var pilotPoint = weapon.PilotStandingPoint;
            if (pilotPoint == null || weapon.PilotStandingPointSlotIndex < 0)
            {
                Log.Write("Ballista pilot standing point missing for shipKey=" + campaignKey(ship));
                return false;
            }

            // Main/player agents have no HumanAIComponent in 1.5.7. Calling
            // UsableMachine.AddAgentAtSlotIndex for them goes through
            // AIMoveToGameObjectEnable -> HumanAIComponent.MoveToUsableGameObject
            // and throws a NullReferenceException, so the player must be attached
            // directly, exactly like vanilla attaches a captain to the helm.
            bool directUse = agent == Agent.Main || agent.IsPlayerControlled || agent.HumanAIComponent == null;

            if (weapon.PilotAgent == agent)
            {
                if (directUse)
                {
                    // Vanilla may have teleported the player to the player spawn
                    // after our placement; re-run the spawn positioning so the
                    // player is physically at the ballista, not at the helm.
                    weapon.OnPilotAssignedDuringSpawn();
                }

                return true;
            }

            var flags = Agent.StopUsingGameObjectFlags.AutoAttachAfterStoppingUsingGameObject
                | Agent.StopUsingGameObjectFlags.DoNotWieldWeaponAfterStoppingUsingGameObject;

            if (directUse && agent.IsUsingGameObject)
            {
                // The player may currently be attached to the helm.
                agent.StopUsingGameObject(true, flags);
            }

            if (weapon.PilotAgent != null)
            {
                weapon.PilotAgent.StopUsingGameObject(true, flags);
            }

            if (pilotPoint.MovingAgent != null && pilotPoint.MovingAgent != agent)
            {
                pilotPoint.MovingAgent.StopUsingGameObject(true, flags);
            }

            if (directUse)
            {
                agent.UseGameObject(pilotPoint, -1);
                if (weapon.PilotAgent == agent)
                {
                    weapon.OnPilotAssignedDuringSpawn();
                    return true;
                }

                Log.Write("Player direct ballista attach did not take effect for shipKey=" + campaignKey(ship));
                return false;
            }

            weapon.AddAgentAtSlotIndex(agent, weapon.PilotStandingPointSlotIndex);
            return true;
        }

        private static void ReassertPlayerOperators()
        {
            Mission mission = Mission.Current;
            if (mission == null)
            {
                return;
            }

            var shipsLogic = mission.GetMissionBehavior<NavalShipsLogic>();
            if (shipsLogic == null)
            {
                return;
            }

            foreach (var assignment in BallistaOperatorSelectionManager.GetAssignmentsSnapshot())
            {
                if (assignment == null || !assignment.IsPlayer)
                {
                    continue;
                }

                MissionShip ship = FindShip(shipsLogic, assignment.ShipKey);
                if (ship == null || ship.ShipSiegeWeapon == null || ship.IsSinking)
                {
                    continue;
                }

                var player = Agent.Main;
                if (player == null)
                {
                    continue;
                }

                // AssignToBallista detaches the player from the helm (or any other
                // machine) and repositions them on the ballista.
                AssignToBallista(ship, player);
                SetFormationAiControl(ship);
            }
        }

        private static MissionShip FindShip(NavalShipsLogic shipsLogic, int key)
        {
            foreach (var ship in shipsLogic.AllShips)
            {
                if (ship == null)
                {
                    continue;
                }

                if (ship.ShipOrigin is Ship campaignShip && campaignShip.RandomValue == key)
                {
                    return ship;
                }
            }

            return null;
        }

        private static int campaignKey(MissionShip ship)
        {
            if (ship?.ShipOrigin is Ship campaignShip)
            {
                return campaignShip.RandomValue;
            }

            return 0;
        }
    }
}
