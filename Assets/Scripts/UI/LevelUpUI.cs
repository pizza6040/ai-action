using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace AIAction
{
    /// <summary>
    /// Full-screen level-up choice overlay (runtime uGUI, no prefabs/TextMeshPro).
    /// On LevelSystem.OnLevelUp: pauses (timeScale=0), shows 3 choice cards.
    /// Player picks with 1/2/3 keys or mouse click → applies choice → resumes (timeScale=1).
    /// Canvas sortingOrder 200 (above all HUDs).
    /// Wiring: call Bind(levelSystem, upgradeRegistry) from Bootstrap.
    /// </summary>
    public class LevelUpUI : MonoBehaviour
    {
        GameObject _panel;
        Text _headerText;
        GameObject[] _cards;
        List<UpgradeEntry> _choices;
        UpgradeRegistry _reg;
        LevelSystem _ls;
        bool _isShowing;
        int _pendingLevelUps;
        Font _font;

        void Awake()
        {
            _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            BuildUI();
        }

        public void Bind(LevelSystem ls, UpgradeRegistry reg)
        {
            _ls = ls; _reg = reg;
            if (ls != null) ls.OnLevelUp += HandleLevelUp;
        }

        void OnDestroy()
        {
            if (_ls != null) _ls.OnLevelUp -= HandleLevelUp;
            Time.timeScale = 1f;
        }

        void HandleLevelUp(int newLevel)
        {
            _pendingLevelUps++;
            if (!_isShowing) ShowNextChoice();
        }

        void ShowNextChoice()
        {
            if (_reg == null || _pendingLevelUps <= 0) return;
            _choices = _reg.GetRandomChoices(3);
            if (_choices == null || _choices.Count == 0) { _pendingLevelUps = 0; return; }

            var ls = LevelSystem.Instance;
            _headerText.text = "LEVEL UP!   Lv " + (ls != null ? ls.Level.ToString() : "?");
            for (int i = 0; i < 3; i++)
            {
                bool has = i < _choices.Count;
                _cards[i].SetActive(has);
                if (has) PopulateCard(_cards[i], _choices[i], i);
            }

            _panel.SetActive(true);
            _isShowing = true;
            Time.timeScale = 0f;
        }

        void PopulateCard(GameObject card, UpgradeEntry entry, int index)
        {
            var texts = card.GetComponentsInChildren<Text>();
            if (texts.Length >= 1) texts[0].text = entry.Name;
            if (texts.Length >= 2) { texts[1].text = entry.GetDescription(entry.CurrentLevel + 1); texts[1].horizontalOverflow = HorizontalWrapMode.Wrap; }
            if (texts.Length >= 3) texts[2].text = "[" + (index + 1) + "]";

            Color hdrColor = entry.Category == UpgradeCategory.Upgrade   ? GameConfig.UpgradeCardColor :
                             entry.Category == UpgradeCategory.Immediate ? GameConfig.ImmediateCardColor :
                                                                            GameConfig.AbilityCardColor;
            var images = card.GetComponentsInChildren<Image>();
            if (images.Length >= 1) images[0].color = new Color(hdrColor.r * 0.55f, hdrColor.g * 0.55f, hdrColor.b * 0.55f, 0.92f);
            if (images.Length >= 2) images[1].color = hdrColor;

            var btn = card.GetComponent<Button>();
            if (btn != null)
            {
                btn.onClick.RemoveAllListeners();
                int idx = index;
                btn.onClick.AddListener(() => SelectChoice(idx));
            }
        }

        void Update()
        {
            if (!_isShowing) return;
            var kb = Keyboard.current;
            if (kb == null) return;
            if (kb.digit1Key.wasPressedThisFrame) SelectChoice(0);
            if (kb.digit2Key.wasPressedThisFrame && _choices != null && _choices.Count >= 2) SelectChoice(1);
            if (kb.digit3Key.wasPressedThisFrame && _choices != null && _choices.Count >= 3) SelectChoice(2);
        }

        void SelectChoice(int index)
        {
            if (!_isShowing) return;
            if (_choices == null || index < 0 || index >= _choices.Count) return;
            _reg.LevelUpEntry(_choices[index].Id);
            _pendingLevelUps--;
            _isShowing = false;
            _panel.SetActive(false);
            if (_pendingLevelUps > 0)
                ShowNextChoice(); // Show next pending choice (timeScale stays 0).
            else
                Time.timeScale = 1f;
        }

        // ---- Runtime UI construction ----

        void BuildUI()
        {
            var cgo = new GameObject("LevelUpCanvas");
            cgo.transform.SetParent(transform, false);
            var cv = cgo.AddComponent<Canvas>();
            cv.renderMode = RenderMode.ScreenSpaceOverlay;
            cv.sortingOrder = 200;
            var cs = cgo.AddComponent<CanvasScaler>();
            cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            cs.referenceResolution = new Vector2(1920f, 1080f);
            cs.matchWidthOrHeight = 0.5f;
            cgo.AddComponent<GraphicRaycaster>();

            _panel = new GameObject("LevelUpPanel");
            _panel.transform.SetParent(cgo.transform, false);
            var ov = _panel.AddComponent<Image>(); ov.color = new Color(0f, 0f, 0f, 0.78f);
            var ovR = _panel.GetComponent<RectTransform>();
            ovR.anchorMin = Vector2.zero; ovR.anchorMax = Vector2.one;
            ovR.offsetMin = ovR.offsetMax = Vector2.zero;

            _headerText = MakeText("Header", _panel.transform, 52, GameConfig.LevelTextColor, TextAnchor.UpperCenter);
            _headerText.fontStyle = FontStyle.Bold;
            SetRect(_headerText.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -80f), new Vector2(900f, 70f));

            _cards = new GameObject[3];
            float[] xs = { -420f, 0f, 420f };
            for (int i = 0; i < 3; i++) _cards[i] = MakeCard(_panel.transform, xs[i]);
            _panel.SetActive(false);
        }

        GameObject MakeCard(Transform parent, float x)
        {
            var card = new GameObject("Card");
            card.transform.SetParent(parent, false);
            var bg = card.AddComponent<Image>(); bg.color = new Color(0.12f, 0.12f, 0.18f, 0.92f);
            var r = card.GetComponent<RectTransform>();
            SetRect(r, new Vector2(0.5f, 0.5f), new Vector2(x, 0f), new Vector2(360f, 210f));

            // Header strip
            var hdr = new GameObject("Hdr"); hdr.transform.SetParent(card.transform, false);
            var hdrImg = hdr.AddComponent<Image>(); hdrImg.color = GameConfig.UpgradeCardColor;
            var hdrR = hdr.GetComponent<RectTransform>();
            hdrR.anchorMin = new Vector2(0f, 1f); hdrR.anchorMax = new Vector2(1f, 1f);
            hdrR.pivot = new Vector2(0.5f, 1f); hdrR.anchoredPosition = Vector2.zero; hdrR.sizeDelta = new Vector2(0f, 28f);

            // Name
            var nameT = MakeText("Name", card.transform, 26, Color.white, TextAnchor.UpperCenter);
            nameT.fontStyle = FontStyle.Bold;
            SetRect(nameT.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -36f), new Vector2(340f, 38f));

            // Desc
            var descT = MakeText("Desc", card.transform, 18, new Color(0.88f, 0.88f, 0.88f, 1f), TextAnchor.UpperLeft);
            descT.horizontalOverflow = HorizontalWrapMode.Wrap;
            SetRect(descT.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -82f), new Vector2(336f, 100f));

            // Key hint
            var keyT = MakeText("Key", card.transform, 24, GameConfig.LevelTextColor, TextAnchor.LowerCenter);
            keyT.fontStyle = FontStyle.Bold;
            SetRect(keyT.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 10f), new Vector2(340f, 32f));

            var btn = card.AddComponent<Button>(); btn.targetGraphic = bg;
            var cols = btn.colors; cols.highlightedColor = new Color(0.3f, 0.3f, 0.5f, 1f); btn.colors = cols;
            return card;
        }

        static void SetRect(RectTransform r, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            r.anchorMin = anchor; r.anchorMax = anchor; r.pivot = anchor;
            r.anchoredPosition = pos; r.sizeDelta = size;
        }

        Text MakeText(string name, Transform parent, int size, Color color, TextAnchor anchor)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
            go.transform.SetParent(parent, false);
            var t = go.GetComponent<Text>();
            t.font = _font; t.fontSize = size; t.color = color; t.alignment = anchor;
            t.horizontalOverflow = HorizontalWrapMode.Overflow; t.verticalOverflow = VerticalWrapMode.Overflow;
            return t;
        }
    }
}
