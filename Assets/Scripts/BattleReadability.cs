using UnityEngine;

namespace GrindAndGlory
{
    /// <summary>
    /// Quản lý bóng đổ dưới chân (GroundShadow đặt sẵn trong Hero Prefab) và sinh Prefab dư ảnh Lướt né (VFX_DashEcho.prefab).
    /// Không tạo GameObject bằng code lúc chạy.
    /// </summary>
    public sealed class BattleReadability : MonoBehaviour
    {
        [Header("Kéo thả Bóng đổ & Prefab Dư ảnh Lướt né (Inspector)")]
        [SerializeField] private SpriteRenderer _sourceRenderer;
        [SerializeField] private SpriteRenderer _groundShadow;
        [SerializeField] private GameObject _dashEchoPrefab;
        [SerializeField] private float _echoInterval = 0.045f;

        private float _nextEchoTime;

        private void Awake()
        {
            if (_sourceRenderer == null) _sourceRenderer = GetComponent<SpriteRenderer>();
            if (_groundShadow == null)
            {
                Transform shadowTr = transform.Find("GroundShadow");
                if (shadowTr != null) _groundShadow = shadowTr.GetComponent<SpriteRenderer>();
            }
        }

        private void LateUpdate()
        {
            if (_sourceRenderer == null) return;

            if (_groundShadow != null)
            {
                _groundShadow.sprite = _sourceRenderer.sprite;
                _groundShadow.flipX = _sourceRenderer.flipX;
                _groundShadow.sortingOrder = _sourceRenderer.sortingOrder - 1;
            }

            PlayerController player = GetComponent<PlayerController>();
            if (player == null || GrindAndGloryManager.Instance == null || !GrindAndGloryManager.Instance.IsGameplayActive) return;

            float elapsed = player.DashCooldownDuration - player.DashCooldownRemaining;
            if (player.DashCooldownRemaining <= 0f || elapsed > 0.22f || Time.time < _nextEchoTime) return;

            _nextEchoTime = Time.time + Mathf.Max(0.02f, _echoInterval);
            GameObject prefab = _dashEchoPrefab != null ? _dashEchoPrefab : GameDatabase.GetDashEchoPrefab();
            if (prefab == null) return;

            GameObject echo = Instantiate(prefab, transform.position, transform.rotation);
            echo.name = "DashEcho";
            echo.transform.localScale = transform.lossyScale;
            DashEchoFade fade = echo.GetComponent<DashEchoFade>();
            if (fade != null)
            {
                fade.SetupEcho(_sourceRenderer.sprite, _sourceRenderer.flipX, _sourceRenderer.sortingOrder - 1);
            }
        }
    }
}
