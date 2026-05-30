using System.Collections.Generic;
using UnityEngine;

namespace AIAction
{
    /// <summary>
    /// Chaser enemy. Tracks the player, deals contact damage on a cooldown, and is killed
    /// when its <see cref="Health"/> reaches zero. Maintains a static registry (<see cref="All"/>)
    /// so projectiles can find targets without physics colliders. No physics — distance-based contact.
    ///
    /// Also serves as the registration/death backbone for composed enemy types (EnemyRanged, EnemyBoss):
    /// those attach an EnemyAI with <see cref="ChaseEnabled"/> = false so they appear in <see cref="All"/>
    /// (and in the live-enemy count / score / XP) while driving their own movement.
    /// </summary>
    public class EnemyAI : MonoBehaviour
    {
        /// <summary>Live enemies, used by <see cref="Projectile"/> for targeting. Mutated on enable/disable/death.</summary>
        public static readonly List<EnemyAI> All = new List<EnemyAI>();

        /// <summary>
        /// When false, this AI performs neither chasing nor contact damage in <see cref="Update"/>;
        /// it still registers in <see cref="All"/> and handles death/cleanup. Composed enemy types
        /// (EnemyRanged, EnemyBoss) set this false and move themselves. Default true preserves the
        /// original chaser behavior.
        /// </summary>
        public bool ChaseEnabled = true;

        /// <summary>
        /// Per-instance move speed override. When &lt; 0 (the default), <see cref="GameConfig.EnemyMoveSpeed"/>
        /// is used. <see cref="SpawnFast"/> / <see cref="SpawnSwift"/> set this so faster variants share
        /// one chase implementation without a bespoke speed field.
        /// </summary>
        public float SpeedOverride = -1f;

        /// <summary>This enemy's health, cached in Awake.</summary>
        public Health Health { get; private set; }

        public Vector2 Position => transform.position;

        bool _registered;
        bool _dying;
        float _contactTimer;

        void Awake()
        {
            Health = GetComponent<Health>();
        }

        void OnEnable()
        {
            if (!All.Contains(this))
                All.Add(this);

            if (GameManager.Instance != null)
            {
                GameManager.Instance.RegisterEnemy();
                _registered = true;
            }

            if (Health != null)
                Health.OnDied += Die;
        }

        void OnDisable()
        {
            // Keep registry/count consistent even if the object is disabled/destroyed without Die()
            // (e.g. scene teardown on restart).
            All.Remove(this);

            if (Health != null)
                Health.OnDied -= Die;

            if (_registered && GameManager.Instance != null)
            {
                GameManager.Instance.UnregisterEnemy();
                _registered = false;
            }
        }

        void Update()
        {
            var manager = GameManager.Instance;
            if (manager == null || manager.State == GameState.GameOver)
                return;

            Transform player = manager.Player;
            if (player == null)
                return;

            // Composed types (ranged / boss) drive their own movement and attacks.
            if (!ChaseEnabled)
                return;

            _contactTimer -= Time.deltaTime;

            Vector2 self = transform.position;
            Vector2 target = player.position;
            Vector2 toPlayer = target - self;
            float dist = toPlayer.magnitude;
            Vector2 dir = dist > 1e-6f ? toPlayer / dist : Vector2.zero;

            // Chase.
            float speed = Mathf.Approximately(SpeedOverride, -1f) ? GameConfig.EnemyMoveSpeed : SpeedOverride;
            Vector3 pos = transform.position;
            pos += (Vector3)(dir * speed * Time.deltaTime);
            pos.z = 0f;
            transform.position = pos;

            // Contact damage (distance-based, no colliders).
            float contactRange = (GameConfig.PlayerSize + GameConfig.EnemySize) * 0.5f;
            if (dist < contactRange && _contactTimer <= 0f)
            {
                var playerHealth = player.GetComponent<Health>();
                if (playerHealth != null && playerHealth.IsAlive)
                {
                    // Skip damage while the player is invincible (Dash i-frames / ImmInvincibility).
                    if (PlayerStats.Instance == null || !PlayerStats.Instance.IsInvincible)
                        playerHealth.TakeDamage(GameConfig.EnemyContactDamage, dir);
                    _contactTimer = GameConfig.EnemyContactInterval;
                }
            }
        }

