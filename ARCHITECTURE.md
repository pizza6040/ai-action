# AI_action — Arena Survivor (設計仕様 / 共有コンテキスト)

3エージェント分担実装の共有仕様。**全エージェントはまずこれを読む。** 公開API（シグネチャ・イベント名・列挙子）は契約であり、勝手に変えない。変更が必要なら main（統合役）に報告する。

## ゲーム概要
2D見下ろし型アリーナ・サバイバル。プレイヤー（青い四角）がWASD/矢印で移動、マウス方向へ左クリックで弾を撃つ。敵（赤い四角）が画面端から湧いてプレイヤーを追跡し、接触でダメージ。撃破でスコア。体力0でゲームオーバー、Rでリスタート。時間経過で湧き間隔が短くなる。

## 技術的制約（厳守）
- Unity **6000.3.3f1**、**2D + URP**。名前空間は全て `AIAction`。
- **新Input System**（`using UnityEngine.InputSystem;`、`Keyboard.current` / `Mouse.current`）。旧 `Input.*` は使用禁止。`.current` の null チェックを入れる。
- **アート素材なし**。表示は `SpriteFactory.Square` / `SpriteFactory.Circle` を `SpriteRenderer` に入れ、`color` で着色・`localScale` でサイズ調整。
- **物理コライダー不使用**。当たり判定は距離計算で行う（後述）。
- UIは**レガシー uGUI**（`UnityEngine.UI` の `Canvas/Image/Text`）。フォントは `Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf")`。TextMeshProは使わない（要インポートのため）。
- 実行時自動構築（`GameBootstrap`）。`SampleScene` を再生するだけで動く。シーン編集・プレハブ不要。
- **重要: 各エージェントはファイルをディスクに書かず、担当ファイルの完全なC#ソースを応答に返す**（パスを見出しにした```csブロック）。mainが検証して統合・配置する。プロジェクトの既読は可。

## 既に存在する土台ファイル（coordinator作成済み・変更不可）
- `Assets/Scripts/Core/IDamageable.cs` — `interface IDamageable { bool IsAlive { get; } void TakeDamage(float amount, Vector2 hitDirection); }`
- `Assets/Scripts/Core/GameConfig.cs` — 全定数とパレット（`PlayerMoveSpeed`, `EnemyMaxHealth`, `ArenaHalfWidth/Height`, `*Color` 等）。値は必ずここを参照。
- `Assets/Scripts/Core/SpriteFactory.cs` — `static Sprite Square`, `static Sprite Circle`（各1ワールドユニット）。

## 公開API契約（ピン留め）

### backend-engineer 担当
`Assets/Scripts/Core/Health.cs`
```
public class Health : MonoBehaviour, IDamageable
  float Max { get; }        float Current { get; }        bool IsAlive => Current > 0f;
  event Action<float,float> OnHealthChanged;  // (current, max) Init・被弾・回復時に発火
  event Action<Vector2>     OnDamaged;        // hitDirection 被弾時（生存時のみ）
  event Action              OnDied;           // Current が 0 到達時に一度だけ
  void Init(float max);                       // Max=Current=max、OnHealthChanged 発火
  void TakeDamage(float amount, Vector2 hitDirection);  // 死亡後は無視、クランプ、各イベント発火
  void Heal(float amount);
```
`Assets/Scripts/Core/GameManager.cs`
```
public enum GameState { Playing, GameOver }
public class GameManager : MonoBehaviour
  static GameManager Instance { get; }   // Awakeで設定。重複時は自分をDestroyしreturn
  GameState State { get; }   int Score { get; }   int EnemiesAlive { get; }   float ElapsedTime { get; }
  Transform Player { get; set; }         // bootstrapが代入
  event Action<int> OnScoreChanged;   event Action<int> OnEnemiesAliveChanged;   event Action<GameState> OnStateChanged;
  void AddScore(int amount);             // Playing時のみ加算、OnScoreChanged
  void RegisterEnemy();  void UnregisterEnemy();   // EnemiesAlive増減、OnEnemiesAliveChanged
  void TriggerGameOver();                // State=GameOver、OnStateChanged（冪等）
  void Restart();                        // SceneManager.LoadScene(active buildIndex)
  // Update: Playing中 ElapsedTime += Time.deltaTime
```

