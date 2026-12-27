using System;
using BDSE.Save;
using UnityEngine;

namespace BDSE.Economy
{
    /// <summary>
    /// Runtime owner of player progression and money, persisted via SaveService.
    /// </summary>
    public sealed class PlayerProfile : MonoBehaviour
    {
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

        public void ApplyTripResult(int netIncome, int reputationDelta)
        {
            SaveData data = Data;
            data.money = Mathf.Max(0, data.money + netIncome);
            data.reputation = Mathf.Max(0, data.reputation + reputationDelta);

            if (saveService != null)
            {
                saveService.Save(data);
            }

            OnProfileChanged?.Invoke(data);
        }
    }
}
