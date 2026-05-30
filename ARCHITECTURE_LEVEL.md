# AI_action — Level-Up System (Shared Spec v1)

3-agent shared contract for the level-up feature addition.
All agents read this first. Public APIs are pinned — do NOT change signatures.
Coordinator (main) handles: GameConfig (done), EnemyAI, GameBootstrap modifications.

---

## Feature Overview

On enemy kill → XP accumulated in LevelSystem → level up triggers LevelUpUI.
LevelUpUI pauses game (Time.timeScale=0), shows 3 random choice cards.
Player presses 1/2/3 to pick. Choice is applied immediately. Game resumes.

### Three choice categories (UpgradeCategory enum):
- **Upgrade** (強化): Permanent stat boosts with individual levels (max 5 or 3)
- **Immediate** (即時効果): One-time effect applied right now (heal, temp buff, nuke)
- **Ability** (能力): Active/passive skill with 3 levels; re-choosing levels it up

---

## Existing Codebase (do not break)
- `IDamageable`: TakeDamage(float, Vector2)
- `Health`: Init(float), TakeDamage, Heal, Current/Max/IsAlive, OnHealthChanged/OnDamaged/OnDied
- `GameManager.Instance`: State(GameState), Score, EnemiesAlive, ElapsedTime, Player(Transform)
  events: OnScoreChanged, OnEnemiesAliveChanged, OnStateChanged
  methods: AddScore, RegisterEnemy, UnregisterEnemy, TriggerGameOver, Restart
- `GameState` enum: Playing, GameOver
- `GameConfig`: all original + new XP/ability/color constants (already added by coordinator)
- `SpriteFactory.Square`, `SpriteFactory.Circle`
- namespace `AIAction`, new Input System (Keyboard.current / Mouse.current), no physics colliders

---

## New Files — Pinned Public APIs

### [backend] Assets/Scripts/Level/UpgradeType.cs
```
namespace AIAction {
  public enum UpgradeCategory { Upgrade, Immediate, Ability }
  public enum UpgradeId {
    // Upgrades (permanent, individual levels)
    MoveSpeed, AttackSpeed, Damage, MaxHealth, Multishot, Pierce,
    // Immediates (one-time effects)
    ImmFullHeal, ImmHalfHeal, ImmTempSpeed, ImmInvincibility, ImmEnemyBurst,
    // Abilities (active/passive skills with own levels 1-3)
    AbilityDash, AbilityExplosion, AbilityOrbital
  }
  public class UpgradeEntry {
    public UpgradeId Id;
    public UpgradeCategory Category;
    public string Name;
    public string GetDescription(int nextLevel); // describes what next level gives
    public int MaxLevel;
    public int CurrentLevel;  // 0 = not yet acquired
    public bool IsAvailable => CurrentLevel < MaxLevel;
  }
}
```

### [backend] Assets/Scripts/Level/LevelSystem.cs
```
public class LevelSystem : MonoBehaviour
  static LevelSystem Instance { get; }          // Awake singleton
  int Level { get; }                            // starts 1
  int CurrentXP { get; }
  int XPForNextLevel { get; }                   // = GameConfig.BaseXPPerLevel + Level * GameConfig.XPScalePerLevel
  event Action<int, int> OnXPChanged;           // (currentXP, xpForNext)
  event Action<int> OnLevelUp;                  // (newLevel) — LevelUpUI subscribes
  void AddXP(int amount)                        // only when GameState.Playing; triggers level-up if threshold met
  // Update: nothing (pure event-driven)
```

