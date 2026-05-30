using System;
using UnityEngine;

namespace AIAction
{
    /// <summary>
    /// Tracks whether a boss is alive and coordinates boss spawning with the level system.
    /// When LevelSystem.Level % 10 == 9, a boss is spawned and further level-up is blocked
    /// until the boss dies.
    /// Wiring: Bootstrap calls Init(levelSystem) after both are created.
    /// </summary>
    public class BossManager : MonoBehaviour
    {
        public static BossManager Instance { get; private set; }

        public bool IsBossAlive { get; private set; }

        /// <summary>Fired when the boss spawns. Carries the boss's Health for the HUD HP bar.</summary>
        public event Action<Health> OnBossSpawned;

        /// <summary>Fired when the boss is defeated.</summary>
        public event Action OnBossDefeated_Event;

        LevelSystem _levelSystem;

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
            if (_levelSystem != null) _levelSystem.OnLevelUp -= HandleLevelUp;
        }

        /// <summary>Subscribe to the level system. Call once from Bootstrap after both are created.</summary>
        public void Init(LevelSystem ls)
        {
            if (_levelSystem != null) _levelSystem.OnLevelUp -= HandleLevelUp;
            _levelSystem = ls;
            if (_levelSystem != null) _levelSystem.OnLevelUp += HandleLevelUp;
        }

        void HandleLevelUp(int newLevel)
        {
            if (newLevel % 10 != 9) return;
            if (IsBossAlive) return; // Prevent double-spawn if level-up fires while boss is alive.
            BlockAndSpawn();
        }

        void BlockAndSpawn()
        {
            LevelSystem.Instance?.BlockProgress();
            IsBossAlive = true;

            var bossGO = EnemyBoss.Spawn(RandomEdgePos());
            var bossHealth = bossGO != null ? bossGO.GetComponent<Health>() : null;
            OnBossSpawned?.Invoke(bossHealth);
        }

        /// <summary>Called by EnemyBoss when it dies. Unblocks level progression and grants a level-up.</summary>
        public void OnBossDefeated()
        {
            if (!IsBossAlive) return; // Idempotent.
            IsBossAlive = false;
            OnBossDefeated_Event?.Invoke();
            LevelSystem.Instance?.UnblockProgress();
            LevelSystem.Instance?.ForceLevelUp();
        }

        static Vector2 RandomEdgePos()
        {
            float hw = GameConfig.ArenaHalfWidth - 0.5f;
            float hh = GameConfig.ArenaHalfHeight - 0.5f;
            switch (UnityEngine.Random.Range(0, 4))
            {
                case 0: return new Vector2(UnityEngine.Random.Range(-hw, hw), hh);
                case 1: return new Vector2(UnityEngine.Random.Range(-hw, hw), -hh);
                case 2: return new Vector2(-hw, UnityEngine.Random.Range(-hh, hh));
                default: return new Vector2(hw, UnityEngine.Random.Range(-hh, hh));
            }
        }
    }
}
