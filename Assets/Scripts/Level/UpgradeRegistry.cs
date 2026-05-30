using System;
using System.Collections.Generic;
using UnityEngine;

namespace AIAction
{
    /// <summary>
    /// Owns all upgrade definitions. GetRandomChoices uses weighted random selection:
    /// Upgrades/Abilities become less likely the more they are already leveled (balance).
    /// Strong Immediates start rare and become more common as player level rises.
    /// Minimum absolute weight 1 ensures every available item can always be chosen.
    /// </summary>
    public class UpgradeRegistry : MonoBehaviour
    {
        public static UpgradeRegistry Instance { get; private set; }

        /// <summary>Raised after an entry's level is incremented. PlayerUpgrades subscribes.</summary>
        public event Action<UpgradeId, int> OnUpgradeApplied;

        readonly Dictionary<UpgradeId, UpgradeEntry> _entries = new Dictionary<UpgradeId, UpgradeEntry>();

        // Reusable buffers to avoid per-call allocation in GetRandomChoices.
        readonly List<UpgradeEntry> _candidatePool = new List<UpgradeEntry>();
        readonly List<int> _candidateWeights = new List<int>();

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            BuildEntries();
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        void BuildEntries()
        {
            Add(UpgradeId.MoveSpeed,       UpgradeCategory.Upgrade,   "移動速度",      5);
            Add(UpgradeId.AttackSpeed,     UpgradeCategory.Upgrade,   "攻撃速度",      5);
            Add(UpgradeId.Damage,          UpgradeCategory.Upgrade,   "ダメージ",      5);
            Add(UpgradeId.MaxHealth,       UpgradeCategory.Upgrade,   "最大HP",        5);
            Add(UpgradeId.Multishot,       UpgradeCategory.Upgrade,   "マルチショット", 3);
            Add(UpgradeId.Pierce,          UpgradeCategory.Upgrade,   "貫通",          3);
            Add(UpgradeId.ImmFullHeal,     UpgradeCategory.Immediate, "完全回復",      99);
            Add(UpgradeId.ImmHalfHeal,     UpgradeCategory.Immediate, "ハーフ回復",    99);
            Add(UpgradeId.ImmTempSpeed,    UpgradeCategory.Immediate, "一時加速",      99);
            Add(UpgradeId.ImmInvincibility,UpgradeCategory.Immediate, "一時無敵",      99);
            Add(UpgradeId.ImmEnemyBurst,   UpgradeCategory.Immediate, "敵バースト",    99);
            Add(UpgradeId.AbilityDash,     UpgradeCategory.Ability,   "ダッシュ",      3);
            Add(UpgradeId.AbilityExplosion,UpgradeCategory.Ability,   "爆発",          3);
            Add(UpgradeId.AbilityOrbital,  UpgradeCategory.Ability,   "周回弾",        3);
            Add(UpgradeId.AbilityBeam,     UpgradeCategory.Ability,   "ビーム",        5);
            Add(UpgradeId.SlowerEnemies,   UpgradeCategory.Immediate, "敵減速",        99);
            Add(UpgradeId.HarderEnemies,   UpgradeCategory.Immediate, "敵強化",        99);
            Add(UpgradeId.HPNaturalRecovery, UpgradeCategory.Upgrade, "自然回復",      5);
            Add(UpgradeId.Shrink,          UpgradeCategory.Upgrade,   "縮小",          5);
            Add(UpgradeId.AbilityChargeShot, UpgradeCategory.Ability,  "チャージショット", 5);
        }

        void Add(UpgradeId id, UpgradeCategory cat, string name, int max)
        {
            _entries[id] = new UpgradeEntry { Id = id, Category = cat, Name = name, MaxLevel = max, CurrentLevel = 0 };
        }