### [backend] Assets/Scripts/Level/PlayerStats.cs
```
public class PlayerStats : MonoBehaviour
  static PlayerStats Instance { get; }
  // Multipliers (start at 1.0; upgrades add to them)
  float MoveSpeedMult { get; }
  float FireCooldownMult { get; }               // < 1 = faster
  float DamageMult { get; }
  float MaxHealthBonus { get; }                 // flat HP addition
  int ExtraProjectiles { get; }                 // 0 = single shot
  int PierceCount { get; }                      // 0 = no pierce
  // Computed finals (used by PlayerController + Projectile)
  float MoveSpeed { get; }     // GameConfig.PlayerMoveSpeed * MoveSpeedMult
  float FireCooldown { get; }  // GameConfig.FireCooldown * Mathf.Max(0.05f, FireCooldownMult)
  float ProjectileDamage { get; } // GameConfig.ProjectileDamage * DamageMult
  float EffectiveMaxHealth { get; } // GameConfig.PlayerMaxHealth + MaxHealthBonus
  // Ability slots (null until acquired; set by PlayerUpgrades)
  AbilityDash DashAbility { get; set; }
  AbilityExplosion ExplosionAbility { get; set; }
  AbilityOrbital OrbitalAbility { get; set; }
  // Temp state
  bool IsInvincible { get; set; }
  // Modifier methods (called by PlayerUpgrades)
  void AddMoveSpeedMult(float delta)            // e.g. +0.08 per level
  void AddFireCooldownMult(float delta)         // e.g. -0.10 per level
  void AddDamageMult(float delta)
  void AddMaxHealthBonus(float amount)
  void AddExtraProjectile()
  void AddPierce()
```

### [backend] Assets/Scripts/Level/UpgradeRegistry.cs
```
public class UpgradeRegistry : MonoBehaviour
  static UpgradeRegistry Instance { get; }
  List<UpgradeEntry> GetRandomChoices(int count = 3) // distinct available entries, shuffled
  UpgradeEntry GetEntry(UpgradeId id)
  int GetLevel(UpgradeId id)
  void LevelUpEntry(UpgradeId id)               // increments CurrentLevel, calls PlayerUpgrades.Instance.Apply(id, newLevel)
  // Initialize all UpgradeEntry definitions in Awake
```

### [general] Assets/Scripts/Level/PlayerUpgrades.cs
```
public class PlayerUpgrades : MonoBehaviour
  static PlayerUpgrades Instance { get; }
  void Apply(UpgradeId id, int newLevel)        // routes to correct effect based on id+newLevel
  // Internal routing:
  //   Upgrade ids → modify PlayerStats.Instance fields
  //   Immediate ids → apply one-time effect NOW (Heal, temp coroutine, etc.)
  //   Ability ids → AddComponent ability to player GO if newLevel==1; else ability.LevelUpAbility()
  //   MaxHealth upgrade → also call playerHealth.Init(EffectiveMaxHealth) with current ratio preserved
```

### [general] Assets/Scripts/Level/AbilityBase.cs
```
public abstract class AbilityBase : MonoBehaviour
  public int Level { get; protected set; }      // 1-3; set by LevelUpAbility
  public float Cooldown { get; protected set; }
  public float CooldownRemaining { get; protected set; }
  public bool IsReady => CooldownRemaining <= 0f
  public abstract string AbilityName { get; }
  public abstract string AbilityKey { get; }    // display string e.g. "Space", "Q"
  public abstract void Activate()               // called by PlayerController; checks IsReady + timeScale
  public void LevelUpAbility()                  // increments Level, calls OnLevelUp(Level)
  protected abstract void OnLevelUp(int newLevel) // override to update cooldown/behavior
  protected void StartCooldown() { CooldownRemaining = Cooldown; }
  void Update() { if (CooldownRemaining > 0f) CooldownRemaining -= Time.deltaTime; }
```

### [general] Assets/Scripts/Level/AbilityDash.cs
```
public class AbilityDash : AbilityBase
  // Lv1: dash 3u in move dir, 4s cooldown, 0.2s invincibility
  // Lv2: dash 5u, 3s cooldown, damages enemies in path (ProjectileDamage)
  // Lv3: dash 7u, 2.5s cooldown, leaves 3 projectiles in wake behind player
  // Uses transform.position direct move (not physics). Move dir = last known WASD.
  // Sets PlayerStats.Instance.IsInvincible for 0.2s via coroutine.
  // Key: Space
  public Vector2 LastMoveDir { get; set; }      // set by PlayerController each Update
  override string AbilityName => "Dash"
  override string AbilityKey => "Space"
```

