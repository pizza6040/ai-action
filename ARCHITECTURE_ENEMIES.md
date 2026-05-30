# AI_action — Enemy Expansion & Balance System (Shared Spec v2)

## 追加機能概要

### 1. 新敵タイプ (レベル解禁)
| タイプ | 解禁Lv | 色 | 特徴 |
|--------|--------|-----|------|
| Basic  | 1      | 赤  | 既存：追跡のみ |
| Fast   | 3      | 水色 | 速度×1.5 |
| Ranged | 7      | 灰色 | 離れて射撃 |
| Swift  | 10     | 青  | 速度×2.0、HP×0.7 |
| Boss   | 9,19...| 橙  | 大型、多段攻撃 |

### 2. ボスシステム
- LevelSystem.Level % 10 == 9 → OnLevelUp後にBossManager.SpawnBoss()
- ボス生存中: さらなるレベルアップをブロック (XPは蓄積する)
- ボス撃破: BossManager.OnBossDefeated() → LevelSystem.UnblockProgress()

### 3. 重み付き選択
- Upgrade/Ability: weight = max(1, base - CurrentLevel×penalty)  → 育てるほど他が出やすい
- Immediate強: 初期weight低、Levelに比例して増加 (上限あり)
- 全て絶対最低weight=1 (プール内での比率は動的に変わるが常に選択可能)

### 4. Unity Inspector 調整可能
- GameTuning.cs (ScriptableObject) に全調整値
- Assets/Resources/GameTuning.asset として配置 (ない場合はデフォルト値で起動)
- 各システムは GameTuning.Get() で参照

---

## 新規API契約

### GameTuning (ScriptableObject) — backend担当
```
static GameTuning Get()  // Resources.Load + fallback to CreateInstance
// Enemy stats
float FastSpeedMult = 1.5f; Color FastColor;
float RangedHP = 40f; float RangedSpeed = 1.6f; float RangedRetreatDist = 4f;
float RangedShotInterval = 2.2f; Color RangedColor;
float SwiftSpeedMult = 2.0f; float SwiftHPMult = 0.7f; Color SwiftColor;
float BossHP = 500f; float BossSize = 2.0f; float BossShotInterval = 2.5f;
int BossShotCount = 8; float BossChargeInterval = 5f; Color BossColor;
// Spawn weights by player level
int FastUnlockLevel = 3; int RangedUnlockLevel = 7; int SwiftUnlockLevel = 10;
// At each unlock tier, weight arrays: [basicW, fastW, rangedW, swiftW]
// Tier0 (Lv1-2): [100,0,0,0] Tier1 (Lv3-6): [70,30,0,0]
// Tier2 (Lv7-9): [50,30,20,0] Tier3 (Lv10+): [40,25,20,15]
int[] Tier0Weights = {100,0,0,0};
int[] Tier1Weights = {70,30,0,0};
int[] Tier2Weights = {50,30,20,0};
int[] Tier3Weights = {40,25,20,15};
// Upgrade selection weights
int UpgradeBaseWeight = 100; int UpgradePenaltyPerLevel = 20;
int AbilityBaseWeight = 80;  int AbilityPenaltyPerLevel = 25;
// Immediate weights by strength (ImmHalfHeal=base 100 always, others scale)
int ImmHalfHealWeight = 100;
int ImmFullHealBase = 20;     int ImmFullHealPerLevel = 5;   int ImmFullHealMax = 100;
int ImmTempSpeedBase = 15;    int ImmTempSpeedPerLevel = 4;  int ImmTempSpeedMax = 80;
int ImmInvincibilityBase = 10;int ImmInvincibilityPerLevel=3;int ImmInvincibilityMax=60;
int ImmEnemyBurstBase = 5;    int ImmEnemyBurstPerLevel = 2; int ImmEnemyBurstMax = 50;
```

### BossManager (MonoBehaviour singleton) — backend担当
```
static BossManager Instance
bool IsBossAlive { get; }
event Action OnBossDefeated_Event;  // fired when boss dies
void SpawnBoss()            // called by LevelSystem; creates EnemyBoss at random edge
void OnBossDefeated()       // called by EnemyBoss.Die(); fires event, unblocks LevelSystem
```

### LevelSystem (modified) — backend担当
```
bool IsProgressBlocked { get; private set; }
void BlockProgress()        // called by BossManager before SpawnBoss
void UnblockProgress()      // called by BossManager.OnBossDefeated; retries pending XP
// AddXP: while(CurrentXP >= XPForNextLevel && !IsProgressBlocked) → level up
//        if IsProgressBlocked: clamp CurrentXP = XPForNextLevel - 1
```

