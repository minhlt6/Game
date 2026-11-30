using System.Collections.Generic;
using UnityEngine;

namespace GrindAndGlory
{
    public class DropItemController : MonoBehaviour
    {
        public static readonly List<DropItemController> ActiveDrops = new List<DropItemController>();

        [Header("Cấu hình Vật phẩm rơi (Inspector / Prefab)")]
        public DropItemType ItemType;
        public int ExpValue = 2;
        public int GoldValue = 10;
        [SerializeField] private SpriteRenderer _spriteRenderer;

        private float _bobPhase;
        private Vector3 _basePos;
        private bool _isMagnetized;
        private bool _spawnedByCode;

        private void Start()
        {
            if (!_spawnedByCode && Application.isPlaying)
            {
                _basePos = transform.position;
                _bobPhase = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
                if (!ActiveDrops.Contains(this)) ActiveDrops.Add(this);
            }
        }

        public static DropItemController SpawnDrop(Vector2 pos, DropItemType type, int expVal = 2, int goldVal = 10)
        {
            Vector2 offset = UnityEngine.Random.insideUnitCircle * 0.35f;
            Vector3 spawnPos = new Vector3(pos.x + offset.x, pos.y + offset.y, 0f);

            GameObject prefab = GameDatabase.GetDropPrefab(type);
            GameObject go;
            DropItemController ctrl;
            SpriteRenderer sr;

            if (prefab != null)
            {
                go = Instantiate(prefab, spawnPos, Quaternion.identity);
                go.name = $"Drop_{type}";
                ctrl = go.GetComponent<DropItemController>();
                if (ctrl == null) ctrl = go.AddComponent<DropItemController>();
                sr = go.GetComponent<SpriteRenderer>();
                if (sr == null) sr = go.AddComponent<SpriteRenderer>();
            }
            else
            {
                go = new GameObject($"Drop_{type}");
                go.transform.position = spawnPos;
                sr = go.AddComponent<SpriteRenderer>();
                ctrl = go.AddComponent<DropItemController>();
            }

            sr.sortingOrder = MapEnvironmentBuilder.GetEntitySortingOrder(spawnPos.y, -5);
            ctrl._spriteRenderer = sr;
            ctrl._spawnedByCode = true;
            ctrl.ItemType = type;
            ctrl.ExpValue = expVal;
            ctrl.GoldValue = goldVal;
            ctrl._basePos = spawnPos;
            ctrl._bobPhase = UnityEngine.Random.Range(0f, Mathf.PI * 2f);

            SpriteAnimator existingAnim = go.GetComponent<SpriteAnimator>();
            switch (type)
            {
                case DropItemType.EnergyCapsule:
                {
                    if (sr.sprite == null) sr.sprite = ResourceCache.GetSprite("Sprites/item_energy_capsules", 96f);
                    SpriteAnimator anim = existingAnim != null ? existingAnim : go.AddComponent<SpriteAnimator>();
                    anim.Initialize("energy_capsules", 96f, 8f, false, true, "idle");
                    if (prefab == null) go.transform.localScale = Vector3.one * 0.72f;
                    break;
                }
                case DropItemType.RedBall:
                    if (sr.sprite == null) sr.sprite = ResourceCache.GetSprite("Sprites/item_redball", 32f);
                    if (prefab == null) go.transform.localScale = Vector3.one * 0.9f;
                    break;
                case DropItemType.ItemEgg:
                    if (sr.sprite == null) sr.sprite = ResourceCache.GetSprite("Sprites/item_egg", 84f);
                    if (prefab == null) go.transform.localScale = Vector3.one * 0.85f;
                    break;
                case DropItemType.ItemBox:
                {
                    if (sr.sprite == null) sr.sprite = ResourceCache.GetSprite("Sprites/item_box", 72f);
                    SpriteAnimator anim = existingAnim != null ? existingAnim : go.AddComponent<SpriteAnimator>();
                    anim.Initialize("item_box", 72f, 8f, false, true, "idle");
                    if (prefab == null) go.transform.localScale = Vector3.one * 1.05f;
                    break;
                }
            }

            if (!ActiveDrops.Contains(ctrl)) ActiveDrops.Add(ctrl);
            return ctrl;
        }

        private void OnDestroy()
        {
            ActiveDrops.Remove(this);
        }

        private void Update()
        {
            if (GrindAndGloryManager.Instance == null || !GrindAndGloryManager.Instance.IsGameplayActive) return;
            PlayerController player = PlayerController.Instance;
            if (player == null || player.IsDead) return;

            Vector2 pPos = player.transform.position;
            Vector2 myPos = transform.position;
            float dist = Vector2.Distance(pPos, myPos);

            float magnetRadius = player.GetPickupMagnetRadius();
            if (ItemType == DropItemType.ItemBox) magnetRadius *= 0.65f;

            if (dist <= magnetRadius)
            {
                _isMagnetized = true;
            }

            if (_isMagnetized)
            {
                Vector2 dir = (pPos - myPos).normalized;
                float pullSpeed = Mathf.Max(8.5f, player.GetEffectiveMoveSpeed() * 2.2f);
                transform.position += (Vector3)(dir * pullSpeed * Time.deltaTime);
                if (dist <= 0.55f)
                {
                    player.CollectDropItem(this);
                    Destroy(gameObject);
                }
            }
            else
            {
                _bobPhase += Time.deltaTime * 4f;
                transform.position = _basePos + new Vector3(0f, Mathf.Sin(_bobPhase) * 0.08f, 0f);
            }
        }
    }
}
