using UnityEngine;

namespace GrindAndGlory
{
    /// <summary>
    /// Component gắn trên từng ô Trang bị Vũ khí (UI_WeaponSlot.prefab) và Kỹ năng Nội tại (UI_PassiveSlot.prefab).
    /// Toàn bộ khung nền, viền, icon, chữ cấp độ và bảng màu đều kéo thả trực tiếp trên Inspector —
    /// không bao giờ Destroy hay tạo mới GameObject lúc chạy, giữ nguyên 100% bố cục người dùng kéo thả trên HUD.
    /// </summary>
    public class EquipmentSlotUI : MonoBehaviour
    {
        [Header("1. Thành phần Giao diện Kéo thả (UI References)")]
        [SerializeField] private UnityEngine.UI.Image _backgroundImage;
        [SerializeField] private UnityEngine.UI.Outline _slotOutline;
        [SerializeField] private UnityEngine.UI.Image _iconImage;
        [SerializeField] private UnityEngine.UI.Text _levelText;

        [Header("2. Mã Kỹ năng Nội tại Mặc định (Dùng cho Ô Passive)")]
        [SerializeField] private string _presetPassiveId = "";

        [Header("3. Bảng Màu Trạng thái (Tùy chỉnh trực tiếp trên Inspector)")]
        [SerializeField] private Color _activeBgColor = new Color(0.14f, 0.17f, 0.26f, 1f);
        [SerializeField] private Color _emptyBgColor = new Color(0.11f, 0.13f, 0.18f, 0.65f);
        [SerializeField] private Color _activeOutlineColor = new Color(0.95f, 0.75f, 0.25f, 0.85f);
        [SerializeField] private Color _emptyOutlineColor = new Color(0.30f, 0.35f, 0.45f, 0.50f);
        [SerializeField] private Color _activeTextColor = new Color(1f, 0.90f, 0.30f, 1f);
        [SerializeField] private Color _emptyTextColor = new Color(0.60f, 0.60f, 0.60f, 1f);
        [SerializeField] [Range(0f, 1f)] private float _lockedIconAlpha = 0.28f;

        public string PresetPassiveId => _presetPassiveId;

        public void ApplyWeaponState(bool hasWeapon, Sprite iconSprite, int level, float computedDamage)
        {
            if (_backgroundImage != null)
            {
                _backgroundImage.color = hasWeapon ? _activeBgColor : _emptyBgColor;
            }
            if (_slotOutline != null)
            {
                _slotOutline.effectColor = hasWeapon ? _activeOutlineColor : _emptyOutlineColor;
            }
            if (_iconImage != null)
            {
                _iconImage.enabled = hasWeapon && iconSprite != null;
                if (hasWeapon && iconSprite != null)
                {
                    _iconImage.sprite = iconSprite;
                    _iconImage.color = Color.white;
                }
            }
            if (_levelText != null)
            {
                _levelText.enabled = hasWeapon;
                _levelText.color = _activeTextColor;
                _levelText.text = hasWeapon ? $"Lv.{level} ({computedDamage:0})" : "";
            }
        }

        public void ApplyPassiveState(Sprite iconSprite, int level)
        {
            bool unlocked = level > 0;
            if (_backgroundImage != null)
            {
                _backgroundImage.color = unlocked ? _activeBgColor : _emptyBgColor;
            }
            if (_slotOutline != null)
            {
                _slotOutline.effectColor = unlocked ? _activeOutlineColor : _emptyOutlineColor;
            }
            if (_iconImage != null)
            {
                _iconImage.enabled = iconSprite != null;
                if (iconSprite != null)
                {
                    _iconImage.sprite = iconSprite;
                }
                _iconImage.color = unlocked ? Color.white : new Color(1f, 1f, 1f, _lockedIconAlpha);
            }
            if (_levelText != null)
            {
                _levelText.enabled = true;
                _levelText.color = unlocked ? _activeTextColor : _emptyTextColor;
                _levelText.text = unlocked ? $"Lv.{level}" : "-";
            }
        }
    }
}
