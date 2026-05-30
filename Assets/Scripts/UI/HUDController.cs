using UnityEngine;
using UnityEngine.UI;

namespace AIAction
{
    /// <summary>
    /// Runtime uGUI HUD: health bar, XP bar, level text, score/enemies/time, and game-over panel.
    /// Wiring (Bootstrap): Bind(playerHealth) + BindLevelSystem(levelSystem).
    /// GameManager events are subscribed in Start. All subscriptions released in OnDestroy.
    /// </summary>
    public class HUDController : MonoBehaviour
    {
        const float Margin = 24f;
        const float HealthBarWidth = 360f;
        const float HealthBarHeight = 26f;
        const float XPBarHeight = 14f;
        const int InfoFontSize = 26;
        const int GameOverTitleFontSize = 72;
        const int GameOverInfoFontSize = 34;

        static readonly Color HealthBackColor  = new Color(0.10f, 0.10f, 0.12f, 0.85f);
        static readonly Color HealthFillColor  = new Color(0.30f, 0.80f, 0.40f, 1.00f);
        static readonly Color XPBackColor      = new Color(0.08f, 0.08f, 0.10f, 0.85f);
        static readonly Color InfoTextColor    = new Color(0.92f, 0.92f, 0.95f, 1.00f);
        static readonly Color OverlayColor     = new Color(0f, 0f, 0f, 0.72f);
        static readonly Color GameOverTitleColor = new Color(1.00f, 0.35f, 0.30f, 1.00f);

        Font _font;
        Image _healthFill, _xpFill, _bossFill;
        Text _scoreText, _enemiesText, _timeText, _levelText, _finalScoreText, _bossHPText, _playerHPText;
        GameObject _gameOverPanel, _bossBarGO;
        Health _playerHealth, _bossHealth;
        LevelSystem _levelSystem;
        BossManager _bossManager;
        bool _gmSubscribed;

        void Awake()
        {
            _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            BuildUI();
        }

        void Start()
        {
            var gm = GameManager.Instance;
            if (gm == null) return;
            gm.OnScoreChanged += HandleScoreChanged;
            gm.OnEnemiesAliveChanged += HandleEnemiesChanged;
            gm.OnStateChanged += HandleStateChanged;
            _gmSubscribed = true;
            HandleScoreChanged(gm.Score);
            HandleEnemiesChanged(gm.EnemiesAlive);
            HandleStateChanged(gm.State);
        }

        void Update()
        {
            var gm = GameManager.Instance;
            if (gm != null && _timeText != null)
                _timeText.text = "Time  " + FormatTime(gm.ElapsedTime);
        }

        void OnDestroy()
        {
            if (_playerHealth != null) _playerHealth.OnHealthChanged -= HandleHealthChanged;
            var gm = GameManager.Instance;
            if (gm != null && _gmSubscribed)
            {
                gm.OnScoreChanged -= HandleScoreChanged;
                gm.OnEnemiesAliveChanged -= HandleEnemiesChanged;
                gm.OnStateChanged -= HandleStateChanged;
            }
            if (_levelSystem != null)
            {
                _levelSystem.OnXPChanged -= HandleXPChanged;
                _levelSystem.OnLevelUp -= HandleLevelUp_HUD;
            }
            if (_bossManager != null)
            {
                _bossManager.OnBossSpawned -= HandleBossSpawned;
                _bossManager.OnBossDefeated_Event -= HandleBossDefeated;
            }
        }

        public void Bind(Health playerHealth)
        {
            if (_playerHealth == playerHealth) return;
            if (_playerHealth != null) _playerHealth.OnHealthChanged -= HandleHealthChanged;
            _playerHealth = playerHealth;
            if (_playerHealth != null)
            {
                _playerHealth.OnHealthChanged += HandleHealthChanged;
                HandleHealthChanged(_playerHealth.Current, _playerHealth.Max);
            }
        }

        public void BindLevelSystem(LevelSystem ls)
        {
            if (_levelSystem == ls) return;
            if (_levelSystem != null) { _levelSystem.OnXPChanged -= HandleXPChanged; _levelSystem.OnLevelUp -= HandleLevelUp_HUD; }
            _levelSystem = ls;
            if (_levelSystem != null)
            {
                _levelSystem.OnXPChanged += HandleXPChanged;
                _levelSystem.OnLevelUp += HandleLevelUp_HUD;
                HandleXPChanged(_levelSystem.CurrentXP, _levelSystem.XPForNextLevel);
                HandleLevelUp_HUD(_levelSystem.Level);
            }
        }

