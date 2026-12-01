using System;
using TaleWorlds.MountAndBlade;

namespace NavalBallistaOperator157
{
    /// <summary>
    /// Mission-scoped behavior: cancels operator selection on Escape and saves
    /// the actual ballista pilots when the mission ends.
    /// </summary>
    internal sealed class BallistaOperatorMissionBehavior : MissionBehavior
    {
        public override MissionBehaviorType BehaviorType
        {
            get { return MissionBehaviorType.Other; }
        }

        public override void OnMissionTick(float dt)
        {
            try
            {
                BallistaOperatorSelectionManager.CancelOnEscapeIfActive();
            }
            catch (Exception ex)
            {
                Log.Write("OnMissionTick failed: " + ex.Message);
            }
        }

        protected override void OnEndMission()
        {
            try
            {
                BallistaOperatorPersistence.SaveRememberedOperators();
            }
            catch (Exception ex)
            {
                Log.Write("Saving remembered operators failed: " + ex.Message);
            }

            try
            {
                BallistaOperatorSelectionManager.Reset();
            }
            catch (Exception ex)
            {
                Log.Write("Selection manager reset failed: " + ex.Message);
            }
        }
    }
}
