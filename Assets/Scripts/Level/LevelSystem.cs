using System;
using UnityEngine;

namespace AIAction
{
    public class LevelSystem : MonoBehaviour
    {
        public static LevelSystem Instance { get; private set; }

        public int Level { get; private set; } = 1;
        public int CurrentXP { get; private set; }
        public int XPForNextLevel => GameConfig.BaseXPPerLevel + Level * GameConfig.XPScalePerLevel;

        /// <summary>When true, level-up is blocked (boss alive). XP is clamped at threshold-1.</summary>
        public bool IsProgressBlocked { get; private set; }

        public event Action<int, int> OnXPChanged;  // (currentXP, xpForNext)
        public event Action<int> OnLevelUp;          // (newLevel)

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        /// <summary>Block level-up progression (called by BossManager on boss spawn).</summary>
        public void BlockProgress() { IsProgressBlocked = true; }

        /// <summary>Unblock and process any pending XP that was held at the threshold.</summary>
        public void UnblockProgress()
        {
            IsProgressBlocked = false;
            ProcessPending();
        }

        /// <summary>Force an immediate level-up (called when boss is defeated).</summary>
        public void ForceLevelUp()
        {
            Level++;
            CurrentXP = 0;
            OnLevelUp?.Invoke(Level);
            OnXPChanged?.Invoke(CurrentXP, XPForNextLevel);
        }

        void ProcessPending()
        {
            bool changed = false;
            while (!IsProgressBlocked && CurrentXP >= XPForNextLevel)
            {
                CurrentXP -= XPForNextLevel;
                Level++;
                OnLevelUp?.Invoke(Level);
                changed = true;
            }
            if (changed) OnXPChanged?.Invoke(CurrentXP, XPForNextLevel);
        }

        public void AddXP(int amount)
        {
            if (amount <= 0) return;
            if (GameManager.Instance == null || GameManager.Instance.State != GameState.Playing) return;

            CurrentXP += amount;

            while (CurrentXP >= XPForNextLevel)
            {
                if (IsProgressBlocked)
                {
                    // Hold XP just below the threshold while boss is alive.
                    CurrentXP = XPForNextLevel - 1;
                    break;
                }
                CurrentXP -= XPForNextLevel;
                Level++;
                OnLevelUp?.Invoke(Level);
            }

            OnXPChanged?.Invoke(CurrentXP, XPForNextLevel);
        }
    }
}