### [general] Assets/Scripts/Level/AbilityExplosion.cs
```
public class AbilityExplosion : AbilityBase
  // Lv1: radius 2, dmg 30, 6s CD
  // Lv2: radius 3, dmg 55, 5s CD
  // Lv3: radius 4, dmg 90, 4s CD + brief velocity boost away from player on hit enemies
  // Damages all EnemyAI.All within radius (distance check, no colliders)
  // Visual: spawn ExplosionVfx (pulsing circle sprite that fades out)
  // Auto-activate if 3+ enemies within radius (checked in Update when IsReady)
  // Manual: Q key
  override string AbilityName => "Explosion"
  override string AbilityKey => "Q"
```

### [general] Assets/Scripts/Level/AbilityOrbital.cs
```
public class AbilityOrbital : AbilityBase
  // Passive (always active once acquired; Activate() is no-op)
  // Spawns orbiting bullet GOs around player, rotates them via angle accumulation
  // Lv1: 1 bullet, orbit radius 1.2, 180°/s, dmg 10
  // Lv2: 2 bullets, 220°/s, dmg 15
  // Lv3: 3 bullets, 260°/s, dmg 25
  // Distance-based contact check vs EnemyAI.All with OrbitalContactInterval per enemy
  // Bullet GO: SpriteFactory.Circle, OrbitalColor, OrbitalSize scale, sortingOrder=2
  override string AbilityName => "Orbital"
  override string AbilityKey => "Auto"
```

### [frontend] Assets/Scripts/UI/LevelUpUI.cs
```
public class LevelUpUI : MonoBehaviour
  void Bind(LevelSystem ls, UpgradeRegistry reg) // called by bootstrap; subscribes to ls.OnLevelUp
  // On OnLevelUp(level): set Time.timeScale=0, show 3 choice cards
  // Each card: colored panel (by category), Name text, description text, key hint (1/2/3)
  // Input: 1/2/3 key → reg.LevelUpEntry(chosen.Id) → Time.timeScale=1 → hide
  // Also handles mouse click on cards
  // Dark full-screen overlay, 3 cards centered horizontally, "LEVEL UP! Lv N" header
  // Card size: ~360x180 units in 1920x1080 reference
  // Canvas sortingOrder: 200 (above HUD)
```

### [frontend] Assets/Scripts/UI/AbilityHUD.cs
```
public class AbilityHUD : MonoBehaviour
  // Creates own Canvas (sortingOrder 99) with ability slot displays at bottom-center
  // Each slot: background panel, ability name text, key hint text, cooldown fill bar
  // Displays Dash (Space) and Explosion (Q) if acquired; Orbital shows as passive indicator
  // In Update: read PlayerStats.Instance.DashAbility etc.; show/hide slots dynamically
  // Cooldown bar fill = 1 - (CooldownRemaining / Cooldown)
  // Ready tint: bright; on cooldown: dimmed
```

### [frontend] Modified Assets/Scripts/UI/HUDController.cs
Add to existing HUDController (keep all existing UI):
```
public void BindLevelSystem(LevelSystem ls)  // called by bootstrap; subscribes to OnXPChanged, OnLevelUp
// New UI elements added in Awake BuildUI:
//   XP bar (green, below health bar, same width)
//   "Lv 1" text (gold, right of XP bar or below)
// OnXPChanged: update XP bar fillAmount = currentXP / xpForNext
// OnLevelUp: update level text
```

---

## Modified Existing Files

### [general] Modified PlayerController.cs (full rewrite of Update logic)
- Use `PlayerStats.Instance.MoveSpeed` instead of `GameConfig.PlayerMoveSpeed`
- Use `PlayerStats.Instance.FireCooldown` instead of `GameConfig.FireCooldown`
- Handle multishot: fire `1 + PlayerStats.Instance.ExtraProjectiles` projectiles with spread
  - spread angles: 0 extra=0°; 1 extra=±10°; 2 extra=-15°,0°,+15°; 4 extra=-20°,-10°,0°,+10°,+20°
