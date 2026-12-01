using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using NavalDLC.Missions;
using NavalDLC.Missions.MissionLogics;
using NavalDLC.Missions.Objects;
using TaleWorlds.MountAndBlade;

namespace NavalBallistaOperator157
{
    /// <summary>
    /// ShipOrder.ManageShipDetachments hooks. The prefix re-asserts a designated
    /// operator during deployment, and the transpiler keeps vanilla from treating
    /// the flagship as the player's ship while the player is the ballista pilot.
    ///
    /// The transpiler only changes the IsPlayerShip checks inside
    /// ManageShipDetachments; after the player leaves the ballista the helper
    /// returns the normal value, preserving helm takeover.
    /// </summary>
    internal static class NavalShipOrderPatches
    {
        private const string ManageShipDetachments = "ManageShipDetachments";

        internal static void Install(Harmony harmony)
        {
            try
            {
                var target = AccessTools.Method(typeof(ShipOrder), ManageShipDetachments);
                if (target == null)
                {
                    Log.Write("ShipOrder.ManageShipDetachments not found; ShipOrder hooks skipped.");
                    return;
                }

                var prefix = AccessTools.Method(typeof(NavalShipOrderPatches), "ManageShipDetachmentsPrefix");
                var transpiler = AccessTools.Method(typeof(NavalShipOrderPatches), "IsPlayerShipTranspiler");
                harmony.Patch(
                    target,
                    prefix: prefix == null ? null : new HarmonyMethod(prefix),
                    transpiler: transpiler == null ? null : new HarmonyMethod(transpiler));
                Log.Write("ShipOrder.ManageShipDetachments operator and IsPlayerShip hooks installed.");
            }
            catch (Exception ex)
            {
                Log.Write("ShipOrder hooks failed: " + ex.Message);
            }
        }

        private static void ManageShipDetachmentsPrefix(ShipOrder __instance)
        {
            try
            {
                Mission mission = Mission.Current;
                if (mission == null)
                {
                    return;
                }

                NavalShipsLogic shipsLogic = mission.GetMissionBehavior<NavalShipsLogic>();
                if (shipsLogic == null || !shipsLogic.IsDeploymentMode)
                {
                    return;
                }

                NavalDeploymentPatches.EnsureAssignedOperatorsForDeployment();
            }
            catch (Exception ex)
            {
                Log.Write("ManageShipDetachments prefix failed: " + ex.Message);
            }
        }

        private static IEnumerable<CodeInstruction> IsPlayerShipTranspiler(IEnumerable<CodeInstruction> instructions)
        {
            var list = instructions.ToList();
            var helper = AccessTools.Method(typeof(NavalShipOrderPatches), "IsPlayerShipForDetachments");
            var matched = false;

            if (helper == null)
            {
                Log.Write("IsPlayerShip helper missing; ShipOrder transpiler skipped.");
                return list;
            }

            foreach (var code in list)
            {
                if ((code.opcode == OpCodes.Call || code.opcode == OpCodes.Callvirt)
                    && code.operand is MethodInfo method
                    && method.Name == "get_IsPlayerShip"
                    && method.DeclaringType == typeof(MissionShip))
                {
                    code.opcode = OpCodes.Call;
                    code.operand = helper;
                    matched = true;
                }
            }

            Log.Write("ManageShipDetachments IsPlayerShip transpiler matched=" + matched);
            return list;
        }

        internal static bool IsPlayerShipForDetachments(MissionShip ship)
        {
            if (ship == null)
            {
                return false;
            }

            if (PlayerIsOnBallista(ship))
            {
                return false;
            }

            return ship.IsPlayerShip;
        }

        private static bool PlayerIsOnBallista(MissionShip ship)
        {
            Agent main = Agent.Main;
            if (main == null)
            {
                return false;
            }

            var weapon = ship.ShipSiegeWeapon;
            if (weapon == null)
            {
                return false;
            }

            if (weapon.PilotAgent == main)
            {
                return true;
            }

            return weapon.PilotStandingPoint != null && weapon.PilotStandingPoint.MovingAgent == main;
        }
    }
}