        /// <summary>
        /// Returns up to <paramref name="count"/> distinct available entries selected by
        /// weighted random sampling without replacement.
        /// </summary>
        public List<UpgradeEntry> GetRandomChoices(int count = 3)
        {
            var tuning = GameTuning.Get();
            int playerLevel = LevelSystem.Instance != null ? LevelSystem.Instance.Level : 1;

            // Build candidate pool with computed weights.
            _candidatePool.Clear();
            _candidateWeights.Clear();
            int totalWeight = 0;

            foreach (var entry in _entries.Values)
            {
                if (!entry.IsAvailable) continue;
                int w = Mathf.Max(tuning.MinAbsoluteWeight, ComputeWeight(entry, tuning, playerLevel));
                _candidatePool.Add(entry);
                _candidateWeights.Add(w);
                totalWeight += w;
            }

            if (totalWeight <= 0)
            {
                // Fallback: uniform selection if weights are misconfigured.
                return UniformFallback(count);
            }

            int take = Mathf.Min(count, _candidatePool.Count);
            var result = new List<UpgradeEntry>(take);

            // Weighted sampling without replacement: each draw removes the selected item.
            for (int draw = 0; draw < take; draw++)
            {
                int r = UnityEngine.Random.Range(0, totalWeight);
                int cumul = 0;
                for (int j = 0; j < _candidatePool.Count; j++)
                {
                    cumul += _candidateWeights[j];
                    if (r < cumul)
                    {
                        result.Add(_candidatePool[j]);
                        totalWeight -= _candidateWeights[j];
                        _candidatePool.RemoveAt(j);
                        _candidateWeights.RemoveAt(j);
                        break;
                    }
                }
            }

            return result;
        }

        int ComputeWeight(UpgradeEntry entry, GameTuning t, int level)
        {
            switch (entry.Category)
            {
                case UpgradeCategory.Upgrade:
                    return t.UpgradeBaseWeight - entry.CurrentLevel * t.UpgradePenaltyPerLevel;
                case UpgradeCategory.Ability:
                    return t.AbilityBaseWeight - entry.CurrentLevel * t.AbilityPenaltyPerLevel;
                case UpgradeCategory.Immediate:
                    return GetImmediateWeight(entry.Id, t, level);
                default:
                    return t.MinAbsoluteWeight;
            }
        }

        int GetImmediateWeight(UpgradeId id, GameTuning t, int level)
        {
            switch (id)
            {
                case UpgradeId.ImmHalfHeal:
                    return t.ImmHalfHealWeight;
                case UpgradeId.ImmFullHeal:
                    return Mathf.Min(t.ImmFullHealMax, t.ImmFullHealBase + level * t.ImmFullHealPerLevel);
                case UpgradeId.ImmTempSpeed:
                    return Mathf.Min(t.ImmTempSpeedMax, t.ImmTempSpeedBase + level * t.ImmTempSpeedPerLevel);
                case UpgradeId.ImmInvincibility:
                    return Mathf.Min(t.ImmInvincibilityMax, t.ImmInvincibilityBase + level * t.ImmInvincibilityPerLevel);
                case UpgradeId.ImmEnemyBurst:
                    return Mathf.Min(t.ImmEnemyBurstMax, t.ImmEnemyBurstBase + level * t.ImmEnemyBurstPerLevel);
                default:
                    return t.MinAbsoluteWeight;
            }
        }

        List<UpgradeEntry> UniformFallback(int count)
        {
            var pool = new List<UpgradeEntry>();
            foreach (var e in _entries.Values)
                if (e.IsAvailable) pool.Add(e);
            int take = Mathf.Min(count, pool.Count);
            for (int i = 0; i < take; i++)
            {
                int j = UnityEngine.Random.Range(i, pool.Count);
                var tmp = pool[i]; pool[i] = pool[j]; pool[j] = tmp;
            }
            var result = new List<UpgradeEntry>(take);
            for (int i = 0; i < take; i++) result.Add(pool[i]);
            return result;
        }

        public UpgradeEntry GetEntry(UpgradeId id) => _entries[id];
        public int GetLevel(UpgradeId id) => _entries[id].CurrentLevel;

        public void LevelUpEntry(UpgradeId id)
        {
            var entry = _entries[id];
            if (entry.CurrentLevel >= entry.MaxLevel) return;
            entry.CurrentLevel++;
            OnUpgradeApplied?.Invoke(id, entry.CurrentLevel);
        }
    }
}
