using System.Collections;
using UnityEngine;

namespace AIAction
{
    /// <summary>
    /// Boss enemy: large, mostly stationary, with a multi-phase attack pattern. It picks an action
    /// based on its distance to the player and alternates between the two actions in each band:
    /// <list type="bullet">
    ///   <item>Far (player is distant): a parallel 3-lane volley, then next time a charge.</item>
    ///   <item>Near (player is close): a radial explosion, then next time a short chase.</item>
    /// </list>
    /// Registration / score / XP are handled by a sibling <see cref="EnemyAI"/> (ChaseEnabled = false);
    /// this component owns movement, attacks, and notifying <see cref="BossManager"/> on death.
    /// Spawned by BossManager at GameTuning.* boss levels.
    /// </summary>
    public class EnemyBoss : MonoBehaviour
    {
        /// <summary>Top-level boss action state. While not Idle, a behavior coroutine is running.</summary>
        enum BossState { Idle, FarShoot, FarCharge, NearExplosion, NearChase }

        Health _health;
        BossState _state = BossState.Idle;
        float _actionTimer;
        int _farActionIndex;  // Alternates Far volley ↔ charge.
        int _nearActionIndex; // Alternates Near explosion ↔ chase.

        void Awake()
        {
            _health = GetComponent<Health>();
            if (_health != null)
                _health.OnDied += Die;
        }

        void OnDestroy()
        {
            if (_health != null)
                _health.OnDied -= Die;
        }

        void Update()
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.State == GameState.GameOver)
                return;

            // Busy running an attack/movement coroutine — don't pick a new action.
            if (_state != BossState.Idle)
                return;

            var tuning = GameTuning.Get();
            Transform player = gm.Player;
            if (player == null)
                return;

            float dist = Vector2.Distance(transform.position, player.position);

            _actionTimer -= Time.deltaTime;
            if (_actionTimer > 0f)
                return;