- Track last move direction → set `PlayerStats.Instance.DashAbility?.LastMoveDir`
- Space key → `PlayerStats.Instance.DashAbility?.Activate()`
- Q key → `PlayerStats.Instance.ExplosionAbility?.Activate()`
- Guard ALL input with: `if (Time.timeScale < 0.01f) return;` at top of Update

### [general] Modified Projectile.cs
- In Spawn: read `PlayerStats.Instance` for damage + pierce count
  - `float damage = PlayerStats.Instance != null ? PlayerStats.Instance.ProjectileDamage : GameConfig.ProjectileDamage`
  - `int pierce = PlayerStats.Instance != null ? PlayerStats.Instance.PierceCount : 0`
- Add `_pierceLeft` int and `_hitEnemies` HashSet<EnemyAI>
- In TryHitNearestEnemy: if pierce > 0, don't destroy on hit (decrement _pierceLeft, add to _hitEnemies)
  Also apply invincibility check: if playerHealth.IsInvincible, TakeDamage is skipped (handled inside Health/PlayerStats)
- Existing `Spawn(Vector2 pos, Vector2 dir)` signature UNCHANGED

### [frontend] Modified HUDController.cs
- Add XP bar + level text in BuildUI (keep all existing)
- Add BindLevelSystem(LevelSystem) method
- Keep all existing Bind(Health), Start subscription pattern

---

## Coordinator (main) handles separately:
- GameConfig.cs: DONE (constants added)
- EnemyAI.Die(): add `LevelSystem.Instance?.AddXP(GameConfig.EnemyXPValue);`
- GameBootstrap.Build(): add creation + wiring of LevelSystem, UpgradeRegistry, PlayerStats,
  PlayerUpgrades (on player GO), LevelUpUI, AbilityHUD; call Bind methods
- Health.TakeDamage(): add `if (PlayerStats.Instance != null && PlayerStats.Instance.IsInvincible) return;`
  for player (check via tag or just let PlayerUpgrades handle the coroutine bypassing TakeDamage)
  → Actually: invincibility handled by PlayerUpgrades coroutine setting PlayerStats.IsInvincible;
    then Health.TakeDamage checks it only for the player. To avoid coupling Health to PlayerStats,
    have a simpler approach: store isInvincible on PlayerController or let the ability coroutine
    just prevent contact in EnemyAI. Decision: PlayerStats.IsInvincible is checked in EnemyAI contact
    section only (not in Health), so existing Health.cs stays UNCHANGED.

---

## Component Attachment Order (GameBootstrap.BuildPlayer)
SpriteRenderer → Health(Init) → DamageFlash → PlayerStats → PlayerUpgrades → PlayerController
Abilities: added dynamically by PlayerUpgrades.Apply when chosen (AddComponent to player GO)
PlayerStats.DashAbility / ExplosionAbility / OrbitalAbility set by PlayerUpgrades after AddComponent

## Pause Contract
- Time.timeScale = 0 during level-up choice (owned by LevelUpUI)
- Time.timeScale = 1 when choice made (owned by LevelUpUI)
- All MonoBehaviour.Update still runs at timeScale=0; deltaTime=0 so physics/movement freezes
- PlayerController checks `if (Time.timeScale < 0.01f) return;` to skip all input including abilities
- LevelUpUI checks 1/2/3 digit keys in its own Update (works because Update ignores timeScale)
- AbilityBase.Update: `CooldownRemaining -= Time.deltaTime` naturally freezes (deltaTime=0)

## Dependency Graph
backend(LevelSystem, PlayerStats, UpgradeRegistry, UpgradeType) → GameConfig only
general(PlayerUpgrades, Abilities) → backend + GameConfig + existing(Health, GameManager, EnemyAI)
frontend(LevelUpUI, AbilityHUD) → backend(LevelSystem, UpgradeRegistry, PlayerStats) + uGUI
Modified PlayerController/Projectile → backend(PlayerStats) + existing
