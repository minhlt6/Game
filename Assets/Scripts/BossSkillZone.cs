using UnityEngine;

namespace GrindAndGlory
{
    // Locked ground target with expanding fill telegraph: hero can time Space Dash cleanly before impact.
    public sealed class BossSkillZone : MonoBehaviour
    {
        private static Sprite _cachedDiscSprite;

        private EnemyController owner;
        private float radius, warning, age, nextTick;
        private bool fired;
        private LineRenderer ring;
        private Transform fillDisc;
        private SpriteRenderer fillRenderer;
        private Material material;
        private Color tint;
        private string skill;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ClearStaticSprite()
        {
            _cachedDiscSprite = null;
        }

        private static Sprite GetDiscSprite()
        {
            if (_cachedDiscSprite != null) return _cachedDiscSprite;
            const int size = 128;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color[] cols = new Color[size * size];
            float half = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - half) / half;
                    float dy = (y - half) / half;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    if (d <= 1.0f)
                    {
                        float rim = Mathf.SmoothStep(0.65f, 1.0f, d);
                        float alpha = Mathf.Lerp(0.22f, 0.52f, rim) * Mathf.SmoothStep(1.0f, 0.94f, d);
                        cols[y * size + x] = new Color(1f, 1f, 1f, alpha);
                    }
                    else
                    {
                        cols[y * size + x] = Color.clear;
                    }
                }
            }
            tex.SetPixels(cols);
            tex.Apply();
            tex.filterMode = FilterMode.Bilinear;
            _cachedDiscSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size * 0.5f);
            return _cachedDiscSprite;
        }

        public static void Spawn(EnemyController boss, Vector2 target, float radius, float warning)
        {
            var obj = new GameObject("BossSkillWarning");
            obj.transform.position = target;
            var zone = obj.AddComponent<BossSkillZone>();
            zone.owner = boss;
            zone.radius = radius;
            zone.warning = warning;
            string id = boss.Definition.Id;
            zone.skill = id == "boss_goblin" ? "BẪY TRÓI CHÂN"
                : id == "boss_golem" ? "ĐỊA CHẤN"
                : id == "boss_bone_gargoyle" ? "MƯA XƯƠNG"
                : id == "boss_grim_reaper" ? "LƯỠI HÁI TỬ THẦN"
                : id == "boss_guardian_fire" ? "BIỂN LỬA"
                : "ẤN TỬ VONG";
            zone.tint = boss.Definition.AppliesBurn
                ? new Color(1f, 0.35f, 0.1f)
                : (boss.Definition.AppliesBleed ? new Color(0.9f, 0.25f, 0.65f) : new Color(1f, 0.75f, 0.2f));

            // 1. Outer crisp warning border ring
            zone.ring = obj.AddComponent<LineRenderer>();
            zone.material = new Material(Shader.Find("Sprites/Default"));
            zone.ring.sharedMaterial = zone.material;
            zone.ring.useWorldSpace = false;
            zone.ring.loop = true;
            zone.ring.widthMultiplier = 0.09f;
            zone.ring.positionCount = 64;
            zone.ring.sortingOrder = 1501;
            for (int i = 0; i < 64; i++)
            {
                float angle = i * Mathf.PI * 2f / 64;
                zone.ring.SetPosition(i, new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * radius);
            }

            // 2. Expanding telegraph fill disc showing exact detonation timing
            GameObject discObj = new GameObject("TelegraphFill");
            discObj.transform.SetParent(obj.transform, false);
            discObj.transform.localScale = Vector3.one * 0.05f;
            zone.fillDisc = discObj.transform;
            zone.fillRenderer = discObj.AddComponent<SpriteRenderer>();
            zone.fillRenderer.sprite = GetDiscSprite();
            zone.fillRenderer.color = new Color(zone.tint.r, zone.tint.g, zone.tint.b, 0.45f);
            zone.fillRenderer.sortingOrder = 1499;

            FloatingTextPopup.Spawn(target + Vector2.up, zone.skill + "!", zone.tint, 0.14f);
        }

        private void OnDestroy()
        {
            if (material != null) Destroy(material);
        }

        private void Update()
        {
            var manager = GrindAndGloryManager.Instance;
            if (owner == null || owner.IsDead || manager == null ||
                (manager.State != GameFlowState.Playing && manager.State != GameFlowState.Paused && manager.State != GameFlowState.LevelUpSelection))
            {
                Destroy(gameObject);
                return;
            }
            if (!manager.IsGameplayActive) return;

            age += Time.deltaTime;
            float progress = Mathf.Clamp01(age / Mathf.Max(0.05f, warning));
            ring.startColor = ring.endColor = new Color(tint.r, tint.g, tint.b, age < warning ? 0.55f + 0.45f * Mathf.PingPong(age * 5f, 1f) : 1f);

            if (fillDisc != null && fillRenderer != null)
            {
                if (age < warning)
                {
                    float curRadius = Mathf.Lerp(0.08f, radius, progress);
                    fillDisc.localScale = new Vector3(curRadius, curRadius, 1f);
                    fillRenderer.color = new Color(tint.r, tint.g, tint.b, Mathf.Lerp(0.32f, 0.78f, progress));
                }
                else
                {
                    fillDisc.localScale = new Vector3(radius, radius, 1f);
                    fillRenderer.color = new Color(tint.r, tint.g, tint.b, 0.42f);
                }
            }

            if (age < warning) return;

            bool fire = owner.Definition.AppliesBurn;
            bool bleed = owner.Definition.AppliesBleed;
            if (!fired || (fire && age >= nextTick))
            {
                bool firstImpact = !fired;
                fired = true;
                nextTick = age + 0.85f;
                if (firstImpact && manager != null)
                {
                    manager.TriggerCameraShake(0.28f, 0.25f);
                }
                var player = PlayerController.Instance;
                if (player != null && !player.IsDead && Vector2.Distance(transform.position, player.transform.position) <= radius + 0.3f)
                {
                    if (!fire && !bleed) player.ApplyBossSlow(1.5f);
                    float mult = fire
                        ? (owner.Definition.Category == MonsterCategory.FinalBoss ? 0.95f : 0.85f)
                        : (owner.Definition.Category == MonsterCategory.FinalBoss ? (bleed ? 1.45f : 1.40f) : 1.30f);
                    player.TakeDamageFromMonster(owner.EffectiveStrength * mult, skill, fire, bleed);
                }
                CombatAoEEffect.SpawnImpactBurst(transform.position, "Sprites/fx_boss_aoe", tint, radius);
            }
            if (age >= warning + (fire ? 2.6f : 0.3f)) Destroy(gameObject);
        }
    }
}
