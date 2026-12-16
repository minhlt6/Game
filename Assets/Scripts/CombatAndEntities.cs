using System.Collections.Generic;
using UnityEngine;

namespace GrindAndGlory
{
    public enum DropItemType
    {
        EnergyCapsule = 0, // Hạt Kinh Nghiệm (energy_capsules) - EXP + Gold
        RedBall = 1,       // Cầu Sinh Lực 1 (redball) - Hồi 15% HP tối đa + Thanh tẩy bất lợi
        ItemEgg = 2,       // Cầu Sinh Lực 2 (item_egg) - Hồi 25% HP tối đa + Thanh tẩy + Tăng 25% tốc độ trong 5s
        ItemBox = 3        // Rương Vũ Khí (item_box) - Ưu tiên nâng +1 cấp vũ khí chưa max Lv.5 + Gold (150G/250G/350G)
    }

    public class FloatingTextPopup : MonoBehaviour
    {
        private const int MaxPoolSize = 80;
        private static readonly Queue<FloatingTextPopup> _pool = new Queue<FloatingTextPopup>();
        private static readonly List<FloatingTextPopup> _activePopups = new List<FloatingTextPopup>();

        private TextMesh _textMesh;
        private TextMesh _shadowMesh;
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

            GameObject go = new GameObject("PopupText");
            TextMesh tm = go.AddComponent<TextMesh>();
            tm.fontSize = 96;
            tm.characterSize = 0.09f;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.fontStyle = FontStyle.Bold;

            MeshRenderer mr = go.GetComponent<MeshRenderer>();
            if (mr != null) mr.sortingOrder = 5005;

            GameObject shObj = new GameObject("Shadow");
            shObj.transform.SetParent(go.transform, false);
            shObj.transform.localPosition = new Vector3(0.06f, -0.06f, 0.01f);
            TextMesh stm = shObj.AddComponent<TextMesh>();
            stm.fontSize = 96;
            stm.characterSize = 0.09f;
            stm.anchor = TextAnchor.MiddleCenter;
            stm.alignment = TextAlignment.Center;
            stm.fontStyle = FontStyle.Bold;
            MeshRenderer smr = shObj.GetComponent<MeshRenderer>();
            if (smr != null) smr.sortingOrder = 5004;

            FloatingTextPopup pop = go.AddComponent<FloatingTextPopup>();
            pop._textMesh = tm;
            pop._shadowMesh = stm;
            return pop;
        }

        public static void Spawn(Vector3 worldPos, string text, Color color, float fontSize = 0.14f)
        {
            if (!Application.isPlaying) return;

            FloatingTextPopup pop = Rent();
            pop.transform.position = worldPos + new Vector3(UnityEngine.Random.Range(-0.22f, 0.22f), 0.65f, -1f);
            pop.transform.localScale = Vector3.one * (fontSize * 1.15f);

            pop._textMesh.text = text;
            pop._textMesh.color = color;
            pop._shadowMesh.text = text;
            pop._shadowMesh.color = new Color(0f, 0f, 0f, 0.92f);
            pop._baseColor = color;
            pop._lifetime = 0.78f;
            pop._timer = 0f;
            pop._velocity = new Vector3(UnityEngine.Random.Range(-0.35f, 0.35f), 1.65f, 0f);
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
