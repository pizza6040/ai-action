using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace AIAction
{
    /// <summary>
    /// Area-of-effect blast (Q key, also auto-fires when 3+ enemies are in range).
    /// Lv1: radius 2, dmg 30, 6s CD. Lv2: radius 3, dmg 55, 5s CD. Lv3: radius 4, dmg 90, 4s CD + knockback.
    /// </summary>
    public class AbilityExplosion : AbilityBase
    {
        public override string AbilityName => "Explosion";
        public override string AbilityKey => "Q/Auto";

        void Awake() { Level = 1; Cooldown = GameConfig.ExplosionCooldown1; }

        public override void Activate()
        {
            if (!IsReady || Time.timeScale < 0.01f) return;

            float radius = Level == 1 ? GameConfig.ExplosionRadius1
                         : Level == 2 ? GameConfig.ExplosionRadius2
                                      : GameConfig.ExplosionRadius3;
            float dmg = Level == 1 ? GameConfig.ExplosionDamage1
                      : Level == 2 ? GameConfig.ExplosionDamage2
                                   : GameConfig.ExplosionDamage3;
            Vector2 center = transform.position;

            var targets = new List<EnemyAI>(EnemyAI.All);
            foreach (var e in targets)
            {
                if (e == null || e.Health == null || !e.Health.IsAlive) continue;
                float d = (e.Position - center).magnitude;
                if (d >= radius) continue;

                Vector2 dir = d > 1e-6f ? (e.Position - center).normalized : Vector2.up;
                e.Health.TakeDamage(dmg, dir);
                if (Level >= 3 && e != null)
                    e.transform.position += (Vector3)(dir * 1.0f);
            }

            StartCoroutine(ExplosionVfxCoroutine(center, radius));
            StartCooldown();
        }

        IEnumerator ExplosionVfxCoroutine(Vector2 center, float radius)
        {
            var go = new GameObject("ExplosionVfx");
            go.transform.position = new Vector3(center.x, center.y, 0f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = SpriteFactory.Circle;
            sr.color = GameConfig.ExplosionColor;
            sr.sortingOrder = 3;

            float t = 0f;
            const float dur = 0.4f;
            while (t < dur)
            {
                t += Time.deltaTime;
                float progress = t / dur;
                go.transform.localScale = Vector3.one * (radius * 2f * progress);
                var c = sr.color; c.a = 1f - progress; sr.color = c;
                yield return null;
            }
            Destroy(go);
        }

        // Override to add auto-activation check; base.Update() handles cooldown first.
        protected override void Update()
        {
            base.Update();

            if (!IsReady || Time.timeScale < 0.01f) return;
            if (GameManager.Instance == null || GameManager.Instance.State != GameState.Playing) return;

            float radius = Level == 1 ? GameConfig.ExplosionRadius1
                         : Level == 2 ? GameConfig.ExplosionRadius2
                                      : GameConfig.ExplosionRadius3;
            Vector2 center = transform.position;
            int count = 0;
            for (int i = 0; i < EnemyAI.All.Count; i++)
            {
                var e = EnemyAI.All[i];
                if (e != null && e.Health != null && e.Health.IsAlive && (e.Position - center).magnitude < radius)
                    count++;
            }
            if (count >= 3) Activate();
        }

        protected override void OnLevelUp(int newLevel)
        {
            if (newLevel == 2) Cooldown = GameConfig.ExplosionCooldown2;
            else if (newLevel == 3) Cooldown = GameConfig.ExplosionCooldown3;
        }
    }
}
