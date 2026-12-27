using System;
using BDSE.Save;
using UnityEngine;

namespace BDSE.Economy
{
    /// <summary>
    /// Runtime owner of player progression, fleet ownership, and money, persisted via SaveService.
    /// </summary>
    public sealed class PlayerProfile : MonoBehaviour
    {
        private static readonly int[] LevelReputationThresholds = { 0, 250, 600, 1200, 2000 };

        [SerializeField] private SaveService saveService;

        private SaveData _data;

        public SaveData Data
        {
            get
            {
                if (_data == null)
                {
                    Reload();
                }

                return _data;
            }
        }

        public int Money => Data.money;
        public int Level => Data.level;
        public int Reputation => Data.reputation;
        public string ActiveBusId => Data.activeBusId;
        public float ActiveBusFuel => Data.activeBusFuel;
        public float ActiveBusCondition => Data.activeBusCondition;

        public event Action<SaveData> OnProfileChanged;

        private void Awake()
        {
            if (saveService == null)
            {
                saveService = GetComponent<SaveService>();
            }

            Reload();
        }

        public void Reload()
        {
            _data = saveService != null ? saveService.Load() : SaveData.CreateDefault();
            OnProfileChanged?.Invoke(_data);
        }

        public bool OwnsBus(string busId)
        {
            if (string.IsNullOrEmpty(busId) || Data.ownedBuses == null)
            {
                return false;
            }

            for (int i = 0; i < Data.ownedBuses.Length; i++)
            {
                if (string.Equals(Data.ownedBuses[i], busId, StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }

        public void ApplyTripResult(int netIncome, int reputationDelta)
        {
            SaveData data = Data;
            data.money = Mathf.Max(0, data.money + netIncome);
            data.reputation = Mathf.Max(0, data.reputation + reputationDelta);
            int computedLevel = ComputeLevelFromReputation(data.reputation);
            if (computedLevel > data.level)
            {
                data.level = computedLevel;
            }

            PersistAndNotify(data);
        }

        public bool TrySpend(int amount)
        {
            if (amount < 0)
            {
                return false;
            }

            SaveData data = Data;
            if (data.money < amount)
            {
                return false;
            }

            data.money -= amount;
            PersistAndNotify(data);
            return true;
        }

        public bool AddOwnedBus(string busId)
        {
            if (string.IsNullOrWhiteSpace(busId) || OwnsBus(busId))
            {
                return false;
            }

            SaveData data = Data;
            int oldLen = data.ownedBuses != null ? data.ownedBuses.Length : 0;
            var updated = new string[oldLen + 1];
            for (int i = 0; i < oldLen; i++)
            {
                updated[i] = data.ownedBuses[i];
            }

            updated[oldLen] = busId;
            data.ownedBuses = updated;
            PersistAndNotify(data);
            return true;
        }

        public bool SetActiveBus(string busId)
        {
            if (!OwnsBus(busId))
            {
                return false;
            }

            SaveData data = Data;
            data.activeBusId = busId;
            PersistAndNotify(data);
            return true;
        }

        public void UpdateBusMaintenance(float fuelRatio, float conditionRatio)
        {
            SaveData data = Data;
            data.activeBusFuel = Mathf.Clamp01(fuelRatio);
            data.activeBusCondition = Mathf.Clamp01(conditionRatio);
            PersistAndNotify(data);
        }

        public static int ComputeLevelFromReputation(int reputation)
        {
            int level = 1;
            for (int i = 1; i < LevelReputationThresholds.Length; i++)
            {
                if (reputation >= LevelReputationThresholds[i])
                {
                    level = i + 1;
                }
            }

            return level;
        }

        private void PersistAndNotify(SaveData data)
        {
            if (saveService != null)
            {
                saveService.Save(data);
            }

            OnProfileChanged?.Invoke(data);
        }
    }
}
