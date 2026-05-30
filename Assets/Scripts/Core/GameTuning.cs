using UnityEngine;

namespace AIAction
{
    /// <summary>
    /// All tunable gameplay values in one place. Create an instance via
    /// Assets → Create → AI Action → Game Tuning and save it as
    /// Assets/Resources/GameTuning.asset to override the built-in defaults.
    /// If the asset is absent, GameTuning.Get() returns a CreateInstance default.
    /// </summary>
    [CreateAssetMenu(menuName = "AI Action/Game Tuning", fileName = "GameTuning")]
    public class GameTuning : ScriptableObject
    {
        static GameTuning _instance;

        /// <summary>
        /// Loads from Resources/GameTuning or falls back to a default instance.
        /// Cached after first load; call only at gameplay start or after scene load.
        /// </summary>
        public static GameTuning Get()
        {
            if (_instance == null)
                _instance = Resources.Load<GameTuning>("GameTuning") ?? CreateInstance<GameTuning>();
            return _instance;
        }

        /// <summary>Clears the cached instance (called on scene reload by Bootstrap).</summary>
        public static void ClearCache() { _instance = null; }

        // ---- Fast Enemy (unlocked at FastUnlockLevel) --------------------------
        [Header("Fast Enemy (Lv3+)")]
        public float FastSpeedMult = 1.5f;
        public Color FastColor = new Color(0.30f, 0.90f, 1.00f);

        // ---- Ranged Enemy (unlocked at RangedUnlockLevel) ----------------------
        [Header("Ranged Enemy (Lv7+)")]
        public float RangedHP = 40f;
        public float RangedSpeed = 1.6f;
        public float RangedRetreatDist = 4.0f;
        public float RangedShotInterval = 2.2f;
        public float RangedBulletDamage = 10f;
        public float RangedBulletSpeed = 6f;
        public Color RangedColor = new Color(0.60f, 0.60f, 0.60f);

        // ---- Swift Enemy (unlocked at SwiftUnlockLevel) ------------------------
        [Header("Swift Enemy (Lv10+)")]
        public float SwiftSpeedMult = 2.0f;
        public float SwiftHPMult = 0.7f;
        public Color SwiftColor = new Color(0.30f, 0.50f, 1.00f);

        // ---- Boss --------------------------------------------------------------
        [Header("Boss (appears at levels 9, 19, 29 …)")]
        public float BossHP = 500f;
        public float BossSize = 1.8f;
        public Color BossColor = new Color(0.80f, 0.05f, 0.05f);
        public float BossNearThreshold = 3.5f;
        public float BossFarActionInterval = 3.5f;
        public float BossNearActionInterval = 2.5f;

        [Header("Boss Far Actions")]
        public float BossBulletSpeed = 9f;
        public float BossBulletDamage = 18f;
        public int BossVolleyCount = 3;
        public float BossVolleyDelay = 0.25f;
        public float BossParallelOffset = 0.5f;
        public float BossChargeDuration = 1.2f;
        public float BossChargeSpeed = 9f;

        [Header("Boss Near Actions")]
        public float BossExplosionRadius = 2.5f;
        public float BossExplosionDamage = 30f;
        public float BossChaseDuration = 2.0f;
        public float BossChaseSpeedMult = 1.3f;

        // ---- Spawn tier unlock levels -----------------------------------------
        [Header("Enemy Tier Unlock Levels")]
        public int FastUnlockLevel = 3;
        public int RangedUnlockLevel = 7;
        public int SwiftUnlockLevel = 10;

        [Header("Spawn Weights per Tier  [Basic, Fast, Ranged, Swift]")]
        public int[] Tier0Weights = { 100,  0,  0,  0 }; // Lv 1-2
        public int[] Tier1Weights = {  70, 30,  0,  0 }; // Lv 3-6
        public int[] Tier2Weights = {  50, 30, 20,  0 }; // Lv 7-9
        public int[] Tier3Weights = {  40, 25, 20, 15 }; // Lv 10+

        // ---- Upgrade selection weights ----------------------------------------
        [Header("Upgrade / Ability Selection Weights")]
        public int UpgradeBaseWeight = 100;
        public int UpgradePenaltyPerLevel = 20;
        public int AbilityBaseWeight = 80;
        public int AbilityPenaltyPerLevel = 25;

        [Header("Immediate Effect Weights  (lower base = rarer at low level)")]
        public int ImmHalfHealWeight = 100;
        public int ImmFullHealBase = 20;       public int ImmFullHealPerLevel = 5;
        public int ImmFullHealMax = 100;
        public int ImmTempSpeedBase = 15;      public int ImmTempSpeedPerLevel = 4;
        public int ImmTempSpeedMax = 80;
        public int ImmInvincibilityBase = 10;  public int ImmInvincibilityPerLevel = 3;
        public int ImmInvincibilityMax = 60;
        public int ImmEnemyBurstBase = 5;      public int ImmEnemyBurstPerLevel = 2;
        public int ImmEnemyBurstMax = 50;
        public int MinAbsoluteWeight = 1;

        // ---- Helper -----------------------------------------------------------

        /// <summary>Returns the spawn-weight array for the given player level.</summary>
        public int[] GetSpawnWeights(int playerLevel)
        {
            if (playerLevel < FastUnlockLevel) return Tier0Weights;
            if (playerLevel < RangedUnlockLevel) return Tier1Weights;
            if (playerLevel < SwiftUnlockLevel) return Tier2Weights;
            return Tier3Weights;
        }
    }
}
