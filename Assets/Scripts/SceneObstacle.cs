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

        private Vector3 _lastPos;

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
            if (_spriteRenderer != null)
            {
                _spriteRenderer.sortingOrder = MapEnvironmentBuilder.GetEntitySortingOrder(transform.position.y);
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