        public void BindBossManager(BossManager bm)
        {
            if (_bossManager == bm) return;
            if (_bossManager != null) { _bossManager.OnBossSpawned -= HandleBossSpawned; _bossManager.OnBossDefeated_Event -= HandleBossDefeated; }
            _bossManager = bm;
            if (_bossManager != null)
            {
                _bossManager.OnBossSpawned += HandleBossSpawned;
                _bossManager.OnBossDefeated_Event += HandleBossDefeated;
            }
        }

        void HandleHealthChanged(float cur, float max)
        {
            if (_healthFill != null)
            {
                _healthFill.fillAmount = max > 0f ? Mathf.Clamp01(cur / max) : 0f;
                float ratio = max > 0f ? cur / max : 0f;
                _healthFill.color = ratio > 0.2f ? HealthFillColor : new Color(1.00f, 0.00f, 0.00f, 1.00f);
            }
            if (_playerHPText != null) _playerHPText.text = Mathf.RoundToInt(cur) + " / " + Mathf.RoundToInt(max);
        }

        void HandleXPChanged(int cur, int max)
        {
            if (_xpFill != null) _xpFill.fillAmount = max > 0 ? Mathf.Clamp01((float)cur / max) : 0f;
        }

        void HandleLevelUp_HUD(int lv)
        {
            if (_levelText != null) _levelText.text = "Lv " + lv;
        }

        void HandleScoreChanged(int score)
        {
            if (_scoreText != null) _scoreText.text = "Score  " + score;
            if (_finalScoreText != null && _gameOverPanel != null && _gameOverPanel.activeSelf)
                _finalScoreText.text = "Final Score  " + score;
        }

        void HandleEnemiesChanged(int count)
        {
            if (_enemiesText != null) _enemiesText.text = "Enemies  " + count;
        }

        void HandleStateChanged(GameState state)
        {
            bool over = state == GameState.GameOver;
            if (_gameOverPanel != null) _gameOverPanel.SetActive(over);
            if (over && _finalScoreText != null)
                _finalScoreText.text = "Final Score  " + (GameManager.Instance != null ? GameManager.Instance.Score : 0);
        }

        void HandleBossSpawned(Health bossHealth)
        {
            if (_bossBarGO != null) _bossBarGO.SetActive(true);
            if (bossHealth != null)
            {
                _bossHealth = bossHealth;
                bossHealth.OnHealthChanged += HandleBossHealthChanged;
                HandleBossHealthChanged(bossHealth.Current, bossHealth.Max);
            }
        }

        void HandleBossDefeated()
        {
            if (_bossHealth != null)
                _bossHealth.OnHealthChanged -= HandleBossHealthChanged;
            _bossHealth = null;
            if (_bossBarGO != null) _bossBarGO.SetActive(false);
        }

        void HandleBossHealthChanged(float cur, float max)
        {
            if (_bossFill != null)
            {
                _bossFill.fillAmount = max > 0f ? Mathf.Clamp01(cur / max) : 0f;
                float ratio = max > 0f ? cur / max : 0f;
                _bossFill.color = ratio > 0.2f ? new Color(1.00f, 0.35f, 0.10f, 1.00f) : new Color(1.00f, 0.00f, 0.00f, 1.00f);
            }
            if (_bossHPText != null)
                _bossHPText.text = Mathf.RoundToInt(cur) + " / " + Mathf.RoundToInt(max);
        }

        static string FormatTime(float s)
        {
            if (s < 0f) s = 0f;
            int t = Mathf.FloorToInt(s);
            return (t / 60).ToString("00") + ":" + (t % 60).ToString("00");
        }

        // ---- UI construction ----

        void BuildUI()
        {
            var canvas = CreateCanvas();
            var ct = canvas.transform;
            BuildHealthBar(ct);
            BuildXPBar(ct);
            BuildLevelText(ct);
            BuildBossBar(ct);
            BuildInfoTexts(ct);
            BuildGameOverPanel(ct);
        }

