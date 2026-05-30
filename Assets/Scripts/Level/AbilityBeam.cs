using System.Collections.Generic;
using UnityEngine;

namespace AIAction
{
    /// <summary>
    /// Beam ability: fires a beam every m seconds for n duration, hitting enemies in a line.
    /// Enemies in the beam take l damage every 10 frames (~0.167s at 60 FPS).
    /// Lv1: m=2s, width=0.3, l=8 | ... | Lv5: m=1.2s, width=0.7, l=24
    /// </summary>
    public class AbilityBeam : AbilityBase
    {
        GameObject _beamGO;
        LineRenderer _lineRenderer;
        float _beamDurationRemaining;
        Vector2 _beamDirection = Vector2.up;
        readonly Dictionary<EnemyAI, float> _contactTimers = new Dictionary<EnemyAI, float>();

        float CurrentInterval => Level == 1 ? GameConfig.BeamInterval1
                               : Level == 2 ? GameConfig.BeamInterval2
                               : Level == 3 ? GameConfig.BeamInterval3
                               : Level == 4 ? GameConfig.BeamInterval4
                                            : GameConfig.BeamInterval5;

        float CurrentWidth => Level == 1 ? GameConfig.BeamWidth1
                            : Level == 2 ? GameConfig.BeamWidth2
                            : Level == 3 ? GameConfig.BeamWidth3
                            : Level == 4 ? GameConfig.BeamWidth4
                                         : GameConfig.BeamWidth5;

        float CurrentDamage => Level == 1 ? GameConfig.BeamDamage1
                             : Level == 2 ? GameConfig.BeamDamage2
                             : Level == 3 ? GameConfig.BeamDamage3
                             : Level == 4 ? GameConfig.BeamDamage4
                                          : GameConfig.BeamDamage5;

        public override string AbilityName => "Beam";
        public override string AbilityKey  => "Auto";

        void Awake()
        {
            Level = 1;
            Cooldown = CurrentInterval;
            _beamDurationRemaining = 0f;
            CreateBeamObject();
        }

        void CreateBeamObject()
        {
            _beamGO = new GameObject("Beam");
            _beamGO.transform.SetParent(transform, false);
            _lineRenderer = _beamGO.AddComponent<LineRenderer>();
            _lineRenderer.material = new Material(Shader.Find("Sprites/Default"));
            _lineRenderer.startWidth = CurrentWidth;
            _lineRenderer.endWidth = CurrentWidth;
            _lineRenderer.startColor = GameConfig.BeamColor;
            _lineRenderer.endColor = GameConfig.BeamColor;
            _lineRenderer.sortingOrder = 1;
            _beamGO.SetActive(false);
        }

        public override void Activate()
        {
            if (GameManager.Instance == null || GameManager.Instance.State != GameState.Playing) return;
            _beamDurationRemaining = GameConfig.BeamDuration;
        }

        protected override void Update()
        {
            base.Update();

            if (GameManager.Instance == null || GameManager.Instance.State != GameState.Playing) return;

            if (IsReady)
            {
                Activate();
                CooldownRemaining = CurrentInterval;
            }

            if (_beamDurationRemaining > 0f)
            {
                _beamDurationRemaining -= Time.deltaTime;
                UpdateBeam();
                CheckBeamContacts();
            }
            else
            {
                if (_beamGO.activeSelf) _beamGO.SetActive(false);
            }
        }

        void UpdateBeam()
        {
            var player = GameManager.Instance?.Player;
            if (player == null) return;

            Vector2 start = player.position;
            FindFarthestEnemy(start);
            Vector2 end = start + _beamDirection * GameConfig.BeamRange;

            _lineRenderer.SetPosition(0, new Vector3(start.x, start.y, 0f));
            _lineRenderer.SetPosition(1, new Vector3(end.x, end.y, 0f));

            if (!_beamGO.activeSelf) _beamGO.SetActive(true);
        }

        void FindFarthestEnemy(Vector2 playerPos)
        {
            EnemyAI farthest = null;
            float maxDist = 0f;

            var enemyList = new List<EnemyAI>(EnemyAI.All);
            foreach (var e in enemyList)
            {
                if (e == null || e.Health == null || !e.Health.IsAlive) continue;
                float dist = Vector2.Distance(e.Position, playerPos);
                if (dist > maxDist)
                {
                    maxDist = dist;
                    farthest = e;
                }
            }

            if (farthest != null)
                _beamDirection = (farthest.Position - playerPos).normalized;
        }

        void CheckBeamContacts()
        {
            var player = GameManager.Instance?.Player;
            if (player == null) return;

            Vector2 start = player.position;
            Vector2 end = start + _beamDirection * GameConfig.BeamRange;
            float range = CurrentWidth * 0.5f;

            List<EnemyAI> toRemove = null;
            foreach (var kv in _contactTimers)
                if (kv.Key == null || kv.Key.Health == null || !kv.Key.Health.IsAlive)
                    (toRemove ??= new List<EnemyAI>()).Add(kv.Key);
            if (toRemove != null)
                foreach (var k in toRemove) _contactTimers.Remove(k);

            var keys = new List<EnemyAI>(_contactTimers.Keys);
            foreach (var k in keys) _contactTimers[k] -= Time.deltaTime;

            foreach (var e in EnemyAI.All)
            {
                if (e == null || e.Health == null || !e.Health.IsAlive) continue;

                Vector2 ePos = e.Position;
                float dist = DistanceToLineSegment(ePos, start, end);
                if (dist >= range) continue;

                if (!_contactTimers.TryGetValue(e, out float timer) || timer <= 0f)
                {
                    e.Health.TakeDamage(CurrentDamage, _beamDirection);
                    _contactTimers[e] = GameConfig.BeamContactInterval;
                }
            }
        }

        float DistanceToLineSegment(Vector2 point, Vector2 lineStart, Vector2 lineEnd)
        {
            Vector2 pa = point - lineStart;
            Vector2 ba = lineEnd - lineStart;
            float h = Mathf.Clamp01(Vector2.Dot(pa, ba) / Vector2.Dot(ba, ba));
            return Vector2.Distance(pa - ba * h, Vector2.zero);
        }

        protected override void OnLevelUp(int newLevel)
        {
            Cooldown = CurrentInterval;
            if (_lineRenderer != null)
            {
                _lineRenderer.startWidth = CurrentWidth;
                _lineRenderer.endWidth = CurrentWidth;
            }
        }

        void OnDestroy()
        {
            if (_beamGO != null) Destroy(_beamGO);
            _contactTimers.Clear();
        }
    }
}