            bool isNear = dist <= tuning.BossNearThreshold;
            if (isNear)
            {
                _actionTimer = tuning.BossNearActionInterval;
                if (_nearActionIndex % 2 == 0) StartCoroutine(NearExplosion(tuning));
                else StartCoroutine(NearChase(tuning));
                _nearActionIndex++;
            }
            else
            {
                _actionTimer = tuning.BossFarActionInterval;
                if (_farActionIndex % 2 == 0) StartCoroutine(FarShoot(tuning));
                else StartCoroutine(FarCharge(tuning));
                _farActionIndex++;
            }
        }

        /// <summary>Far action: several waves of a parallel 3-lane volley aimed at the player.</summary>
        IEnumerator FarShoot(GameTuning t)
        {
            _state = BossState.FarShoot;

            Transform player = GameManager.Instance != null ? GameManager.Instance.Player : null;
            if (player == null) { _state = BossState.Idle; yield break; }

            Vector2 dir = ((Vector2)player.position - (Vector2)transform.position).normalized;
            Vector2 perp = new Vector2(-dir.y, dir.x);

            for (int wave = 0; wave < t.BossVolleyCount; wave++)
            {
                if (GameManager.Instance == null || GameManager.Instance.State != GameState.Playing)
                    break;

                // Three parallel lanes (center, left, right).
                Vector2 origin = transform.position;
                EnemyProjectile.Spawn(origin, dir, t.BossBulletDamage, t.BossBulletSpeed, t.BossColor);
                EnemyProjectile.Spawn(origin + perp * t.BossParallelOffset, dir, t.BossBulletDamage, t.BossBulletSpeed, t.BossColor);
                EnemyProjectile.Spawn(origin - perp * t.BossParallelOffset, dir, t.BossBulletDamage, t.BossBulletSpeed, t.BossColor);

                yield return new WaitForSeconds(t.BossVolleyDelay);
            }

            _state = BossState.Idle;
        }

        /// <summary>Far action: dash toward the player for a fixed duration, re-aiming each frame.</summary>
        IEnumerator FarCharge(GameTuning t)
        {
            _state = BossState.FarCharge;

            Transform player = GameManager.Instance != null ? GameManager.Instance.Player : null;
            if (player == null) { _state = BossState.Idle; yield break; }

            float elapsed = 0f;
            while (elapsed < t.BossChargeDuration)
            {
                if (GameManager.Instance == null || GameManager.Instance.State != GameState.Playing)
                    break;

                Vector2 dir = ((Vector2)player.position - (Vector2)transform.position).normalized;
                Vector3 pos = transform.position;
                pos += (Vector3)(dir * t.BossChargeSpeed * Time.deltaTime);
                pos.x = Mathf.Clamp(pos.x, -GameConfig.ArenaHalfWidth + 0.3f, GameConfig.ArenaHalfWidth - 0.3f);
                pos.y = Mathf.Clamp(pos.y, -GameConfig.ArenaHalfHeight + 0.3f, GameConfig.ArenaHalfHeight - 0.3f);
                pos.z = 0f;
                transform.position = pos;

                elapsed += Time.deltaTime;
                yield return null;
            }

            _state = BossState.Idle;
        }

        /// <summary>Near action: a radial blast centered on the boss that damages a nearby player.</summary>
        IEnumerator NearExplosion(GameTuning t)
        {
            _state = BossState.NearExplosion;

            // Expanding/fading visual.
            StartCoroutine(ExplosionVfx(transform.position, t.BossExplosionRadius));

            // Damage resolves once, on cast, against the current player position.
            Transform player = GameManager.Instance != null ? GameManager.Instance.Player : null;
            if (player != null)
            {
                float dist = Vector2.Distance(transform.position, player.position);
                if (dist < t.BossExplosionRadius)
                {
                    var ph = player.GetComponent<Health>();
                    Vector2 dir2 = ((Vector2)player.position - (Vector2)transform.position).normalized;
                    if (ph != null && ph.IsAlive &&
                        (PlayerStats.Instance == null || !PlayerStats.Instance.IsInvincible))
                        ph.TakeDamage(t.BossExplosionDamage, dir2);
                }
            }

            yield return new WaitForSeconds(0.5f);
            _state = BossState.Idle;
        }

        /// <summary>Near action: close in on the player for a fixed duration at a chase-speed multiple.</summary>
        IEnumerator NearChase(GameTuning t)
        {
            _state = BossState.NearChase;

            float elapsed = 0f;
            while (elapsed < t.BossChaseDuration)
            {
                if (GameManager.Instance == null || GameManager.Instance.State != GameState.Playing)
                    break;

                Transform player = GameManager.Instance.Player;
                if (player == null)
                    break;

                Vector2 dir = ((Vector2)player.position - (Vector2)transform.position).normalized;
                Vector3 pos = transform.position;
                pos += (Vector3)(dir * GameConfig.EnemyMoveSpeed * t.BossChaseSpeedMult * Time.deltaTime);
                pos.x = Mathf.Clamp(pos.x, -GameConfig.ArenaHalfWidth + 0.3f, GameConfig.ArenaHalfWidth - 0.3f);
                pos.y = Mathf.Clamp(pos.y, -GameConfig.ArenaHalfHeight + 0.3f, GameConfig.ArenaHalfHeight - 0.3f);
                pos.z = 0f;
                transform.position = pos;

                elapsed += Time.deltaTime;
                yield return null;
            }

            _state = BossState.Idle;
        }

        /// <summary>Expanding, fading ring used as the explosion telegraph/feedback.</summary>
        IEnumerator ExplosionVfx(Vector2 center, float radius)
        {
            var go = new GameObject("BossExplosionVfx");
            go.transform.position = new Vector3(center.x, center.y, 0f);

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = SpriteFactory.Circle;
            sr.color = GameTuning.Get().BossColor;
            sr.sortingOrder = 4;

            float t2 = 0f;
            const float dur = 0.5f;
            while (t2 < dur)
            {
                t2 += Time.deltaTime;
                float p = t2 / dur;
                go.transform.localScale = Vector3.one * radius * 2f * p;
                var c = sr.color;
                c.a = 1f - p;
                sr.color = c;
                yield return null;
            }

            Destroy(go);
        }

        void Die()
        {
            BossManager.Instance?.OnBossDefeated();
            Destroy(gameObject);
        }

        /// <summary>
        /// Builds the boss at <paramref name="pos"/>. Component order:
        /// SpriteRenderer → Health(Init) → EnemyAI(ChaseEnabled=false) → DamageFlash → EnemyBoss.
        /// Health is initialized before EnemyAI.OnEnable and EnemyBoss.Awake wire OnDied, so neither
        /// death handler fires spuriously at construction.
        /// </summary>
        public static EnemyBoss Spawn(Vector2 pos)
        {
            var tuning = GameTuning.Get();

            var go = new GameObject("Boss");
            go.transform.position = new Vector3(pos.x, pos.y, 0f);
            go.transform.localScale = Vector3.one * tuning.BossSize;

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = SpriteFactory.Square;
            sr.color = tuning.BossColor;
            sr.sortingOrder = 0;

            var health = go.AddComponent<Health>();
            health.Init(tuning.BossHP);

            var ai = go.AddComponent<EnemyAI>();
            ai.ChaseEnabled = false; // Boss moves itself.

            go.AddComponent<DamageFlash>();
            go.AddComponent<EnemyBoss>();

            return go.GetComponent<EnemyBoss>();
        }
    }
}