### EnemyProjectile (MonoBehaviour) — general担当
```
// Enemy bullet: travels straight, damages player on distance-hit
static EnemyProjectile Spawn(Vector2 pos, Vector2 dir, float damage, Color color)
// In Update: check distance to GameManager.Instance.Player
// Cull: outside arena, or lifetime expired
```

### EnemyRanged (MonoBehaviour) — general担当
```
// Gray enemy: retreats from player, shoots periodically
// Uses same Die() registration pattern as EnemyAI (register to EnemyAI.All via composition? No.)
// EnemyRanged has its own Health, uses same GameManager.RegisterEnemy/UnregisterEnemy pattern
// BUT: must appear in EnemyAI.All for Projectile targeting → add to EnemyAI.All as a "fake" or...
// DESIGN: EnemyRanged wraps an EnemyAI component (both on same GO) but suppresses EnemyAI's chase
//         by: EnemyAI has a public bool ChaseEnabled = true; EnemyRanged sets it false
// Actually simpler: EnemyRanged.Spawn creates a GO with Health + EnemyAI(ChaseEnabled=false) + EnemyRanged
// EnemyAI handles registration/death; EnemyRanged handles custom movement + shooting
// PUBLIC: static EnemyRanged Spawn(Vector2 pos)
// EnemyAI.ChaseEnabled: new public bool field; EnemyAI.Update skips chase logic if !ChaseEnabled
```

### EnemyBoss (MonoBehaviour) — general担当
```
// Boss: large, multi-attack pattern, calls BossManager.OnBossDefeated on death
// Same pattern as EnemyRanged: uses EnemyAI for registration, EnemyBoss for behavior
// EnemyAI.ChaseEnabled = false (boss moves itself)
// static EnemyBoss Spawn(Vector2 pos)
// Behavior alternates: burst (8-way shots) ↔ charge (dash toward player)
// Health.OnDied → EnemyBoss.Die → BossManager.Instance.OnBossDefeated()
```

### Modified EnemyAI — general担当
```
// Add: public bool ChaseEnabled = true;  (default true preserves existing behavior)
// Add: static EnemyAI SpawnFast(Vector2 pos)  — cyan, EnemyMoveSpeed * FastSpeedMult
// Add: static EnemyAI SpawnSwift(Vector2 pos) — blue, EnemyMoveSpeed * SwiftSpeedMult, HP * SwiftHPMult
// Update(): early return if !ChaseEnabled (skip both chase and contact damage)
```

### Modified EnemySpawner — general担当
```
// Reads LevelSystem.Instance.Level to determine tier, then weighted random from GameTuning
// Boss exclusion: don't spawn regular enemies while BossManager.IsBossAlive (or reduce cap)
```

### Modified HUDController — frontend担当
```
// Add: BuildBossBar(canvas.transform) — creates boss HP bar (red/orange, center-top, initially hidden)
// Add: public void BindBossManager(BossManager bm) — subscribes to boss events
// Boss bar shows when boss is alive; "★ BOSS ★" label; fill driven by boss Health events
// Boss warning: briefly shows "BOSS INCOMING!" text when boss spawns
```

---

## 依存関係
- GameTuning: no dependencies (loaded from Resources)
- BossManager: depends on LevelSystem, EnemyBoss (to spawn it)
- LevelSystem (modified): depends on BossManager (null-safe)
- EnemyRanged/EnemyBoss: depend on EnemyAI (composition), EnemyProjectile, BossManager
- EnemySpawner: depends on LevelSystem, GameTuning, BossManager
- HUDController (modified): depends on BossManager, Health (boss)

## Bootstrap wiring (coordinator担当)
GameBootstrap.Build():
- var bossManager = new GameObject("BossManager").AddComponent<BossManager>()
- bossManager.Init(levelSystem)   // subscribe to LevelSystem.OnLevelUp
- hud.BindBossManager(bossManager)

## 既存コードへの影響
- EnemyAI.Update: ChaseEnabled チェックを追加 (既存行動は変わらない)
- LevelSystem.AddXP: IsProgressBlocked チェックを追加
- UpgradeRegistry.GetRandomChoices: Fisher-Yates → 重み付き選択に変更
- HUDController: ボスHPバー要素を追加 (既存要素はそのまま)
- GameBootstrap: BossManager生成・配線を追加
