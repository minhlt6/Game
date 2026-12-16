using UnityEngine;

namespace GrindAndGlory
{
    /// <summary>
    /// Component gắn trên Prefab VFX_DashEcho.prefab (Dư ảnh mờ dần khi nhân vật Lướt né).
    /// Cho phép chỉnh màu dư ảnh và thời gian mờ dần trực tiếp trên Inspector.
    /// </summary>
    public sealed class DashEchoFade : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer _spriteRenderer;
        [SerializeField] private Color _echoColor = new Color(0.3f, 0.9f, 1f, 0.38f);
        [SerializeField] private float _fadeDuration = 0.25f;

        private float _age;

        public void SetupEcho(Sprite sourceSprite, bool flipX, int sortingOrder)
        {
            if (_spriteRenderer == null) _spriteRenderer = GetComponent<SpriteRenderer>();
            _age = 0f;
            if (_spriteRenderer != null)
            {
                _spriteRenderer.sprite = sourceSprite;
                _spriteRenderer.flipX = flipX;
                _spriteRenderer.sortingOrder = sortingOrder;
                _spriteRenderer.color = _echoColor;
            }
        }

        private void Update()
        {
            _age += Time.deltaTime;
            float dur = Mathf.Max(0.05f, _fadeDuration);
            if (_spriteRenderer != null)
            {
                float alpha = Mathf.Max(0f, _echoColor.a * (1f - _age / dur));
                _spriteRenderer.color = new Color(_echoColor.r, _echoColor.g, _echoColor.b, alpha);
            }
            if (_age >= dur)
            {
                Destroy(gameObject);
            }
        }
    }
}
