using UnityEngine;

namespace GrindAndGlory
{
    /// <summary>
    /// Component gắn trên Prefab UI_OffscreenIndicator.prefab (Mũi tên chỉ báo Boss & Rương Vũ Khí ngoài màn hình).
    /// Cho phép kéo thả thay đổi khung nền, viền, chữ khoảng cách và Sprite mũi tên trực tiếp trên Inspector.
    /// </summary>
    public class OffscreenIndicatorItem : MonoBehaviour
    {
        [Header("Thành phần Kéo thả trên Prefab / Inspector")]
        [SerializeField] private RectTransform _rootRect;
        [SerializeField] private UnityEngine.UI.Image _bgImage;
        [SerializeField] private UnityEngine.UI.Outline _bgOutline;
        [SerializeField] private UnityEngine.UI.Text _labelText;
        [SerializeField] private RectTransform _arrowRect;
        [SerializeField] private UnityEngine.UI.Image _arrowImage;

        public RectTransform RootRect => _rootRect != null ? _rootRect : (_rootRect = GetComponent<RectTransform>());
        public RectTransform ArrowRect => _arrowRect;

        public void ApplyThemeColors(Color arrowColor, Color bgColor)
        {
            if (_arrowImage != null) _arrowImage.color = arrowColor;
            if (_bgImage != null) _bgImage.color = bgColor;
            if (_bgOutline != null) _bgOutline.effectColor = new Color(arrowColor.r, arrowColor.g, arrowColor.b, 0.9f);
        }

        public void SetLabel(string text)
        {
            if (_labelText != null) _labelText.text = text;
        }
    }
}