### general-engineer 担当（アクター・入力・湧き）
`Assets/Scripts/Actors/PlayerController.cs`
- 同GOの `Health`（bootstrapが`Init`済み）を取得し `OnDied += () => GameManager.Instance.TriggerGameOver();`
- 移動: `Keyboard.current` のWASD/矢印、速度`PlayerMoveSpeed`、アリーナ内にクランプ（±(ArenaHalf - PlayerSize/2)）。
- 射撃: `Mouse.current.leftButton` 押下中、`FireCooldown`間隔で `Projectile.Spawn(発射位置, 方向)`。方向は `Camera.main.ScreenToWorldPoint(Mouse.current.position.ReadValue())` から算出。
- `GameManager.State == GameOver` なら移動・射撃停止。`Keyboard.current.rKey.wasPressedThisFrame` で `GameManager.Instance.Restart()`。

`Assets/Scripts/Actors/EnemyAI.cs`
- `public static readonly List<EnemyAI> All`（Projectileの探索用）。`public Health Health { get; }`（Awakeでキャッシュ）。`Vector2 Position => transform.position`。
- 有効化時: `All.Add(this)`、`GameManager.Instance.RegisterEnemy()`、`Health.OnDied += Die`。
- 追跡: `GameManager.Instance.Player` 方向へ `EnemyMoveSpeed` で移動。接触（距離 < (PlayerSize+EnemySize)/2）かつ `EnemyContactInterval` 経過で playerの`Health.TakeDamage(EnemyContactDamage, dir)`。
- `Die`: 多重防止ガード、`GameManager.AddScore(EnemyScoreValue)`、`UnregisterEnemy()`、`All.Remove(this)`、`Destroy(gameObject)`。`State==GameOver`時は移動停止。
- `Spawn(Vector2 pos)` 静的ファクトリ推奨（SpriteRenderer=赤四角・EnemySize, Health.Init(EnemyMaxHealth), EnemyAI, DamageFlash付与）。

`Assets/Scripts/Actors/Projectile.cs`
- `static void Spawn(Vector2 pos, Vector2 dir)`（GO生成・SpriteRenderer=黄丸・ProjectileSize・velocity設定）。
- Update: 直進、寿命`ProjectileLifetime`、アリーナ外+余白で破棄。`EnemyAI.All` から半径 (ProjectileSize+EnemySize)/2 内の最近敵に `Health.TakeDamage(ProjectileDamage, dir)` し破棄。

`Assets/Scripts/Actors/EnemySpawner.cs`
- Playing中、間隔 = `max(MinSpawnInterval, InitialSpawnInterval - ElapsedTime*SpawnRampPerSecond)`。`EnemiesAlive < MaxEnemiesAlive` の時、アリーナ四辺のランダム位置で `EnemyAI.Spawn(...)`。bootstrapが空GOに付与。

### frontend-engineer 担当（UI・演出）
`Assets/Scripts/UI/HUDController.cs`
- Start/Awakeで uGUI を**実行時生成**: `Canvas`(ScreenSpaceOverlay+CanvasScaler)、体力バー（背景Image＋fill Image、`Image.fillAmount`使用）、スコア/敵数/経過時間のText（左上）、ゲームオーバーパネル（半透明全画面＋"GAME OVER"＋最終スコア＋"Press R to Restart"、初期非表示）。
- `public void Bind(Health playerHealth)`（bootstrapが呼ぶ）で `playerHealth.OnHealthChanged` 購読しバー更新。
- Startで `GameManager.Instance` の `OnScoreChanged/OnEnemiesAliveChanged/OnStateChanged` 購読。`GameOver` でパネル表示・最終スコア反映。経過時間は `GameManager.Instance.ElapsedTime` をUpdateで表示。
- フォント: `Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf")`。

`Assets/Scripts/UI/DamageFlash.cs`
- Awakeで同GOの `SpriteRenderer` と `Health` を取得。`Health.OnDamaged` で短時間 白/赤に点滅させ元色へ戻す（コルーチン）。自己完結（bootstrap/spawnerが付与）。

## main（統合役）担当
- `Assets/Scripts/GameBootstrap.cs`（`[RuntimeInitializeOnLoadMethod]` でカメラ設定・アリーナ描画・GameManager/Player/Spawner/HUD生成と配線、`GameManager.Player`代入、`HUD.Bind`呼び出し、リスタート用 sceneLoaded 再構築）。
- 各エージェントのコードを契約と突き合わせて検証・配置・整合修正。最後に code-quality-reviewer でレビュー。

## 配線まとめ（依存方向）
- general → backend(`GameManager.Instance`, `Health`, `IDamageable`) / foundation。
- frontend → backend(イベント) / foundation。
- backend → foundation のみ。
- 描画順(sortingOrder): 背景アリーナ -10、壁 -5、敵/弾 0、プレイヤー 5。全ゲームスプライト z=0、カメラ z=-10。
