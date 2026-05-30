using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace AIAction
{
    /// <summary>
    /// Routes chosen upgrades to their concrete effects. Lives on the player GO.
    /// Call BindRegistry(reg) from Bootstrap so this subscribes to OnUpgradeApplied.
    /// </summary>
    public class PlayerUpgrades : MonoBehaviour
    {
        public static PlayerUpgrades Instance { get; private set; }

        Health _playerHealth;
        UpgradeRegistry _reg;

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            _playerHealth = GetComponent<Health>();
        }

        void OnDestroy()
        {
            if (_reg != null) _reg.OnUpgradeApplied -= Apply;
            if (Instance == this) Instance = null;
        }

        public void BindRegistry(UpgradeRegistry reg)
        {
            if (_reg != null) _reg.OnUpgradeApplied -= Apply;
            _reg = reg;
            if (_reg != null) _reg.OnUpgradeApplied += Apply;
        }

        public void Apply(UpgradeId id, int newLevel)
        {
            var stats = PlayerStats.Instance;
            if (stats == null) return;

            switch (id)
            {
                case UpgradeId.MoveSpeed:   stats.AddMoveSpeedMult(0.08f); break;
                case UpgradeId.AttackSpeed: stats.AddFireCooldownMult(-0.10f); break;
                case UpgradeId.Damage:      stats.AddDamageMult(0.20f); break;
                case UpgradeId.MaxHealth:   ApplyMaxHealth(stats); break;
                case UpgradeId.Multishot:
                    // Lv1→+1, Lv2→+1, Lv3→+2 (total extra: 1,2,4)
                    if (newLevel <= 2) stats.AddExtraProjectile();
                    else { stats.AddExtraProjectile(); stats.AddExtraProjectile(); }
                    break;
                case UpgradeId.Pierce: stats.AddPierce(); break;

                case UpgradeId.ImmFullHeal:      _playerHealth?.Heal(_playerHealth.Max); break;
                case UpgradeId.ImmHalfHeal:      _playerHealth?.Heal(_playerHealth.Max * 0.5f); break;
                case UpgradeId.ImmTempSpeed:
                    StartCoroutine(TempBuffCoroutine(15f,
                        () => stats.AddMoveSpeedMult(0.80f),
                        () => stats.AddMoveSpeedMult(-0.80f)));
                    break;
                case UpgradeId.ImmInvincibility:
                    StartCoroutine(InvincibilityCoroutine(8f, stats)); break;
                case UpgradeId.ImmEnemyBurst:
                    foreach (var e in new List<EnemyAI>(EnemyAI.All))
                        e?.Health?.TakeDamage(9999f, Vector2.zero);
                    break;

                case UpgradeId.SlowerEnemies:
                    stats.SetSpawnRateMult(1.43f);
                    StartCoroutine(InvincibilityCoroutine(1f, stats));
                    break;
                case UpgradeId.HarderEnemies:
                    stats.SetHarderEnemiesMode(true);
                    stats.SetSpawnRateMult(0.5f);
                    stats.AddDamageMult(0.40f);
                    stats.AddFireCooldownMult(-0.20f);
                    stats.AddMoveSpeedMult(0.16f);
                    stats.AddMaxHealthBonus(20f);
                    ApplyMaxHealth(stats);
                    StartCoroutine(InvincibilityCoroutine(1f, stats));
                    break;

                case UpgradeId.AbilityDash:
                    if (newLevel == 1) { var a = gameObject.AddComponent<AbilityDash>(); stats.DashAbility = a; }
                    else stats.DashAbility?.LevelUpAbility();
                    break;
                case UpgradeId.AbilityExplosion:
                    if (newLevel == 1) { var a = gameObject.AddComponent<AbilityExplosion>(); stats.ExplosionAbility = a; }
                    else stats.ExplosionAbility?.LevelUpAbility();
                    break;
                case UpgradeId.AbilityOrbital:
                    if (newLevel == 1) { var a = gameObject.AddComponent<AbilityOrbital>(); stats.OrbitalAbility = a; }
                    else stats.OrbitalAbility?.LevelUpAbility();
                    break;
                case UpgradeId.AbilityBeam:
                    if (newLevel == 1) { var a = gameObject.AddComponent<AbilityBeam>(); stats.BeamAbility = a; }
                    else stats.BeamAbility?.LevelUpAbility();
                    break;

                case UpgradeId.HPNaturalRecovery:
                    stats.AddHPRecoveryOnKill(1);
                    break;

                case UpgradeId.Shrink:
                    gameObject.transform.localScale *= 0.9f;
                    break;

                case UpgradeId.AbilityChargeShot:
                    if (newLevel == 1) { var a = gameObject.AddComponent<AbilityChargeShot>(); stats.ChargeShotAbility = a; }
                    else stats.ChargeShotAbility?.LevelUpAbility();
                    break;
            }
        }

        void ApplyMaxHealth(PlayerStats stats)
        {
            if (_playerHealth == null) return;
            float ratio = _playerHealth.Max > 0f ? _playerHealth.Current / _playerHealth.Max : 1f;
            stats.AddMaxHealthBonus(20f);
            _playerHealth.Init(stats.EffectiveMaxHealth);
            // Restore the player's prior health ratio (Init sets Current=Max).
            if (ratio < 0.99f)
                _playerHealth.TakeDamage(stats.EffectiveMaxHealth * (1f - ratio), Vector2.zero);
        }

        IEnumerator TempBuffCoroutine(float dur, System.Action apply, System.Action remove)
        {
            apply();
            yield return new WaitForSecondsRealtime(dur);
            remove();
        }

        IEnumerator InvincibilityCoroutine(float dur, PlayerStats stats)
        {
            stats.PushInvincible();
            yield return new WaitForSecondsRealtime(dur);
            stats.PopInvincible();
        }
    }
}
