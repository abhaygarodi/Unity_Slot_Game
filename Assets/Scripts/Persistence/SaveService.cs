using System;
using SlotGame.Data;
using UnityEngine;

namespace SlotGame.Persistence
{
    /// <summary>
    /// Serialized game state. Public lower-case fields because this is a plain JSON data
    /// transfer object for <see cref="JsonUtility"/>.
    /// </summary>
    [Serializable]
    public sealed class SaveData
    {
        public int credits;
        public double jackpotPool;
        public int freeSpinsRemaining;
        public int freeSpinBet;
        public int betIndex;
        public bool muted;
    }

    /// <summary>
    /// Keeps credits, jackpot, free spins and settings between sessions using PlayerPrefs
    /// (IndexedDB in WebGL builds).
    /// </summary>
    public sealed class SaveService
    {
        private const string SaveKey = "SlotGame.Save.v1";

        public SaveData LoadOrDefault(SlotMachineConfig config)
        {
            if (!PlayerPrefs.HasKey(SaveKey))
            {
                return CreateDefault(config);
            }

            try
            {
                SaveData data = JsonUtility.FromJson<SaveData>(PlayerPrefs.GetString(SaveKey));
                if (data != null && IsValid(data))
                {
                    return data;
                }
            }
            catch (ArgumentException exception)
            {
                Debug.LogWarning($"[SaveService] Ignoring unreadable save data: {exception.Message}");
            }

            return CreateDefault(config);
        }

        public void Save(SaveData data)
        {
            PlayerPrefs.SetString(SaveKey, JsonUtility.ToJson(data));
            PlayerPrefs.Save();
        }

        public static SaveData CreateDefault(SlotMachineConfig config)
        {
            return new SaveData
            {
                credits = config.StartingCredits,
                jackpotPool = config.JackpotSeed,
                betIndex = config.DefaultBetIndex,
            };
        }

        private static bool IsValid(SaveData data)
        {
            return data.credits >= 0
                   && data.freeSpinsRemaining >= 0
                   && data.freeSpinBet >= 0
                   && data.betIndex >= 0
                   && !double.IsNaN(data.jackpotPool)
                   && !double.IsInfinity(data.jackpotPool);
        }
    }
}
