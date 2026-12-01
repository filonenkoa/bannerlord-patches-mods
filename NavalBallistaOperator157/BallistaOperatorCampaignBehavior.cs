using System;
using TaleWorlds.CampaignSystem;
using TaleWorlds.Library;

namespace NavalBallistaOperator157
{
    /// <summary>
    /// Remembers the last companion ballista operator per campaign ship across
    /// battles and saves. The player choice is intentionally not persisted.
    /// </summary>
    public sealed class NavalBallistaOperatorCampaignBehavior : CampaignBehaviorBase
    {
        private MBList<int> _shipKeys = new MBList<int>();
        private MBList<string> _heroIds = new MBList<string>();

        public override void RegisterEvents()
        {
        }

        public override void SyncData(IDataStore dataStore)
        {
            try
            {
                dataStore.SyncData("NavalBallistaOperatorShipKeys", ref _shipKeys);
                dataStore.SyncData("NavalBallistaOperatorHeroIds", ref _heroIds);
            }
            catch (Exception ex)
            {
                Log.Write("SyncData failed: " + ex.Message);
            }

            EnsureLists();

            // Keep the parallel lists exactly the same length and keyed by index.
            while (_heroIds.Count < _shipKeys.Count)
            {
                _heroIds.Add(string.Empty);
            }

            while (_shipKeys.Count < _heroIds.Count)
            {
                _shipKeys.Add(0);
            }
        }

        internal string GetRememberedHero(int shipKey)
        {
            EnsureLists();

            int count = Math.Min(_shipKeys.Count, _heroIds.Count);
            for (int i = 0; i < count; i++)
            {
                if (_shipKeys[i] == shipKey)
                {
                    return _heroIds[i];
                }
            }

            return null;
        }

        internal void SetRememberedHero(int shipKey, string heroId)
        {
            if (string.IsNullOrEmpty(heroId))
            {
                ClearRememberedHero(shipKey);
                return;
            }

            EnsureLists();

            for (int i = 0; i < _shipKeys.Count; i++)
            {
                if (_shipKeys[i] == shipKey)
                {
                    _heroIds[i] = heroId;
                    return;
                }
            }

            _shipKeys.Add(shipKey);
            _heroIds.Add(heroId);
        }

        internal void ClearRememberedHero(int shipKey)
        {
            EnsureLists();

            for (int i = _shipKeys.Count - 1; i >= 0; i--)
            {
                if (_shipKeys[i] == shipKey)
                {
                    _shipKeys.RemoveAt(i);
                    _heroIds.RemoveAt(i);
                    return;
                }
            }
        }

        private void EnsureLists()
        {
            if (_shipKeys == null)
            {
                _shipKeys = new MBList<int>();
            }

            if (_heroIds == null)
            {
                _heroIds = new MBList<string>();
            }
        }
    }
}
