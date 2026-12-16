using System.Collections.Generic;
using UnityEngine;

namespace GrindAndGlory
{
    /// <summary>
    /// Component gắn trên Prefab World_FloatingTextPopup.prefab (Chữ nổi sát thương / hồi máu / trạng thái).
    /// Cho phép kéo thả chỉnh Font, cỡ chữ, vị trí bóng đổ, tốc độ bay và thời gian hiển thị ngay trên Inspector.
    /// </summary>
    public class FloatingTextPopup : MonoBehaviour
    {
        private const int MaxPoolSize = 80;
        private static readonly Queue<FloatingTextPopup> _pool = new Queue<FloatingTextPopup>();
        private static readonly List<FloatingTextPopup> _activePopups = new List<FloatingTextPopup>();

        [Header("Thành phần Kéo thả trên Prefab (World_FloatingTextPopup)")]
        [SerializeField] private TextMesh _textMesh;
        [SerializeField] private TextMesh _shadowMesh;
        [SerializeField] private float _defaultLifetime = 0.78f;
        [SerializeField] private float _floatSpeedY = 1.65f;
        [SerializeField] private float _randomSpreadX = 0.35f;

        private Vector3 _velocity;
        private float _lifetime = 0.78f;
        private float _timer;
        private Color _baseColor;
        private bool _inPool;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void ClearPool()
        {
            _pool.Clear();
            _activePopups.Clear();
        }

        public static void ReturnAllActiveToPool()
        {
            for (int i = _activePopups.Count - 1; i >= 0; i--)
            {
                if (_activePopups[i] != null)
                {
                    _activePopups[i].ReturnToPool();
                }
            }
            _activePopups.Clear();
        }

        private static FloatingTextPopup Rent()
        {
            while (_pool.Count > 0)
            {
                FloatingTextPopup cached = _pool.Dequeue();
                if (cached != null)
                {
                    cached._inPool = false;
                    cached.gameObject.SetActive(true);
                    return cached;
                }
            }

            GameObject prefab = GameDatabase.GetFloatingTextPopupPrefab();
            if (prefab == null) return null;

            GameObject inst = Instantiate(prefab);
            inst.name = "PopupText";
            FloatingTextPopup pop = inst.GetComponent<FloatingTextPopup>();
            if (pop != null && pop._textMesh == null)
            {
                pop._textMesh = inst.GetComponent<TextMesh>();
                Transform sh = inst.transform.Find("Shadow");
                if (sh != null) pop._shadowMesh = sh.GetComponent<TextMesh>();
            }
            return pop;
        }

        public static void Spawn(Vector3 worldPos, string text, Color color, float fontSize = 0.14f)
        {
            if (!Application.isPlaying) return;

            FloatingTextPopup pop = Rent();
            if (pop == null) return;

            pop.transform.position = worldPos + new Vector3(UnityEngine.Random.Range(-0.22f, 0.22f), 0.65f, -1f);
            pop.transform.localScale = Vector3.one * (fontSize * 1.15f);

            if (pop._textMesh != null)
            {
                pop._textMesh.text = text;
                pop._textMesh.color = color;
            }
            if (pop._shadowMesh != null)
            {
                pop._shadowMesh.text = text;
                pop._shadowMesh.color = new Color(0f, 0f, 0f, 0.92f);
            }
            pop._baseColor = color;
            pop._lifetime = Mathf.Max(0.15f, pop._defaultLifetime);
            pop._timer = 0f;
            pop._velocity = new Vector3(UnityEngine.Random.Range(-pop._randomSpreadX, pop._randomSpreadX), pop._floatSpeedY, 0f);
            _activePopups.Add(pop);
        }

        private void ReturnToPool()
        {
            if (_inPool) return;
            _activePopups.Remove(this);
            if (_pool.Count >= MaxPoolSize)
            {
                Destroy(gameObject);
                return;
            }
            _inPool = true;
            gameObject.SetActive(false);
            _pool.Enqueue(this);
        }

        private void OnDestroy()
        {
            _activePopups.Remove(this);
        }

        private void Update()
        {
            _timer += Time.deltaTime;
            transform.position += _velocity * Time.deltaTime;
            _velocity.y *= 0.96f;

            float alpha = Mathf.Clamp01(1f - (_timer / _lifetime));
            if (_textMesh != null)
            {
                _textMesh.color = new Color(_baseColor.r, _baseColor.g, _baseColor.b, alpha);
            }
            if (_shadowMesh != null)
            {
                _shadowMesh.color = new Color(0f, 0f, 0f, alpha * 0.92f);
            }

            if (_timer >= _lifetime)
            {
                ReturnToPool();
            }
        }
    }
}