        void Die()
        {
            if (_dying)
                return; // Guard against multiple OnDied / double-kill.
            _dying = true;

            if (GameManager.Instance != null)
                GameManager.Instance.AddScore(GameConfig.EnemyScoreValue);

            LevelSystem.Instance?.AddXP(GameConfig.EnemyXPValue);

            var playerStats = PlayerStats.Instance;
            if (playerStats != null && playerStats.HPRecoveryOnKill > 0)
            {
                var playerHealth = GameManager.Instance?.Player?.GetComponent<Health>();
                playerHealth?.Heal(playerStats.HPRecoveryOnKill);
            }

            // UnregisterEnemy + All.Remove are also handled defensively in OnDisable; do them here
            // so the count drops immediately on death, and flag to avoid a double Unregister.
            if (_registered && GameManager.Instance != null)
            {
                GameManager.Instance.UnregisterEnemy();
                _registered = false;
            }
            All.Remove(this);

            Destroy(gameObject);
        }

        /// <summary>
        /// Builds a fully-configured enemy at <paramref name="pos"/>: red square sprite at EnemySize,
        /// Health Init'd to EnemyMaxHealth, this AI, and a DamageFlash for hit feedback.
        /// </summary>
        public static EnemyAI Spawn(Vector2 pos)
        {
            var go = new GameObject("Enemy");
            go.transform.position = new Vector3(pos.x, pos.y, 0f);
            go.transform.localScale = Vector3.one * GameConfig.EnemySize;

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = SpriteFactory.Square;
            sr.color = GameConfig.EnemyColor;
            sr.sortingOrder = 0;

            // Health must exist and be Init'd before EnemyAI.OnEnable wires OnDied.
            var health = go.AddComponent<Health>();
            health.Init(GameConfig.EnemyMaxHealth);

            var ai = go.AddComponent<EnemyAI>();
            go.AddComponent<DamageFlash>();

            return ai;
        }

        /// <summary>
        /// Fast (cyan) chaser: identical to <see cref="Spawn"/> but tinted and moving at
        /// EnemyMoveSpeed × FastSpeedMult. Unlocks at GameTuning.FastUnlockLevel.
        /// </summary>
        public static EnemyAI SpawnFast(Vector2 pos)
        {
            var tuning = GameTuning.Get();

            var go = new GameObject("EnemyFast");
            go.transform.position = new Vector3(pos.x, pos.y, 0f);
            go.transform.localScale = Vector3.one * GameConfig.EnemySize;

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = SpriteFactory.Square;
            sr.color = tuning.FastColor;
            sr.sortingOrder = 0;

            var health = go.AddComponent<Health>();
            health.Init(GameConfig.EnemyMaxHealth);

            var ai = go.AddComponent<EnemyAI>();
            ai.SpeedOverride = GameConfig.EnemyMoveSpeed * tuning.FastSpeedMult;
            go.AddComponent<DamageFlash>();

            return ai;
        }

        /// <summary>
        /// Swift (blue) chaser: fastest variant — EnemyMoveSpeed × SwiftSpeedMult — but fragile,
        /// with HP scaled by SwiftHPMult. Unlocks at GameTuning.SwiftUnlockLevel.
        /// </summary>
        public static EnemyAI SpawnSwift(Vector2 pos)
        {
            var tuning = GameTuning.Get();

            var go = new GameObject("EnemySwift");
            go.transform.position = new Vector3(pos.x, pos.y, 0f);
            go.transform.localScale = Vector3.one * GameConfig.EnemySize;

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = SpriteFactory.Square;
            sr.color = tuning.SwiftColor;
            sr.sortingOrder = 0;

            var health = go.AddComponent<Health>();
            health.Init(GameConfig.EnemyMaxHealth * tuning.SwiftHPMult);

            var ai = go.AddComponent<EnemyAI>();
            ai.SpeedOverride = GameConfig.EnemyMoveSpeed * tuning.SwiftSpeedMult;
            go.AddComponent<DamageFlash>();

            return ai;
        }
    }
}
