using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace GrindAndGlory
{
    /// <summary>
    /// Mũi tên chỉ hướng ngoài màn hình (Off-screen Indicator) cho Boss (đỏ) và Rương Vũ Khí (vàng).
    /// Tự động hiển thị và xoay dọc theo viền màn hình khi mục tiêu nằm ngoài tầm nhìn Camera.
    /// </summary>
    public class OffscreenIndicatorHUD : MonoBehaviour
    {
        private const int MaxChestIndicators = 2;
        private static Sprite _cachedArrowSprite;

        private class IndicatorWidget
        {
            public GameObject Root;
            public RectTransform RootRect;
            public RectTransform ArrowRect;
            public Image ArrowImage;
            public Image BgImage;
            public Text LabelText;
        }

        private IndicatorWidget _bossWidget;
        private readonly List<IndicatorWidget> _chestWidgets = new List<IndicatorWidget>();
        private RectTransform _parentRect;
        private Font _font;
        private bool _built;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ClearStaticSprite()
        {
            _cachedArrowSprite = null;
        }

        private static Sprite GetArrowSprite()
        {
            if (_cachedArrowSprite != null) return _cachedArrowSprite;
            const int s = 48;
            Texture2D tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            Color[] cols = new Color[s * s];
            // Mũi tên hướng sang +X (0 độ)
            for (int y = 0; y < s; y++)
            {
                float ny = (y - (s - 1) * 0.5f) / (s * 0.5f); // -1 .. +1
                for (int x = 0; x < s; x++)
                {
                    float nx = (float)x / (s - 1); // 0 .. 1
                    float maxHalfY = (1f - nx) * 0.92f;
                    bool inTriangle = nx >= 0.12f && Mathf.Abs(ny) <= maxHalfY;
                    bool cutNotch = nx < 0.30f && Mathf.Abs(ny) < (0.30f - nx) * 1.15f;
                    if (inTriangle && !cutNotch)
                    {
                        bool onEdge = nx <= 0.18f || Mathf.Abs(ny) >= maxHalfY - 0.12f;
                        cols[y * s + x] = onEdge ? new Color(0.1f, 0.08f, 0.1f, 0.95f) : Color.white;
                    }
                    else
                    {
                        cols[y * s + x] = Color.clear;
                    }
                }
            }
            tex.SetPixels(cols);
            tex.Apply();
            tex.filterMode = FilterMode.Bilinear;
            _cachedArrowSprite = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 48f);
            return _cachedArrowSprite;
        }

        public void Initialize(Font uiFont)
        {
            _font = uiFont != null ? uiFont : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            _parentRect = GetComponent<RectTransform>();
            if (_built) return;
            _built = true;

            _bossWidget = CreateWidget("Indicator_Boss", new Color(0.95f, 0.22f, 0.24f, 1f), new Color(0.22f, 0.05f, 0.07f, 0.88f));
            for (int i = 0; i < MaxChestIndicators; i++)
            {
                _chestWidgets.Add(CreateWidget($"Indicator_Chest_{i}", new Color(1f, 0.84f, 0.20f, 1f), new Color(0.20f, 0.15f, 0.04f, 0.88f)));
            }
        }

        private IndicatorWidget CreateWidget(string name, Color arrowColor, Color bgColor)
        {
            GameObject root = new GameObject(name, typeof(RectTransform));
            root.transform.SetParent(transform, false);
            RectTransform rt = root.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(118f, 44f);

            GameObject bgObj = new GameObject("PillBG", typeof(RectTransform), typeof(Image));
            bgObj.transform.SetParent(root.transform, false);
            RectTransform bgRt = bgObj.GetComponent<RectTransform>();
            bgRt.sizeDelta = new Vector2(104f, 32f);
            Image bgImg = bgObj.GetComponent<Image>();
            bgImg.sprite = ResourceCache.GetWhiteSprite();
            bgImg.color = bgColor;
            bgImg.raycastTarget = false;
            Outline ol = bgObj.AddComponent<Outline>();
            ol.effectColor = new Color(arrowColor.r, arrowColor.g, arrowColor.b, 0.9f);
            ol.effectDistance = new Vector2(1.5f, -1.5f);

            GameObject txtObj = new GameObject("DistLabel", typeof(RectTransform), typeof(Text));
            txtObj.transform.SetParent(bgObj.transform, false);
            RectTransform txtRt = txtObj.GetComponent<RectTransform>();
            txtRt.sizeDelta = new Vector2(196f, 56f);
            txtRt.localScale = new Vector3(0.5f, 0.5f, 1f);
            Text txt = txtObj.GetComponent<Text>();
            txt.font = _font != null ? _font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            txt.fontSize = 30;
            txt.fontStyle = FontStyle.Bold;
            txt.alignment = TextAnchor.MiddleCenter;
            txt.color = Color.white;
            txt.raycastTarget = false;

            GameObject arrowObj = new GameObject("Arrow", typeof(RectTransform), typeof(Image));
            arrowObj.transform.SetParent(root.transform, false);
            RectTransform arrRt = arrowObj.GetComponent<RectTransform>();
            arrRt.sizeDelta = new Vector2(30f, 30f);
            Image arrImg = arrowObj.GetComponent<Image>();
            arrImg.sprite = GetArrowSprite();
            arrImg.color = arrowColor;
            arrImg.raycastTarget = false;

            root.SetActive(false);
            return new IndicatorWidget
            {
                Root = root,
                RootRect = rt,
                ArrowRect = arrRt,
                ArrowImage = arrImg,
                BgImage = bgImg,
                LabelText = txt
            };
        }

        private void LateUpdate()
        {
            if (!Application.isPlaying) return;
            if (!_built) Initialize(null);

            GrindAndGloryManager mgr = GrindAndGloryManager.Instance;
            Camera cam = Camera.main;
            PlayerController player = PlayerController.Instance;
            if (mgr == null || !mgr.IsGameplayActive || cam == null || player == null || _parentRect == null)
            {
                HideAll();
                return;
            }

            // 1. Mũi tên chỉ hướng Boss
            if (mgr.ActiveBoss != null && !mgr.ActiveBoss.IsDead)
            {
                UpdateIndicator(_bossWidget, cam, player.transform.position, mgr.ActiveBoss.transform.position, "BOSS");
            }
            else if (_bossWidget != null && _bossWidget.Root != null)
            {
                _bossWidget.Root.SetActive(false);
            }

            // 2. Mũi tên chỉ hướng Rương Vũ Khí (ItemBox)
            int chestIdx = 0;
            var drops = DropItemController.ActiveDrops;
            for (int i = 0; i < drops.Count && chestIdx < _chestWidgets.Count; i++)
            {
                DropItemController d = drops[i];
                if (d == null || d.ItemType != DropItemType.ItemBox) continue;
                if (UpdateIndicator(_chestWidgets[chestIdx], cam, player.transform.position, d.transform.position, "RƯƠNG"))
                {
                    chestIdx++;
                }
            }
            for (int i = chestIdx; i < _chestWidgets.Count; i++)
            {
                if (_chestWidgets[i].Root != null) _chestWidgets[i].Root.SetActive(false);
            }
        }

        private bool UpdateIndicator(IndicatorWidget w, Camera cam, Vector3 playerPos, Vector3 targetPos, string prefix)
        {
            if (w == null || w.Root == null) return false;
            Vector3 vp = cam.WorldToViewportPoint(targetPos);
            bool onScreen = vp.z > 0f && vp.x >= 0.04f && vp.x <= 0.96f && vp.y >= 0.06f && vp.y <= 0.94f;
            if (onScreen)
            {
                w.Root.SetActive(false);
                return false;
            }

            w.Root.SetActive(true);
            Vector2 dir = ((Vector2)(targetPos - cam.transform.position));
            if (dir.sqrMagnitude < 0.0001f) dir = Vector2.right;
            dir.Normalize();

            float halfW = (_parentRect.rect.width > 100f ? _parentRect.rect.width : 1920f) * 0.5f - 105f;
            float halfH = (_parentRect.rect.height > 100f ? _parentRect.rect.height : 1080f) * 0.5f - 140f;

            float tx = Mathf.Abs(dir.x) > 0.001f ? halfW / Mathf.Abs(dir.x) : float.MaxValue;
            float ty = Mathf.Abs(dir.y) > 0.001f ? halfH / Mathf.Abs(dir.y) : float.MaxValue;
            float t = Mathf.Min(tx, ty);
            Vector2 clampedPos = dir * t;

            w.RootRect.anchoredPosition = clampedPos;
            float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
            w.ArrowRect.localRotation = Quaternion.Euler(0f, 0f, angle);
            w.ArrowRect.anchoredPosition = dir * 64f;

            float distMeters = Vector2.Distance(playerPos, targetPos);
            w.LabelText.text = $"{prefix} {distMeters:0}m";
            return true;
        }

        private void HideAll()
        {
            if (_bossWidget != null && _bossWidget.Root != null) _bossWidget.Root.SetActive(false);
            for (int i = 0; i < _chestWidgets.Count; i++)
            {
                if (_chestWidgets[i].Root != null) _chestWidgets[i].Root.SetActive(false);
            }
        }
    }
}
