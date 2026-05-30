using UnityEngine;

namespace AIAction
{
    /// <summary>
    /// Spawns enemies along the arena edges while the game is Playing. The spawn interval shrinks
    /// over time (down to a floor), and spawning pauses when the live-enemy cap is reached.
    /// Enemy type is weighted based on player level (from LevelSystem) and GameTuning tier weights.
    /// While BossManager.IsBossAlive, no regular enemies spawn (to focus on the boss encounter).
    /// </summary>
    public class EnemySpawner : MonoBehaviour
    {
        float _spawnTimer;

        void OnEnable()
        {
            _spawnTimer = 0f;
        }

        void Update()
        {
            var manager = GameManager.Instance;
            if (manager == null || manager.State != GameState.Playing)
                return;

            if (BossManager.Instance?.IsBossAlive ?? false)
                return;

            _spawnTimer -= Time.deltaTime;
            if (_spawnTimer > 0f)
                return;

            var stats = PlayerStats.Instance;
            float interval = CurrentInterval(manager.ElapsedTime);
            if (stats != null) interval *= stats.SpawnRateMult;
            _spawnTimer = interval;

            int maxEnemies = GameConfig.MaxEnemiesAlive;
            if (stats != null && stats.HarderEnemiesMode) maxEnemies = (int)(maxEnemies * 2f);
            if (manager.EnemiesAlive >= maxEnemies)
                return;

            SpawnRandomEnemy();
        }

        void SpawnRandomEnemy()
        {
            var ls = LevelSystem.Instance;
            var tuning = GameTuning.Get();
            int playerLevel = ls != null ? ls.Level : 1;

            int[] baseWeights = tuning.GetSpawnWeights(playerLevel);
            int[] weights = (int[])baseWeights.Clone();

            // 初期敵以外の出現頻度をレベルに応じて調整
            // Lv1-2: ほぼ Basic のみ
            // Lv3+: 徐々に他の敵が増える
            float otherEnemyFactor = Mathf.Clamp01((playerLevel - 2f) / 8f);
            weights[1] = (int)(weights[1] * otherEnemyFactor);
            weights[2] = (int)(weights[2] * otherEnemyFactor);
            weights[3] = (int)(weights[3] * otherEnemyFactor);

            int tier = ChooseTierByWeight(weights);

            var pos = RandomEdgePosition();
            switch (tier)
            {
                case 0: EnemyAI.Spawn(pos); break;
                case 1: EnemyAI.SpawnFast(pos); break;
                case 2: EnemyRanged.Spawn(pos); break;
                case 3: EnemyAI.SpawnSwift(pos); break;
                default: EnemyAI.Spawn(pos); break;
            }
        }

        int ChooseTierByWeight(int[] weights)
        {
            int total = 0;
            foreach (int w in weights) total += w;
            if (total <= 0) return 0;

            int pick = Random.Range(0, total);
            int sum = 0;
            for (int i = 0; i < weights.Length; i++)
            {
                sum += weights[i];
                if (pick < sum) return i;
            }
            return weights.Length - 1;
        }

        static float CurrentInterval(float elapsed)
        {
            float interval = GameConfig.InitialSpawnInterval - elapsed * GameConfig.SpawnRampPerSecond;
            return Mathf.Max(GameConfig.MinSpawnInterval, interval);
        }

        static Vector2 RandomEdgePosition()
        {
            float hw = GameConfig.ArenaHalfWidth;
            float hh = GameConfig.ArenaHalfHeight;
            int edge = Random.Range(0, 4);
            switch (edge)
            {
                case 0: return new Vector2(Random.Range(-hw, hw), hh);
                case 1: return new Vector2(Random.Range(-hw, hw), -hh);
                case 2: return new Vector2(-hw, Random.Range(-hh, hh));
                default: return new Vector2(hw, Random.Range(-hh, hh));
            }
        }
    }
}
