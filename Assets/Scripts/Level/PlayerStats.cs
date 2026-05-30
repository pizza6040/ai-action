using UnityEngine;

namespace AIAction
{
    /// <summary>
    /// Central stat hub for the player. Upgrades modify the internal multipliers/counters;
    /// PlayerController and Projectile read the computed finals. Ability slots (typed as AbilityBase)
    /// are assigned by PlayerUpgrades after AddComponent.
    /// </summary>
    public class PlayerStats : MonoBehaviour
    {
        public static PlayerStats Instance { get; private set; }

        float _moveSpeedMult = 1f;
        float _fireCooldownMult = 1f;
        float _damageMult = 1f;
        float _maxHealthBonus = 0f;
        int _extraProjectiles = 0;
        int _pierceCount = 0;
        float _spawnRateMult = 1f;
        bool _harderEnemiesMode = false;
        int _hpRecoveryOnKill = 0;
        bool _isChargingShot;

        // Computed finals
        public float MoveSpeed => GameConfig.PlayerMoveSpeed * _moveSpeedMult;
        public float FireCooldown => GameConfig.FireCooldown * Mathf.Max(0.05f, _fireCooldownMult);
        public float ProjectileDamage => GameConfig.ProjectileDamage * _damageMult;
        public float EffectiveMaxHealth => GameConfig.PlayerMaxHealth + _maxHealthBonus;
        public int ExtraProjectiles => _extraProjectiles;
        public int PierceCount => _pierceCount;
        public float SpawnRateMult => _spawnRateMult;
        public bool HarderEnemiesMode => _harderEnemiesMode;
        public int HPRecoveryOnKill => _hpRecoveryOnKill;
        public bool IsChargingShot => _isChargingShot;

        public void SetSpawnRateMult(float mult) { _spawnRateMult = mult; }
        public void SetHarderEnemiesMode(bool harder) { _harderEnemiesMode = harder; }
        public void AddHPRecoveryOnKill(int amount) { _hpRecoveryOnKill += amount; }
        public void SetIsChargingShot(bool charging) { _isChargingShot = charging; }

        // Ability slots (AbilityBase; set by PlayerUpgrades after AddComponent)
        public AbilityBase DashAbility { get; set; }
        public AbilityBase ExplosionAbility { get; set; }
        public AbilityBase OrbitalAbility { get; set; }
        public AbilityBase BeamAbility { get; set; }
        public AbilityBase ChargeShotAbility { get; set; }

        // Reference-counted so multiple overlapping invincibility sources (Dash + ImmInvincibility)
        // don't cancel each other when the shorter one expires.
        int _invincibleRefs;
        public bool IsInvincible => _invincibleRefs > 0;
        public void PushInvincible() { _invincibleRefs++; }
        public void PopInvincible()  { _invincibleRefs = Mathf.Max(0, _invincibleRefs - 1); }

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void AddMoveSpeedMult(float delta)   { _moveSpeedMult += delta; }
        public void AddFireCooldownMult(float delta) { _fireCooldownMult += delta; }
        public void AddDamageMult(float delta)       { _damageMult += delta; }
        public void AddMaxHealthBonus(float amount)  { _maxHealthBonus += amount; }
        public void AddExtraProjectile()             { _extraProjectiles++; }
        public void AddPierce()                      { _pierceCount++; }
    }
}
