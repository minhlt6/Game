using UnityEngine;

namespace GrindAndGlory
{
    /// <summary>
    /// Hệ thống Mũi tên chỉ hướng ngoài màn hình (Off-screen Indicator) cho Boss và Rương Vũ Khí.
    /// Sử dụng 100% các Prefab/Widget kéo thả đặt sẵn trên GameplayHUDPanel (Indicator_Boss, Indicator_Chest_0..1),
    /// không vẽ Texture2D bằng code và không tạo GameObject bằng code lúc chạy.
    /// </summary>
    public class OffscreenIndicatorHUD : MonoBehaviour
    {
        [Header("1. Các Widget Chỉ báo Kéo thả sẵn trên GameplayHUDPanel")]
        [SerializeField] private OffscreenIndicatorItem _bossIndicator;
        [SerializeField] private OffscreenIndicatorItem[] _chestIndicators = new OffscreenIndicatorItem[2];

        [Header("2. Prefab Mẫu Chỉ báo (Dự phòng khi kéo thả thêm ô mới)")]
        [SerializeField] private GameObject _indicatorPrefab;

        [Header("3. Thông số Lề Màn hình & Bán kính Xoay Mũi tên (Inspector)")]
        [SerializeField] private float _edgeMarginX = 105f;
        [SerializeField] private float _edgeMarginY = 140f;
        [SerializeField] private float _arrowOrbitRadius = 64f;
        [SerializeField] private string _bossPrefix = "BOSS";
        [SerializeField] private string _chestPrefix = "RƯƠNG";

        private RectTransform _parentRect;

        private void Awake()
        {
            _parentRect = GetComponent<RectTransform>();
            EnsureReferencesBound();
            HideAll();
        }

        private void EnsureReferencesBound()
        {
            if (_parentRect == null) _parentRect = GetComponent<RectTransform>();

            if (_bossIndicator == null)
            {
                Transform t = transform.Find("Indicator_Boss");
                if (t != null) _bossIndicator = t.GetComponent<OffscreenIndicatorItem>();
                else _bossIndicator = SpawnFromPrefabIfAvailable("Indicator_Boss", new Color(0.95f, 0.22f, 0.24f, 1f), new Color(0.22f, 0.05f, 0.07f, 0.88f));
            }

            if (_chestIndicators == null || _chestIndicators.Length == 0)
            {
                _chestIndicators = new OffscreenIndicatorItem[2];
            }

            for (int i = 0; i < _chestIndicators.Length; i++)
            {
                if (_chestIndicators[i] == null)
                {
                    Transform t = transform.Find($"Indicator_Chest_{i}");
                    if (t != null) _chestIndicators[i] = t.GetComponent<OffscreenIndicatorItem>();
                    else _chestIndicators[i] = SpawnFromPrefabIfAvailable($"Indicator_Chest_{i}", new Color(1f, 0.84f, 0.20f, 1f), new Color(0.20f, 0.15f, 0.04f, 0.88f));
                }
            }
        }

        private OffscreenIndicatorItem SpawnFromPrefabIfAvailable(string instanceName, Color arrowCol, Color bgCol)
        {
            GameObject prefab = _indicatorPrefab != null ? _indicatorPrefab : GameDatabase.GetOffscreenIndicatorPrefab();
            if (prefab == null) return null;

            GameObject inst = Instantiate(prefab, transform, false);
            inst.name = instanceName;
            inst.SetActive(false);
            OffscreenIndicatorItem item = inst.GetComponent<OffscreenIndicatorItem>();
            if (item != null) item.ApplyThemeColors(arrowCol, bgCol);
            return item;
        }

        private void LateUpdate()
        {
            if (!Application.isPlaying) return;
            if (_parentRect == null) EnsureReferencesBound();

            GrindAndGloryManager mgr = GrindAndGloryManager.Instance;
            Camera cam = mgr != null && mgr.MainCamera != null ? mgr.MainCamera : Camera.main;
            PlayerController player = PlayerController.Instance;
            if (mgr == null || !mgr.IsGameplayActive || cam == null || player == null || _parentRect == null)
            {
                HideAll();
                return;
            }

            // 1. Mũi tên chỉ hướng Boss
            if (mgr.ActiveBoss != null && !mgr.ActiveBoss.IsDead)
            {
                UpdateIndicator(_bossIndicator, cam, player.transform.position, mgr.ActiveBoss.transform.position, _bossPrefix);
            }
            else if (_bossIndicator != null)
            {
                _bossIndicator.gameObject.SetActive(false);
            }

            // 2. Mũi tên chỉ hướng Rương Vũ Khí (ItemBox)
            int chestIdx = 0;
            var drops = DropItemController.ActiveDrops;
            if (_chestIndicators != null)
            {
                for (int i = 0; i < drops.Count && chestIdx < _chestIndicators.Length; i++)
                {
                    DropItemController d = drops[i];
                    if (d == null || d.ItemType != DropItemType.ItemBox) continue;
                    if (UpdateIndicator(_chestIndicators[chestIdx], cam, player.transform.position, d.transform.position, _chestPrefix))
                    {
                        chestIdx++;
                    }
                }
                for (int i = chestIdx; i < _chestIndicators.Length; i++)
                {
                    if (_chestIndicators[i] != null) _chestIndicators[i].gameObject.SetActive(false);
                }
            }
        }

        private bool UpdateIndicator(OffscreenIndicatorItem w, Camera cam, Vector3 playerPos, Vector3 targetPos, string prefix)
        {
            if (w == null) return false;
            Vector3 vp = cam.WorldToViewportPoint(targetPos);
            bool onScreen = vp.z > 0f && vp.x >= 0.04f && vp.x <= 0.96f && vp.y >= 0.06f && vp.y <= 0.94f;
            if (onScreen)
            {
                w.gameObject.SetActive(false);
                return false;
            }

            w.gameObject.SetActive(true);
            Vector2 dir = (Vector2)(targetPos - cam.transform.position);
            if (dir.sqrMagnitude < 0.0001f) dir = Vector2.right;
            dir.Normalize();

            float halfW = (_parentRect.rect.width > 100f ? _parentRect.rect.width : 1920f) * 0.5f - _edgeMarginX;
            float halfH = (_parentRect.rect.height > 100f ? _parentRect.rect.height : 1080f) * 0.5f - _edgeMarginY;

            float tx = Mathf.Abs(dir.x) > 0.001f ? halfW / Mathf.Abs(dir.x) : float.MaxValue;
            float ty = Mathf.Abs(dir.y) > 0.001f ? halfH / Mathf.Abs(dir.y) : float.MaxValue;
            float t = Mathf.Min(tx, ty);
            Vector2 clampedPos = dir * t;

            if (w.RootRect != null) w.RootRect.anchoredPosition = clampedPos;
            if (w.ArrowRect != null)
            {
                float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
                w.ArrowRect.localRotation = Quaternion.Euler(0f, 0f, angle);
                w.ArrowRect.anchoredPosition = dir * _arrowOrbitRadius;
            }

            float distMeters = Vector2.Distance(playerPos, targetPos);
            w.SetLabel($"{prefix} {distMeters:0}m");
            return true;
        }

        private void HideAll()
        {
            if (_bossIndicator != null) _bossIndicator.gameObject.SetActive(false);
            if (_chestIndicators != null)
            {
                for (int i = 0; i < _chestIndicators.Length; i++)
                {
                    if (_chestIndicators[i] != null) _chestIndicators[i].gameObject.SetActive(false);
                }
            }
        }
    }
}
