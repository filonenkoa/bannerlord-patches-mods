using System;
using HarmonyLib;
using TaleWorlds.CampaignSystem;
using TaleWorlds.Core;
using TaleWorlds.MountAndBlade;

namespace NavalBallistaOperator157
{
    /// <summary>
    /// Naval Ballista Operator for Bannerlord 1.5.7 and War Sails.
    ///
    /// Adds an operator slot to every ship with a ballista on the naval
    /// Order of Battle deployment screen, spawns the chosen companion or
    /// player on that ballista at battle start, remembers the previous
    /// companion operator across battles, and leaves accuracy/reload/ammo
    /// formulas untouched.
    /// </summary>
    public class SubModule : MBSubModuleBase
    {
        internal const string HarmonyId = "com.navalballistaoperator157";

        private Harmony _harmony;

    protected override void OnSubModuleLoad()
        {
            base.OnSubModuleLoad();

            try
            {
                _harmony = new Harmony(HarmonyId);
                NavalOrderOfBattlePatches.Install(_harmony);
                NavalDeploymentPatches.Install(_harmony);
                NavalMissionPatches.Install(_harmony);
                NavalShipOrderPatches.Install(_harmony);
                Log.Write("Harmony patches installed.");
            }
            catch (Exception ex)
            {
                Log.Write("Harmony bootstrap failed: " + ex.Message);
            }
        }

        protected override void OnGameStart(Game game, IGameStarter gameStarterObject)
        {
            base.OnGameStart(game, gameStarterObject);

            try
            {
                if (game.GameType is Campaign && gameStarterObject is CampaignGameStarter starter)
                {
                    starter.AddBehavior(new NavalBallistaOperatorCampaignBehavior());
                    Log.Write("Campaign behavior registered.");
                }
            }
            catch (Exception ex)
            {
                Log.Write("Campaign behavior registration failed: " + ex.Message);
            }
        }

        public override void OnMissionBehaviorInitialize(Mission mission)
        {
            base.OnMissionBehaviorInitialize(mission);

            try
            {
                if (mission != null && mission.GetMissionBehavior<BallistaOperatorMissionBehavior>() == null)
                {
                    mission.AddMissionBehavior(new BallistaOperatorMissionBehavior());
                }
            }
            catch (Exception ex)
            {
                Log.Write("Mission behavior initialization failed: " + ex.Message);
            }
        }

        protected override void OnSubModuleUnloaded()
        {
            base.OnSubModuleUnloaded();

            try
            {
                _harmony?.UnpatchAll(HarmonyId);
            }
            catch
            {
                // Only meaningful when the module is disabled mid-session.
            }
        }
    }
}
