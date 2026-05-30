using UnityEngine;
using UnityEngine.UI;

namespace AIAction
{
    /// <summary>
    /// Bottom-center ability HUD (runtime uGUI). Polls PlayerStats.Instance each frame;
    /// slots appear/disappear as abilities are acquired. Canvas sortingOrder 99.
    /// </summary>
    public class AbilityHUD : MonoBehaviour
    {
        struct Slot { public GameObject Root; public Image Fill; public Text CDText; }

        Slot[] _slots = new Slot[4]; // 0=Dash, 1=Explosion, 2=Beam, 3=ChargeShot
        GameObject _orbitalIndicator;
        Text _orbitalText;
        Font _font;

        void Awake()
        {
            _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var cgo = new GameObject("AbilityHUDCanvas");
            cgo.transform.SetParent(transform, false);
            var cv = cgo.AddComponent<Canvas>(); cv.renderMode = RenderMode.ScreenSpaceOverlay; cv.sortingOrder = 99;
            var cs = cgo.AddComponent<CanvasScaler>(); cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            cs.referenceResolution = new Vector2(1920f, 1080f); cs.matchWidthOrHeight = 0.5f;
            cgo.AddComponent<GraphicRaycaster>();

            _slots[0] = MakeSlot(cgo.transform, "Dash", "Space", -225f, GameConfig.DashColor);
            _slots[1] = MakeSlot(cgo.transform, "Explosion", "Q", -75f, GameConfig.ExplosionColor);
            _slots[2] = MakeSlot(cgo.transform, "Beam", "Auto", 75f, GameConfig.BeamColor);
            _slots[3] = MakeSlot(cgo.transform, "ChargeShot", "LClick", 225f, GameConfig.ChargeShotColor);
            _orbitalIndicator = MakeOrbitalIndicator(cgo.transform);

            foreach (var s in _slots) s.Root.SetActive(false);
            _orbitalIndicator.SetActive(false);
        }

        Slot MakeSlot(Transform parent, string label, string key, float x, Color fillColor)
        {
            var root = new GameObject("Slot_" + label); root.transform.SetParent(parent, false);
            var bg = root.AddComponent<Image>(); bg.color = new Color(0.08f, 0.08f, 0.12f, 0.90f);
            var r = root.GetComponent<RectTransform>();
            r.anchorMin = new Vector2(0.5f, 0f); r.anchorMax = new Vector2(0.5f, 0f); r.pivot = new Vector2(0.5f, 0f);
            r.anchoredPosition = new Vector2(x, 20f); r.sizeDelta = new Vector2(120f, 90f);

            MakeLabel("LName", root.transform, label, 13, Color.white, new Vector2(0f, -6f), new Vector2(110f, 18f));
            MakeLabel("LKey",  root.transform, key,   12, GameConfig.LevelTextColor, new Vector2(0f, -24f), new Vector2(110f, 16f));

            // Bar background
            var barBg = new GameObject("BarBg"); barBg.transform.SetParent(root.transform, false);
            barBg.AddComponent<Image>().color = new Color(0.2f, 0.2f, 0.2f, 1f);
            SetRect(barBg.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0f, 22f), new Vector2(100f, 10f));

            // Fill
            var fill = new GameObject("Fill"); fill.transform.SetParent(barBg.transform, false);
            var fillImg = fill.AddComponent<Image>();
            fillImg.color = fillColor; fillImg.type = Image.Type.Filled;
            fillImg.fillMethod = Image.FillMethod.Horizontal;
            fillImg.fillOrigin = (int)Image.OriginHorizontal.Left; fillImg.fillAmount = 1f;
            var fr = fill.GetComponent<RectTransform>();
            fr.anchorMin = Vector2.zero; fr.anchorMax = Vector2.one; fr.offsetMin = fr.offsetMax = Vector2.zero;

            var cdT = MakeLabel("CDText", root.transform, "READY", 12, Color.white, new Vector2(0f, 36f), new Vector2(110f, 16f));
            cdT.alignment = TextAnchor.LowerCenter;

            return new Slot { Root = root, Fill = fillImg, CDText = cdT };
        }

        GameObject MakeOrbitalIndicator(Transform parent)
        {
            var root = new GameObject("OrbitalSlot"); root.transform.SetParent(parent, false);
            root.AddComponent<Image>().color = new Color(0.08f, 0.12f, 0.16f, 0.90f);
            var r = root.GetComponent<RectTransform>();
            r.anchorMin = new Vector2(0.5f, 0f); r.anchorMax = new Vector2(0.5f, 0f); r.pivot = new Vector2(0.5f, 0f);
            r.anchoredPosition = new Vector2(225f, 20f); r.sizeDelta = new Vector2(90f, 44f);
            _orbitalText = MakeLabel("OrbT", root.transform, "● Orbital", 13, GameConfig.OrbitalColor, Vector2.zero, new Vector2(84f, 40f));
            _orbitalText.alignment = TextAnchor.MiddleCenter;
            return root;
        }

        void Update()
        {
            var stats = PlayerStats.Instance;
            if (stats == null) return;
            UpdateSlot(0, stats.DashAbility,      GameConfig.DashColor);
            UpdateSlot(1, stats.ExplosionAbility, GameConfig.ExplosionColor);
            UpdateSlot(2, stats.BeamAbility,      GameConfig.BeamColor);
            UpdateSlot(3, stats.ChargeShotAbility, GameConfig.ChargeShotColor);
            bool hasOrb = stats.OrbitalAbility != null;
            if (_orbitalIndicator.activeSelf != hasOrb) _orbitalIndicator.SetActive(hasOrb);
            if (hasOrb && _orbitalText != null)
                _orbitalText.text = "● Orbital Lv" + stats.OrbitalAbility.Level;
        }

        void UpdateSlot(int idx, AbilityBase ab, Color readyColor)
        {
            var s = _slots[idx];
            bool has = ab != null;
            if (s.Root.activeSelf != has) s.Root.SetActive(has);
            if (!has) return;

            bool ready = ab.IsReady;
            float fill = ab.Cooldown > 0f ? 1f - Mathf.Clamp01(ab.CooldownRemaining / ab.Cooldown) : 1f;
            s.Fill.fillAmount = fill;
            s.Fill.color = ready ? readyColor : new Color(0.4f, 0.4f, 0.4f, 1f);
            s.CDText.text = ready ? "READY" : ab.CooldownRemaining.ToString("F1") + "s";
            s.Root.GetComponent<Image>().color = ready
                ? new Color(0.12f, 0.14f, 0.20f, 0.92f)
                : new Color(0.08f, 0.08f, 0.12f, 0.85f);
        }

        Text MakeLabel(string name, Transform parent, string text, int size, Color color, Vector2 pos, Vector2 sz)
        {
            var t = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
            t.transform.SetParent(parent, false);
            var tx = t.GetComponent<Text>(); tx.font = _font; tx.fontSize = size; tx.color = color;
            tx.text = text; tx.horizontalOverflow = HorizontalWrapMode.Overflow; tx.verticalOverflow = VerticalWrapMode.Overflow;
            SetRect(t.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), pos, sz);
            return tx;
        }

        static void SetRect(RectTransform r, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            r.anchorMin = anchor; r.anchorMax = anchor; r.pivot = anchor;
            r.anchoredPosition = pos; r.sizeDelta = size;
        }
    }
}
