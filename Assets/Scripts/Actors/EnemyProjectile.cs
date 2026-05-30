using System.Collections.Generic;
using UnityEngine;

namespace AIAction
{
    /// <summary>
    /// Enemy bullet: straight-line travel that damages the player on a distance hit.
    /// Distinct from <see cref="Projectile"/> (the player's bullet) — this one targets the
    /// player instead of <see cref="EnemyAI"/>. Damage, speed, and color are supplied by the
    /// firing enemy at spawn time so different attackers can share one bullet implementation.
    /// No physics — distance-based contact, self-culled on lifetime, arena exit, or hit.
    /// All spawned projectiles register in <see cref="Active"/> for efficient polling.
    /// </summary>
    public class EnemyProjectile : MonoBehaviour
    {
        /// <summary>All active enemy projectiles. Used by abilities (Orbital) to detect hits.</summary>
        public static readonly List<EnemyProjectile> Active = new List<EnemyProjectile>();

        Vector2 _velocity;
        Vector2 _dir;
        float _damage;
        float _life = 2.5f;

        const float DespawnMargin = 1f;

        /// <summary>
        /// Spawns an enemy bullet at <paramref name="pos"/> travelling along <paramref name="dir"/>.
        /// </summary>
        /// <param name="pos">World-space origin.</param>
        /// <param name="dir">Travel direction (normalized internally; falls back to up if zero).</param>
        /// <param name="damage">Damage dealt to the player on contact.</param>
        /// <param name="speed">Travel speed in world units per second.</param>
        /// <param name="color">Sprite tint, so each enemy type's bullets read distinctly.</param>
        public static EnemyProjectile Spawn(Vector2 pos, Vector2 dir, float damage, float speed, Color color)
        {
            var go = new GameObject("EnemyProjectile");
            go.transform.position = new Vector3(pos.x, pos.y, 0f);
            go.transform.localScale = Vector3.one * GameConfig.ProjectileSize;

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = SpriteFactory.Circle;
            sr.color = color;
            sr.sortingOrder = 1;

            var proj = go.AddComponent<EnemyProjectile>();
            Vector2 n = dir.sqrMagnitude > 1e-6f ? dir.normalized : Vector2.up;
            proj._dir = n;
            proj._velocity = n * speed;
            proj._damage = damage;

            Active.Add(proj);
            return proj;
        }

        void Update()
        {
            var manager = GameManager.Instance;
            if (manager != null && manager.State == GameState.GameOver)
                return;

            _life -= Time.deltaTime;
            if (_life <= 0f) { Despawn(); return; }

            // Straight-line travel.
            Vector3 pos = transform.position;
            pos += (Vector3)(_velocity * Time.deltaTime);
            pos.z = 0f;
            transform.position = pos;

            // Cull once past the arena edge (plus a small margin).
            if (Mathf.Abs(pos.x) > GameConfig.ArenaHalfWidth + DespawnMargin ||
                Mathf.Abs(pos.y) > GameConfig.ArenaHalfHeight + DespawnMargin)
            { Despawn(); return; }

            // Distance-based hit on the player (no colliders).
            Transform player = manager != null ? manager.Player : null;
            if (player == null)
                return;

            float range = (GameConfig.ProjectileSize + GameConfig.PlayerSize) * 0.5f;
            float distance = Vector2.Distance(pos, player.position);
            if (distance < range)
            {
                var ph = player.GetComponent<Health>();
                if (ph != null && ph.IsAlive &&
                    (PlayerStats.Instance == null || !PlayerStats.Instance.IsInvincible))
                {
                    ph.TakeDamage(_damage, _dir);
                    Despawn();
                }
            }
        }

        public void Despawn()
        {
            Active.Remove(this);
            Destroy(gameObject);
        }
    }
}
