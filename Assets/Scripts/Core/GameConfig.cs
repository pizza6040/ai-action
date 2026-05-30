using UnityEngine;

namespace AIAction
{
    /// <summary>
    /// Central tunable constants and color palette for the AI_action demo.
    /// Shared by all modules. Coordinate changes through the coordinator.
    /// </summary>
    public static class GameConfig
    {
        // Arena (world units, half-extents measured from the origin).
        public const float ArenaHalfWidth = 8f;
        public const float ArenaHalfHeight = 4.5f;

        // Player.
        public const float PlayerMoveSpeed = 6f;
        public const float PlayerMaxHealth = 100f;
        public const float PlayerSize = 0.6f;
        public const float FireCooldown = 0.18f;

        // Projectile.
        public const float ProjectileSpeed = 14f;
        public const float ProjectileDamage = 25f;
        public const float ProjectileLifetime = 2f;
        public const float ProjectileSize = 0.2f;

        // Enemy.
        public const float EnemyMoveSpeed = 2.2f;
        public const float EnemyMaxHealth = 50f;
        public const float EnemyContactDamage = 12f;
        public const float EnemyContactInterval = 0.6f;
        public const float EnemySize = 0.55f;
        public const int EnemyScoreValue = 10;

        // Spawning.
        public const float InitialSpawnInterval = 2.5f;
        public const float MinSpawnInterval = 0.6f;
        public const float SpawnRampPerSecond = 0.012f;
        public const int MaxEnemiesAlive = 60;

        // XP & Leveling.
        public const int EnemyXPValue = 5;
        public const int BaseXPPerLevel = 60;
        public const int XPScalePerLevel = 20; // Required XP = Base + Level * Scale

        // Ability tuning.
        public const float DashDistance1 = 3f;
        public const float DashDistance2 = 5f;
        public const float DashDistance3 = 7f;
        public const float DashCooldown1 = 4f;
        public const float DashCooldown2 = 3f;
        public const float DashCooldown3 = 2.5f;
        public const float ExplosionRadius1 = 2f;
        public const float ExplosionRadius2 = 3f;
        public const float ExplosionRadius3 = 4f;
        public const float ExplosionDamage1 = 30f;
        public const float ExplosionDamage2 = 55f;
        public const float ExplosionDamage3 = 90f;
        public const float ExplosionCooldown1 = 6f;
        public const float ExplosionCooldown2 = 5f;
        public const float ExplosionCooldown3 = 4f;
        public const float OrbitalRadius = 1.2f;
        public const float OrbitalSize = 0.25f;
        public const float OrbitalDamage1 = 16f;
        public const float OrbitalDamage2 = 25f;
        public const float OrbitalDamage3 = 40f;
        public const float OrbitalContactInterval = 0.35f;

        // Beam.
        public const float BeamDamage1 = 8f;   public const float BeamDamage2 = 12f;   public const float BeamDamage3 = 16f;   public const float BeamDamage4 = 20f;   public const float BeamDamage5 = 24f;
        public const float BeamWidth1 = 0.3f;  public const float BeamWidth2 = 0.4f;   public const float BeamWidth3 = 0.5f;   public const float BeamWidth4 = 0.6f;   public const float BeamWidth5 = 0.7f;
        public const float BeamInterval1 = 8f; public const float BeamInterval2 = 7f;   public const float BeamInterval3 = 6f;   public const float BeamInterval4 = 5f;   public const float BeamInterval5 = 4f;
        public const float BeamDuration = 1.2f;
        public const float BeamContactInterval = 0.167f; // ~10 frames at 60 FPS
        public const float BeamRange = 8f;

        // ChargeShot.
        public const float ChargeShotTime1 = 0.5f;  public const float ChargeShotTime2 = 0.4f;  public const float ChargeShotTime3 = 0.3f;  public const float ChargeShotTime4 = 0.2f;  public const float ChargeShotTime5 = 0.1f;
        public const float ChargeShotMult1 = 2f;    public const float ChargeShotMult2 = 3f;    public const float ChargeShotMult3 = 4f;    public const float ChargeShotMult4 = 5f;    public const float ChargeShotMult5 = 6f;

        // Palette.
        public static readonly Color PlayerColor = new Color(0.30f, 0.70f, 1.00f);
        public static readonly Color EnemyColor = new Color(1.00f, 0.35f, 0.30f);
        public static readonly Color ProjectileColor = new Color(1.00f, 0.90f, 0.30f);
        public static readonly Color ArenaColor = new Color(0.12f, 0.12f, 0.16f);
        public static readonly Color WallColor = new Color(0.25f, 0.25f, 0.32f);
        public static readonly Color XPBarColor = new Color(0.50f, 0.90f, 0.40f);
        public static readonly Color LevelTextColor = new Color(1.00f, 0.85f, 0.20f);
        public static readonly Color UpgradeCardColor = new Color(0.15f, 0.25f, 0.45f);
        public static readonly Color ImmediateCardColor = new Color(0.15f, 0.42f, 0.25f);
        public static readonly Color AbilityCardColor = new Color(0.45f, 0.28f, 0.08f);
        public static readonly Color OrbitalColor = new Color(0.55f, 0.90f, 1.00f);
        public static readonly Color ExplosionColor = new Color(1.00f, 0.55f, 0.15f);
        public static readonly Color DashColor = new Color(0.60f, 0.80f, 1.00f);
        public static readonly Color BeamColor = new Color(0.20f, 1.00f, 0.60f);
        public static readonly Color ChargeShotColor = new Color(1.00f, 1.00f, 0.00f);
    }
}