        Canvas CreateCanvas()
        {
            var go = new GameObject("HUDCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            go.transform.SetParent(transform, false);
            var cv = go.GetComponent<Canvas>(); cv.renderMode = RenderMode.ScreenSpaceOverlay; cv.sortingOrder = 100;
            var cs = go.GetComponent<CanvasScaler>(); cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            cs.referenceResolution = new Vector2(1920f, 1080f); cs.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight; cs.matchWidthOrHeight = 0.5f;
            return cv;
        }

        void BuildHealthBar(Transform parent)
        {
            var back = Img("HealthBarBack", parent, HealthBackColor);
            AnchorTL(back.rectTransform, new Vector2(Margin, -Margin), new Vector2(HealthBarWidth, HealthBarHeight));
            _healthFill = FilledImg("HealthBarFill", back.transform, HealthFillColor);
            _healthFill.fillOrigin = (int)Image.OriginHorizontal.Left;

            _playerHPText = Txt("HealthText", back.transform, 16, Color.white, TextAnchor.MiddleCenter);
            _playerHPText.text = "0 / 0";
            var hpTextRect = _playerHPText.rectTransform;
            hpTextRect.anchorMin = Vector2.zero;
            hpTextRect.anchorMax = Vector2.one;
            hpTextRect.offsetMin = hpTextRect.offsetMax = Vector2.zero;
        }

        void BuildXPBar(Transform parent)
        {
            float y = -(Margin + HealthBarHeight + 5f);
            var back = Img("XPBarBack", parent, XPBackColor);
            AnchorTL(back.rectTransform, new Vector2(Margin, y), new Vector2(HealthBarWidth, XPBarHeight));
            _xpFill = FilledImg("XPFill", back.transform, GameConfig.XPBarColor);
            _xpFill.fillOrigin = (int)Image.OriginHorizontal.Right;
            _xpFill.fillAmount = 0f;
        }

        void BuildLevelText(Transform parent)
        {
            _levelText = Txt("LevelText", parent, 20, GameConfig.LevelTextColor, TextAnchor.UpperLeft);
            _levelText.fontStyle = FontStyle.Bold; _levelText.text = "Lv 1";
            AnchorTL(_levelText.rectTransform, new Vector2(Margin + HealthBarWidth + 8f, -Margin), new Vector2(80f, 30f));
        }

        void BuildBossBar(Transform parent)
        {
            _bossBarGO = new GameObject("BossBar");
            _bossBarGO.transform.SetParent(parent, false);

            var label = Txt("BossLabel", _bossBarGO.transform, 18, new Color(1.00f, 0.35f, 0.10f, 1.00f), TextAnchor.MiddleCenter);
            label.fontStyle = FontStyle.Bold;
            label.text = "★ BOSS ★";
            CenterRect(label.rectTransform, new Vector2(0f, 30f), new Vector2(400f, 28f));

            var backGO = new GameObject("BossBarBack");
            backGO.transform.SetParent(_bossBarGO.transform, false);
            var back = backGO.AddComponent<Image>();
            back.color = new Color(0.20f, 0.05f, 0.05f, 0.85f);
            back.raycastTarget = false;
            var backRect = backGO.GetComponent<RectTransform>();
            CenterRect(backRect, new Vector2(0f, 0f), new Vector2(400f, 28f));

            var fillGO = new GameObject("BossBarFill");
            fillGO.transform.SetParent(backGO.transform, false);
            _bossFill = fillGO.AddComponent<Image>();
            _bossFill.color = new Color(1.00f, 0.35f, 0.10f, 1.00f);
            _bossFill.type = Image.Type.Filled;
            _bossFill.fillMethod = Image.FillMethod.Horizontal;
            _bossFill.fillOrigin = (int)Image.OriginHorizontal.Left;
            _bossFill.fillAmount = 1f;
            _bossFill.raycastTarget = false;
            var fillRect = fillGO.GetComponent<RectTransform>();
            fillRect.anchorMin = Vector2.zero;
            fillRect.anchorMax = Vector2.one;
            fillRect.pivot = new Vector2(0.5f, 0.5f);
            fillRect.offsetMin = fillRect.offsetMax = Vector2.zero;

            _bossHPText = Txt("BossHP", _bossBarGO.transform, 16, InfoTextColor, TextAnchor.MiddleCenter);
            _bossHPText.text = "0 / 0";
            CenterRect(_bossHPText.rectTransform, new Vector2(0f, -25f), new Vector2(400f, 20f));

            _bossBarGO.SetActive(false);
        }

        void BuildInfoTexts(Transform parent)
        {
            float firstY = -(Margin + HealthBarHeight + XPBarHeight + 14f);
            float lineH = InfoFontSize + 8f;
            _scoreText   = InfoTxt("ScoreText",   parent, new Vector2(Margin, firstY));
            _enemiesText = InfoTxt("EnemiesText", parent, new Vector2(Margin, firstY - lineH));
            _timeText    = InfoTxt("TimeText",    parent, new Vector2(Margin, firstY - lineH * 2f));
            _scoreText.text = "Score  0"; _enemiesText.text = "Enemies  0"; _timeText.text = "Time  00:00";
        }

        Text InfoTxt(string name, Transform parent, Vector2 pos)
        {
            var t = Txt(name, parent, InfoFontSize, InfoTextColor, TextAnchor.UpperLeft);
            AnchorTL(t.rectTransform, pos, new Vector2(HealthBarWidth, InfoFontSize + 10f));
            return t;
        }

        void BuildGameOverPanel(Transform parent)
        {
            var ov = Img("GameOverPanel", parent, OverlayColor);
            var ovR = ov.rectTransform;
            ovR.anchorMin = Vector2.zero; ovR.anchorMax = Vector2.one; ovR.pivot = new Vector2(0.5f, 0.5f);
            ovR.offsetMin = ovR.offsetMax = Vector2.zero;

            var title = Txt("GameOverTitle", ov.transform, GameOverTitleFontSize, GameOverTitleColor, TextAnchor.MiddleCenter);
            title.fontStyle = FontStyle.Bold; title.text = "GAME OVER";
            CenterRect(title.rectTransform, new Vector2(0f, 90f), new Vector2(900f, 120f));

            _finalScoreText = Txt("FinalScore", ov.transform, GameOverInfoFontSize, InfoTextColor, TextAnchor.MiddleCenter);
            _finalScoreText.text = "Final Score  0";
            CenterRect(_finalScoreText.rectTransform, Vector2.zero, new Vector2(900f, 60f));

            var prompt = Txt("Restart", ov.transform, GameOverInfoFontSize, InfoTextColor, TextAnchor.MiddleCenter);
            prompt.text = "Press R to Restart";
            CenterRect(prompt.rectTransform, new Vector2(0f, -70f), new Vector2(900f, 60f));

            _gameOverPanel = ov.gameObject;
            _gameOverPanel.SetActive(false);
        }

        // ---- Factories ----

        Image Img(string name, Transform parent, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>(); img.color = color; img.raycastTarget = false;
            return img;
        }

        Image FilledImg(string name, Transform parent, Color color)
        {
            var img = Img(name, parent, color);
            img.type = Image.Type.Filled; img.fillMethod = Image.FillMethod.Horizontal;
            img.fillOrigin = (int)Image.OriginHorizontal.Left; img.fillAmount = 1f;
            var r = img.rectTransform;
            r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.pivot = new Vector2(0.5f, 0.5f);
            r.offsetMin = r.offsetMax = Vector2.zero;
            return img;
        }

        Text Txt(string name, Transform parent, int size, Color color, TextAnchor anchor)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
            go.transform.SetParent(parent, false);
            var t = go.GetComponent<Text>(); t.font = _font; t.fontSize = size; t.color = color; t.alignment = anchor;
            t.horizontalOverflow = HorizontalWrapMode.Overflow; t.verticalOverflow = VerticalWrapMode.Overflow; t.raycastTarget = false;
            return t;
        }

        static void AnchorTL(RectTransform r, Vector2 pos, Vector2 size)
        {
            r.anchorMin = new Vector2(0f, 1f); r.anchorMax = new Vector2(0f, 1f); r.pivot = new Vector2(0f, 1f);
            r.anchoredPosition = pos; r.sizeDelta = size;
        }

        static void CenterRect(RectTransform r, Vector2 pos, Vector2 size)
        {
            r.anchorMin = new Vector2(0.5f, 0.5f); r.anchorMax = new Vector2(0.5f, 0.5f); r.pivot = new Vector2(0.5f, 0.5f);
            r.anchoredPosition = pos; r.sizeDelta = size;
        }
    }
}
