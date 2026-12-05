using UnityEngine;

namespace GrindAndGlory
{
    /// <summary>
    /// Component gắn trên từng Chướng ngại vật (Cây cối, Đá tảng, Cột cổ, Tường biên).
    /// Cho phép kéo thả tự do trên Scene View, tự động cập nhật Y-Sorting và bán kính va chạm.
    /// </summary>
    [ExecuteAlways]
    [DisallowMultipleComponent]
    public class SceneObstacle : MonoBehaviour
    {
        [Tooltip("Tích chọn nếu đây là vật cản viền bao quanh rìa bản đồ (không tính vào danh sách vật cản nội khu).")]
        public bool IsBoundaryWall = false;

        [Tooltip("Bán kính va chạm vật lý ngăn Nhân vật và Quái vật đi xuyên qua.")]
        [Range(0.2f, 3.0f)]
        public float CollisionRadius = 0.72f;

        [SerializeField] private SpriteRenderer _spriteRenderer;
        [SerializeField] private CircleCollider2D _circleCollider;
        [SerializeField] private SpriteRenderer _baseShadowRenderer;

        private Vector3 _lastPos;

        public void SetShadowRenderer(SpriteRenderer shadowRenderer)
        {
            _baseShadowRenderer = shadowRenderer;
        }

        private void OnEnable()
        {
            SyncVisualAndCollider();
        }

        private void Update()
        {
            if (!Application.isPlaying && transform.position != _lastPos)
            {
                SyncVisualAndCollider();
            }
        }

        private void OnValidate()
        {
            SyncVisualAndCollider();
        }

        public void SyncVisualAndCollider()
        {
            _lastPos = transform.position;
            if (_spriteRenderer == null) _spriteRenderer = GetComponent<SpriteRenderer>();
            int baseSort = MapEnvironmentBuilder.GetEntitySortingOrder(transform.position.y);
            if (_spriteRenderer != null)
            {
                _spriteRenderer.sortingOrder = baseSort;
            }

            if (_baseShadowRenderer == null)
            {
                Transform sh = transform.Find("ObstacleShadow");
                if (sh != null) _baseShadowRenderer = sh.GetComponent<SpriteRenderer>();
            }
            if (_baseShadowRenderer != null)
            {
                _baseShadowRenderer.gameObject.SetActive(!IsBoundaryWall);
                if (!IsBoundaryWall)
                {
                    _baseShadowRenderer.sortingOrder = baseSort - 2;
                    float parentScale = Mathf.Max(0.35f, Mathf.Abs(transform.localScale.x));
                    float worldDiameter = Mathf.Max(1.1f, CollisionRadius * 2.15f);
                    // obstacle_shadow.png is 64x44 @ 32 PPU => 2.0w x 1.375h at localScale = 1
                    float s = (worldDiameter / 2.0f) / parentScale;
                    _baseShadowRenderer.transform.localScale = new Vector3(s, s, 1f);
                }
            }

            if (!IsBoundaryWall)
            {
                if (_circleCollider == null) _circleCollider = GetComponent<CircleCollider2D>();
                if (_circleCollider != null)
                {
                    _circleCollider.radius = CollisionRadius;
                }
            }
        }

#if UNITY_EDITOR
        private void OnDrawGizmosSelected()
        {
            if (IsBoundaryWall) return;
            Gizmos.color = new Color(0.2f, 0.95f, 0.4f, 0.75f);
            Gizmos.DrawWireSphere(transform.position, CollisionRadius);
        }
#endif
    }
}
