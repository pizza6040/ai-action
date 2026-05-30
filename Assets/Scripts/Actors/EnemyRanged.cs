using UnityEngine;

namespace AIAction
{
    /// <summary>
    /// Gray ranged enemy: keeps its distance from the player and fires bullets periodically.
    /// Registration, score, XP, and death are handled by a sibling <see cref="EnemyAI"/>
    /// (with <see cref="EnemyAI.ChaseEnabled"/> = false) on the same GameObject; this component
    /// only drives the kiting movement and shooting. Unlocks at GameTuning.RangedUnlockLevel.
    /// </summary>
    public class EnemyRanged : MonoBehaviour
    {
        float _shotTimer;

        void Start()
        {
            // Ready to fire immediately on spawn.
            _shotTimer = 0f;
        }

        void Update()
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.State == GameState.GameOver)
                return;

            Transform player = gm.Player;
            if (player == null)
                return;

            var tuning = GameTuning.Get();

            Vector2 self = transform.position;
            Vector2 toPlayer = (Vector2)player.position - self;
            float dist = toPlayer.magnitude;
            Vector2 dir = dist > 1e-6f ? toPlayer / dist : Vector2.up;

            // Movement: retreat when too close, drift back in when too far, hold otherwise.
            Vector3 pos = transform.position;
            if (dist < tuning.RangedRetreatDist)
                pos -= (Vector3)(dir * tuning.RangedSpeed * Time.deltaTime);
            else if (dist > tuning.RangedRetreatDist + 2f)
                pos += (Vector3)(dir * tuning.RangedSpeed * 0.5f * Time.deltaTime);

            // Keep inside the arena (small inset so the sprite doesn't clip the walls).
            pos.x = Mathf.Clamp(pos.x, -GameConfig.ArenaHalfWidth + 0.3f, GameConfig.ArenaHalfWidth - 0.3f);
            pos.y = Mathf.Clamp(pos.y, -GameConfig.ArenaHalfHeight + 0.3f, GameConfig.ArenaHalfHeight - 0.3f);
            pos.z = 0f;
            transform.position = pos;

            // Shooting: fire on the interval while the player is within effective range.
            _shotTimer -= Time.deltaTime;
            if (_shotTimer <= 0f && dist < GameConfig.ArenaHalfWidth * 2f)
            {
                _shotTimer = tuning.RangedShotInterval;
                EnemyProjectile.Spawn(transform.position, dir, tuning.RangedBulletDamage, tuning.RangedBulletSpeed, tuning.RangedColor);
            }
        }

        /// <summary>
        /// Builds a ranged enemy at <paramref name="pos"/>. Component order matters:
        /// SpriteRenderer → Health(Init) → EnemyAI(ChaseEnabled=false) → DamageFlash → EnemyRanged,
        /// so Health is initialized before EnemyAI.OnEnable wires OnDied, and DamageFlash captures
        /// the gray base color before behavior is attached.
        /// </summary>
        public static EnemyRanged Spawn(Vector2 pos)
        {
            var tuning = GameTuning.Get();

            var go = new GameObject("EnemyRanged");
            go.transform.position = new Vector3(pos.x, pos.y, 0f);
            go.transform.localScale = Vector3.one * GameConfig.EnemySize;

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = SpriteFactory.Square;
            sr.color = tuning.RangedColor;
            sr.sortingOrder = 0;

            var health = go.AddComponent<Health>();
            health.Init(tuning.RangedHP);

            var ai = go.AddComponent<EnemyAI>();
            ai.ChaseEnabled = false; // EnemyRanged moves itself.

            go.AddComponent<DamageFlash>();
            go.AddComponent<EnemyRanged>();

            return go.GetComponent<EnemyRanged>();
        }
    }
}
