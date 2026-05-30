using System.Collections;
using UnityEngine;

namespace AIAction
{
    /// <summary>
    /// Active dash (Space). Teleports the player along their last move direction with brief
    /// invincibility. Lv2 damages enemies on the path; Lv3 leaves 3 projectiles in the wake.
    /// </summary>
    public class AbilityDash : AbilityBase
    {
        public Vector2 LastMoveDir { get; set; } = Vector2.right;

        public override string AbilityName => "Dash";
        public override string AbilityKey => "Space";

        void Awake() { Level = 1; Cooldown = GameConfig.DashCooldown1; }

        public override void Activate()
        {
            if (!IsReady || Time.timeScale < 0.01f) return;

            Vector2 dir = LastMoveDir.sqrMagnitude > 1e-6f ? LastMoveDir.normalized : Vector2.right;
            float dist = Level == 1 ? GameConfig.DashDistance1
                       : Level == 2 ? GameConfig.DashDistance2
                                    : GameConfig.DashDistance3;

            Vector3 oldPos = transform.position;
            Vector3 newPos = oldPos + (Vector3)(dir * dist);
            newPos.x = Mathf.Clamp(newPos.x, -GameConfig.ArenaHalfWidth + 0.3f, GameConfig.ArenaHalfWidth - 0.3f);
            newPos.y = Mathf.Clamp(newPos.y, -GameConfig.ArenaHalfHeight + 0.3f, GameConfig.ArenaHalfHeight - 0.3f);
            newPos.z = 0f;
            transform.position = newPos;

            if (Level >= 2) DamageEnemiesOnPath(oldPos, newPos);
            if (Level >= 3) SpawnWakeProjectiles(oldPos, dir, dist);
            StartCoroutine(InvincibilityCoroutine(0.2f));
            StartCooldown();
        }

        void DamageEnemiesOnPath(Vector3 from, Vector3 to)
        {
            float pathDist = Vector2.Distance(from, to);
            if (pathDist <= 1e-6f) return;

            Vector2 pathDir = ((Vector2)(to - from)).normalized;
            float dmg = PlayerStats.Instance != null ? PlayerStats.Instance.ProjectileDamage : GameConfig.ProjectileDamage;
            float threshold = (GameConfig.PlayerSize + GameConfig.EnemySize) * 0.5f;

            for (int i = 0; i < EnemyAI.All.Count; i++)
            {
                var e = EnemyAI.All[i];
                if (e == null || e.Health == null || !e.Health.IsAlive) continue;
                Vector2 toEnemy = e.Position - (Vector2)from;
                float t = Vector2.Dot(toEnemy, pathDir);
                if (t < 0f || t > pathDist + 0.5f) continue;
                Vector2 closest = (Vector2)from + pathDir * t;
                if ((e.Position - closest).magnitude < threshold)
                    e.Health.TakeDamage(dmg, pathDir);
            }
        }

        void SpawnWakeProjectiles(Vector3 start, Vector2 dir, float dist)
        {
            for (int i = 0; i < 3; i++)
                Projectile.Spawn((Vector2)start + dir * (dist * (i + 1) / 4f), -dir);
        }

        IEnumerator InvincibilityCoroutine(float dur)
        {
            PlayerStats.Instance?.PushInvincible();
            yield return new WaitForSecondsRealtime(dur);
            PlayerStats.Instance?.PopInvincible();
        }

        protected override void OnLevelUp(int newLevel)
        {
            if (newLevel == 2) Cooldown = GameConfig.DashCooldown2;
            else if (newLevel == 3) Cooldown = GameConfig.DashCooldown3;
        }
    }
}
