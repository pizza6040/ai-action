using System.Collections.Generic;
using UnityEngine;

namespace AIAction
{
    /// <summary>
    /// Player bullet: straight-line travel, distance-based hit detection, optional pierce.
    /// Damage and pierce count are captured from PlayerStats at spawn time.
    /// </summary>
    public class Projectile : MonoBehaviour
    {
        Vector2 _velocity;
        float _life;
        float _damage;
        int _pierceLeft;
        readonly HashSet<EnemyAI> _hitEnemies = new HashSet<EnemyAI>();

        const float DespawnMargin = 1f;

        public static Projectile Spawn(Vector2 pos, Vector2 dir)
        {
            var go = new GameObject("Projectile");
            go.transform.position = new Vector3(pos.x, pos.y, 0f);
            go.transform.localScale = Vector3.one * GameConfig.ProjectileSize;

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = SpriteFactory.Circle;
            sr.color = GameConfig.ProjectileColor;
            sr.sortingOrder = 1;

            var proj = go.AddComponent<Projectile>();
            Vector2 n = dir.sqrMagnitude > 1e-6f ? dir.normalized : Vector2.right;
            proj._velocity = n * GameConfig.ProjectileSpeed;
            proj._life = GameConfig.ProjectileLifetime;

            var stats = PlayerStats.Instance;
            proj._damage = stats != null ? stats.ProjectileDamage : GameConfig.ProjectileDamage;
            proj._pierceLeft = stats != null ? stats.PierceCount : 0;

            return proj;
        }

        public void SetDamageMultiplier(float mult)
        {
            _damage *= mult;
        }

        void Update()
        {
            if (GameManager.Instance != null && GameManager.Instance.State == GameState.GameOver) return;

            _life -= Time.deltaTime;
            if (_life <= 0f) { Destroy(gameObject); return; }

            Vector3 pos = transform.position;
            pos += (Vector3)(_velocity * Time.deltaTime);
            pos.z = 0f;
            transform.position = pos;

            if (Mathf.Abs(pos.x) > GameConfig.ArenaHalfWidth + DespawnMargin ||
                Mathf.Abs(pos.y) > GameConfig.ArenaHalfHeight + DespawnMargin)
            { Destroy(gameObject); return; }

            TryHitNearestEnemy(pos);
        }

        void TryHitNearestEnemy(Vector2 selfPos)
        {
            float range = (GameConfig.ProjectileSize + GameConfig.EnemySize) * 0.5f;
            float rangeSqr = range * range;

            EnemyAI nearest = null;
            float nearestSqr = float.MaxValue;

            for (int i = 0; i < EnemyAI.All.Count; i++)
            {
                var e = EnemyAI.All[i];
                if (e == null || e.Health == null || !e.Health.IsAlive) continue;
                if (_hitEnemies.Contains(e)) continue;
                float sqr = (e.Position - selfPos).sqrMagnitude;
                if (sqr <= rangeSqr && sqr < nearestSqr) { nearestSqr = sqr; nearest = e; }
            }

            if (nearest == null) return;

            Vector2 hitDir = _velocity.sqrMagnitude > 1e-6f ? _velocity.normalized : Vector2.zero;
            float dmg = _damage > 0f ? _damage : GameConfig.ProjectileDamage;
            nearest.Health.TakeDamage(dmg, hitDir);
            _hitEnemies.Add(nearest);

            if (_pierceLeft > 0) _pierceLeft--;
            else Destroy(gameObject);
        }
    }
}
