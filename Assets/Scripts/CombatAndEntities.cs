using UnityEngine;

namespace GrindAndGlory
{
    public enum DropItemType
    {
        EnergyCapsule = 0, // Hạt Kinh Nghiệm (energy_capsules)
        RedBall = 1,       // Cầu Sinh Lực 1 (redball) - 30% HP
        ItemEgg = 2,       // Cầu Sinh Lực 2 (item_egg) - 50% HP + Speed buff
        ItemBox = 3        // Rương Vũ Khí (item_box / golden_mimic) - Nâng cấp vũ khí 1-2 cấp + Gold
    }

    public class FloatingTextPopup : MonoBehaviour
    {
        private TextMesh _textMesh;
        private TextMesh _shadowMesh;
        private Vector3 _velocity;
        private float _lifetime = 0.78f;
        private float _timer;
        private Color _baseColor;

        public static void Spawn(Vector3 worldPos, string text, Color color, float fontSize = 0.14f)
        {
            if (!Application.isPlaying) return;

            GameObject go = new GameObject("PopupText");
            go.transform.position = worldPos + new Vector3(UnityEngine.Random.Range(-0.22f, 0.22f), 0.65f, -1f);
            go.transform.localScale = Vector3.one * (fontSize * 1.15f);

            TextMesh tm = go.AddComponent<TextMesh>();
            tm.text = text;
            tm.fontSize = 96;
            tm.characterSize = 0.09f;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.fontStyle = FontStyle.Bold;
            tm.color = color;

            MeshRenderer mr = go.GetComponent<MeshRenderer>();
            if (mr != null) mr.sortingOrder = 5005;

            GameObject shObj = new GameObject("Shadow");
            shObj.transform.SetParent(go.transform, false);
            shObj.transform.localPosition = new Vector3(0.06f, -0.06f, 0.01f);
            TextMesh stm = shObj.AddComponent<TextMesh>();
            stm.text = text;
            stm.fontSize = 96;
            stm.characterSize = 0.09f;
            stm.anchor = TextAnchor.MiddleCenter;
            stm.alignment = TextAlignment.Center;
            stm.fontStyle = FontStyle.Bold;
            stm.color = new Color(0f, 0f, 0f, 0.92f);
            MeshRenderer smr = shObj.GetComponent<MeshRenderer>();
            if (smr != null) smr.sortingOrder = 5004;

            FloatingTextPopup pop = go.AddComponent<FloatingTextPopup>();
            pop._textMesh = tm;
            pop._shadowMesh = stm;
            pop._baseColor = color;
            pop._velocity = new Vector3(UnityEngine.Random.Range(-0.35f, 0.35f), 1.65f, 0f);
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
                Destroy(gameObject);
            }
        }
    }
}
