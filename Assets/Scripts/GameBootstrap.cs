using UnityEngine;
using UnityEngine.SceneManagement;

namespace AIAction
{
    /// <summary>
    /// Assembles the entire scene at runtime — no scene authoring, prefabs, or inspector wiring.
    /// Press Play in SampleScene and everything (arena, player, level system, HUD) is created.
    /// Re-runs on every scene reload so GameManager.Restart() rebuilds the game cleanly.
    /// </summary>
    public static class GameBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            Build();
        }

        static void OnSceneLoaded(Scene scene, LoadSceneMode mode) => Build();

        static void Build()
        {
            if (GameManager.Instance != null) return;

            GameTuning.ClearCache();
            ConfigureCamera();
            BuildArena();

            // Core singletons — GameManager first so actors can resolve it in Awake/OnEnable.
            new GameObject("GameManager").AddComponent<GameManager>();
            var levelSystem     = new GameObject("LevelSystem").AddComponent<LevelSystem>();
            var upgradeRegistry = new GameObject("UpgradeRegistry").AddComponent<UpgradeRegistry>();
            var bossManager     = new GameObject("BossManager").AddComponent<BossManager>();
            bossManager.Init(levelSystem);

            var player = BuildPlayer();
            GameManager.Instance.Player = player.transform;

            // Wire upgrade registry → PlayerUpgrades (event-based; no circular dependency).
            player.GetComponent<PlayerUpgrades>().BindRegistry(upgradeRegistry);

            new GameObject("EnemySpawner").AddComponent<EnemySpawner>();

            BuildHud(player.GetComponent<Health>(), levelSystem, upgradeRegistry, bossManager);
        }

        static void ConfigureCamera()
        {
            var cam = Camera.main;
            if (cam == null)
            {
                var go = new GameObject("Main Camera") { tag = "MainCamera" };
                cam = go.AddComponent<Camera>();
            }
            cam.orthographic = true;
            cam.orthographicSize = GameConfig.ArenaHalfHeight + 0.6f;
            cam.transform.position = new Vector3(0f, 0f, -10f);
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.06f, 0.06f, 0.09f, 1f);
        }

        static void BuildArena()
        {
            var floor = Square("ArenaFloor", GameConfig.ArenaColor, -10);
            floor.transform.localScale = new Vector3(GameConfig.ArenaHalfWidth * 2f, GameConfig.ArenaHalfHeight * 2f, 1f);

            const float t = 0.25f;
            float w = GameConfig.ArenaHalfWidth, h = GameConfig.ArenaHalfHeight;
            Wall("WallTop",    new Vector2(0f,  h), new Vector2(w * 2f + t, t));
            Wall("WallBottom", new Vector2(0f, -h), new Vector2(w * 2f + t, t));
            Wall("WallLeft",   new Vector2(-w, 0f), new Vector2(t, h * 2f + t));
            Wall("WallRight",  new Vector2( w, 0f), new Vector2(t, h * 2f + t));
        }

        static void Wall(string name, Vector2 pos, Vector2 size)
        {
            var go = Square(name, GameConfig.WallColor, -5);
            go.transform.position = new Vector3(pos.x, pos.y, 0f);
            go.transform.localScale = new Vector3(size.x, size.y, 1f);
        }

        /// <summary>
        /// Component attachment order:
        /// SpriteRenderer → Health(Init) → DamageFlash → PlayerStats → PlayerUpgrades → PlayerController
        /// DamageFlash captures the correct base color before PlayerStats/Controller are added.
        /// PlayerStats must exist before PlayerController caches it in Awake.
        /// PlayerUpgrades.BindRegistry() is called after BuildPlayer() returns.
        /// </summary>
        static GameObject BuildPlayer()
        {
            var go = new GameObject("Player");
            go.transform.position = Vector3.zero;
            go.transform.localScale = Vector3.one * GameConfig.PlayerSize;

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = SpriteFactory.Square;
            sr.color = GameConfig.PlayerColor;
            sr.sortingOrder = 5;

            var health = go.AddComponent<Health>();
            health.Init(GameConfig.PlayerMaxHealth);

            go.AddComponent<DamageFlash>();
            go.AddComponent<PlayerStats>();
            go.AddComponent<InvincibilityFlash>();
            go.AddComponent<PlayerUpgrades>();
            go.AddComponent<PlayerController>();

            return go;
        }

        static void BuildHud(Health playerHealth, LevelSystem levelSystem, UpgradeRegistry upgradeRegistry, BossManager bossManager)
        {
            var hud = new GameObject("HUD").AddComponent<HUDController>();
            hud.Bind(playerHealth);
            hud.BindLevelSystem(levelSystem);
            hud.BindBossManager(bossManager);

            var levelUpUI = new GameObject("LevelUpUI").AddComponent<LevelUpUI>();
            levelUpUI.Bind(levelSystem, upgradeRegistry);

            new GameObject("AbilityHUD").AddComponent<AbilityHUD>();
        }

        static GameObject Square(string name, Color color, int sortingOrder)
        {
            var go = new GameObject(name);
            go.transform.position = Vector3.zero;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = SpriteFactory.Square;
            sr.color = color;
            sr.sortingOrder = sortingOrder;
            return go;
        }
    }
}
