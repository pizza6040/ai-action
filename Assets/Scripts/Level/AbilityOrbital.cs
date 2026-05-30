using System.Collections.Generic;
using UnityEngine;

namespace AIAction
{
    /// <summary>
    /// Passive orbital bullets that circle the player and deal contact damage to enemies.
    /// Lv1: 1 bullet, 180°/s, dmg 10. Lv2: 2 bullets, 220°/s, dmg 15. Lv3: 3 bullets, 260°/s, dmg 25.
    /// </summary>
    public class AbilityOrbital : AbilityBase
    {
        readonly List<GameObject> _orbitals = new List<GameObject>();
        readonly List<float> _recoveryTimers = new List<float>();
        readonly Dictionary<EnemyAI, float> _contactTimers = new Dictionary<EnemyAI, float>();
        float _angle;

        float CurrentSpeed  => Level == 1 ? 180f : Level == 2 ? 220f : 260f;
        float CurrentDamage => Level == 1 ? GameConfig.OrbitalDamage1
                             : Level == 2 ? GameConfig.OrbitalDamage2
                                          : GameConfig.OrbitalDamage3;

        public override string AbilityName => "Orbital";
        public override string AbilityKey  => "Auto";

        void Awake() { Level = 1; Cooldown = 0f; }
        void Start() { CreateOrbitals(Level); }

        public override void Activate() { } // passive

        // Override to add orbital logic; base.Update() handles cooldown (no-op since Cooldown=0).
        protected override void Update()
        {
            base.Update();

            if (GameManager.Instance == null || GameManager.Instance.State != GameState.Playing) return;

            _angle += CurrentSpeed * Time.deltaTime;
            UpdateOrbitalPositions();
            UpdateRecovery();
            CheckContacts();
            CheckProjectileCollisions();
        }

        void UpdateOrbitalPositions()
        {
            int n = _orbitals.Count;
            if (n == 0) return;
            Vector2 center = transform.position;
            for (int i = 0; i < n; i++)
            {
                if (_orbitals[i] == null) continue;
                float a = (_angle + 360f / n * i) * Mathf.Deg2Rad;
                Vector2 pos = center + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * GameConfig.OrbitalRadius;
                _orbitals[i].transform.position = new Vector3(pos.x, pos.y, 0f);
            }
        }

        void UpdateRecovery()
        {
            for (int i = 0; i < _recoveryTimers.Count; i++)
            {
                if (_recoveryTimers[i] > 0f)
                {
                    _recoveryTimers[i] -= Time.deltaTime;
                    if (_recoveryTimers[i] <= 0f && _orbitals[i] != null)
                        _orbitals[i].SetActive(true);
                }
            }
        }

        void CheckContacts()
        {
            float range = (GameConfig.OrbitalSize + GameConfig.EnemySize) * 0.5f;

            // Clean up timers for dead/null enemies.
            List<EnemyAI> toRemove = null;
            foreach (var kv in _contactTimers)
                if (kv.Key == null || kv.Key.Health == null || !kv.Key.Health.IsAlive)
                    (toRemove ??= new List<EnemyAI>()).Add(kv.Key);
            if (toRemove != null)
                foreach (var k in toRemove) _contactTimers.Remove(k);

            // Tick contact cooldowns.
            var keys = new List<EnemyAI>(_contactTimers.Keys);
            foreach (var k in keys) _contactTimers[k] -= Time.deltaTime;

            // Check each orbital vs each enemy.
            for (int o = 0; o < _orbitals.Count; o++)
            {
                if (_orbitals[o] == null || !_orbitals[o].activeSelf) continue;
                Vector2 oPos = _orbitals[o].transform.position;

                for (int i = 0; i < EnemyAI.All.Count; i++)
                {
                    var e = EnemyAI.All[i];
                    if (e == null || e.Health == null || !e.Health.IsAlive) continue;
                    if ((e.Position - oPos).magnitude >= range) continue;

                    if (!_contactTimers.TryGetValue(e, out float timer) || timer <= 0f)
                    {
                        Vector2 dir = (e.Position - oPos);
                        dir = dir.sqrMagnitude > 1e-6f ? dir.normalized : Vector2.up;
                        e.Health.TakeDamage(CurrentDamage, dir);
                        _contactTimers[e] = GameConfig.OrbitalContactInterval;

                        _orbitals[o].SetActive(false);
                        _recoveryTimers[o] = 0.3f;
                        break;
                    }
                }
            }
        }

        void CheckProjectileCollisions()
        {
            float range = GameConfig.OrbitalSize * 0.6f;

            for (int p = EnemyProjectile.Active.Count - 1; p >= 0; p--)
            {
                var proj = EnemyProjectile.Active[p];
                if (proj == null) continue;
                Vector2 projPos = proj.transform.position;

                for (int i = 0; i < _orbitals.Count; i++)
                {
                    if (_orbitals[i] == null || !_orbitals[i].activeSelf) continue;
                    Vector2 oPos = _orbitals[i].transform.position;

                    if (Vector2.Distance(projPos, oPos) < range)
                    {
                        _orbitals[i].SetActive(false);
                        _recoveryTimers[i] = 0.5f;
                        proj.Despawn();
                        break;
                    }
                }
            }
        }

        void CreateOrbitals(int level)
        {
            foreach (var g in _orbitals) if (g != null) Destroy(g);
            _orbitals.Clear();
            _recoveryTimers.Clear();

            int count = level * 2;
            for (int i = 0; i < count; i++)
            {
                var go = new GameObject("Orbital_" + i);
                go.transform.position = transform.position;
                go.transform.localScale = Vector3.one * GameConfig.OrbitalSize;
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = SpriteFactory.Circle;
                sr.color = GameConfig.OrbitalColor;
                sr.sortingOrder = 2;
                _orbitals.Add(go);
                _recoveryTimers.Add(0f);
            }
        }

        protected override void OnLevelUp(int newLevel)
        {
            CreateOrbitals(newLevel);
        }

        void OnDestroy()
        {
            foreach (var g in _orbitals) if (g != null) Destroy(g);
            _orbitals.Clear();
            _recoveryTimers.Clear();
        }
    }
}
