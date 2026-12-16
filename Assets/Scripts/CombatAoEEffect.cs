using System.Collections.Generic;
using UnityEngine;

namespace GrindAndGlory
{
    /// <summary>
    /// Component gắn trên Prefab VFX_CombatAoEEffect.prefab (Tia lửa đầu nòng, Vệt chém, Sấm sét & Sóng xung kích Boss).
    /// Sử dụng Object Pool từ Prefab kéo thả trên MasterGameDatabase, không tạo GameObject bằng code lúc chạy.
    /// </summary>
    public class CombatAoEEffect : MonoBehaviour
    {
        private const int MaxPoolSize = 90;
        private static readonly Queue<CombatAoEEffect> _pool = new Queue<CombatAoEEffect>();

        [SerializeField] private SpriteRenderer _sr;

        private float _duration = 0.28f;
        private float _timer;
        private Color _startColor;
        private Vector3 _startScale;
        private Vector3 _endScale;
        private float _bossRadius;
        private float _bossDamage;
        private bool _bossBurn;
        private bool _bossBleed;
        private bool _bossHit;
        private bool _inPool;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void ClearPool()
        {
            _pool.Clear();
        }

        private static CombatAoEEffect Rent(string objName)
        {
            while (_pool.Count > 0)
            {
                CombatAoEEffect cached = _pool.Dequeue();
                if (cached != null)
                {
                    cached._inPool = false;
                    cached.gameObject.name = objName;
                    cached._timer = 0f;
                    cached._bossRadius = 0f;
                    cached._bossDamage = 0f;
                    cached._bossBurn = false;
                    cached._bossBleed = false;
                    cached._bossHit = false;
                    cached.gameObject.SetActive(true);
                    return cached;
                }
            }

            GameObject prefab = GameDatabase.GetCombatAoEEffectPrefab();
            if (prefab == null) return null;

            GameObject inst = Instantiate(prefab);
            inst.name = objName;
            CombatAoEEffect fx = inst.GetComponent<CombatAoEEffect>();
            if (fx != null && fx._sr == null)
            {
                fx._sr = inst.GetComponent<SpriteRenderer>();
            }
            return fx;
        }

        private void ReturnToPool()
        {
            if (_inPool) return;
            if (_pool.Count >= MaxPoolSize || !Application.isPlaying)
            {
                if (Application.isPlaying) Destroy(gameObject);
                else DestroyImmediate(gameObject);
                return;
            }
            _inPool = true;
            gameObject.SetActive(false);
            _pool.Enqueue(this);
        }

        public static void SpawnMuzzleFlash(Vector2 muzzlePos, Vector2 aimDir, Color tint, float scale = 0.85f)
        {
            CombatAoEEffect fx = Rent("MuzzleFlashVFX");
            if (fx == null) return;
            fx.transform.position = new Vector3(muzzlePos.x, muzzlePos.y, 0f);
            float angle = Mathf.Atan2(aimDir.y, aimDir.x) * Mathf.Rad2Deg;
            fx.transform.rotation = Quaternion.Euler(0f, 0f, angle);

            if (fx._sr != null)
            {
                fx._sr.sprite = ResourceCache.GetSprite("Sprites/fx_muzzle_flash", 48f);
                fx._sr.color = tint;
                fx._sr.sortingOrder = 1750;
            }

            fx._duration = 0.11f;
            fx._startColor = tint;
            fx._startScale = Vector3.one * scale;
            fx._endScale = Vector3.one * (scale * 1.35f);
            fx.transform.localScale = fx._startScale;
        }

        public static void SpawnImpactBurst(Vector2 hitPos, string spritePath, Color tint, float scale = 0.75f)
        {
            CombatAoEEffect fx = Rent("HitImpactVFX");
            if (fx == null) return;
            fx.transform.position = new Vector3(hitPos.x, hitPos.y + 0.25f, 0f);
            fx.transform.rotation = Quaternion.Euler(0f, 0f, UnityEngine.Random.Range(0f, 360f));

            if (fx._sr != null)
            {
                fx._sr.sprite = ResourceCache.GetSprite(spritePath, 48f);
                fx._sr.color = tint;
                fx._sr.sortingOrder = 1720;
            }

            fx._duration = 0.18f;
            fx._startColor = tint;
            fx._startScale = Vector3.one * (scale * 0.65f);
            fx._endScale = Vector3.one * (scale * 1.25f);
            fx.transform.localScale = fx._startScale;
        }

        public static void SpawnSlashArc(Vector2 origin, Vector2 facingDir, float range, float damage, bool isHeavyCleave, float knockbackStrength, string sourceWeaponId = "")
        {
            Vector2 dir = facingDir.sqrMagnitude > 0.001f ? facingDir.normalized : Vector2.right;
            CombatAoEEffect fx = Rent(isHeavyCleave ? "HeavyCleaveSlash" : "LightSwordSlash");
            if (fx != null)
            {
                fx.transform.position = new Vector3(origin.x + dir.x * (range * 0.38f), origin.y + dir.y * (range * 0.38f) + 0.2f, 0f);
                float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
                fx.transform.rotation = Quaternion.Euler(0f, 0f, angle);

                if (fx._sr != null)
                {
                    fx._sr.sprite = ResourceCache.GetSprite(isHeavyCleave ? "Sprites/fx_slash_heavy" : "Sprites/fx_slash_light", 48f);
                    fx._sr.color = Color.white;
                    fx._sr.sortingOrder = 1650;
                }

                fx._duration = isHeavyCleave ? 0.34f : 0.24f;
                fx._startColor = Color.white;
                float baseScale = range * (isHeavyCleave ? 0.95f : 0.85f);
                fx._startScale = Vector3.one * (baseScale * 0.75f);
                fx._endScale = Vector3.one * (baseScale * 1.18f);
                fx.transform.localScale = fx._startScale;
            }

            if (isHeavyCleave && GrindAndGloryManager.Instance != null)
            {
                GrindAndGloryManager.Instance.TriggerCameraShake(0.16f, 0.16f);
            }

            string resolvedWeapon = string.IsNullOrEmpty(sourceWeaponId) ? (isHeavyCleave ? "weapon_08" : "weapon_00") : sourceWeaponId;

            var enemies = EnemyController.ActiveEnemies;
            for (int i = enemies.Count - 1; i >= 0; i--)
            {
                if (i >= enemies.Count) continue;
                EnemyController e = enemies[i];
                if (e == null || e.IsDead) continue;

                Vector2 toEnemy = (Vector2)e.transform.position - origin;
                float dist = toEnemy.magnitude;
                if (dist <= range + 0.55f)
                {
                    float dot = dist > 0.01f ? Vector2.Dot(toEnemy / dist, dir) : 1f;
                    if (dot >= -0.25f || dist <= 1.15f)
                    {
                        if (knockbackStrength > 0f && dist > 0.01f)
                        {
                            e.ApplyKnockback((toEnemy / dist) * knockbackStrength);
                        }
                        e.TakeWeaponDamage(damage, isHeavyCleave, resolvedWeapon);
                    }
                }
            }
        }

        public static void SpawnThunderboltStrike(Vector2 targetPos, float damage, string sourceWeaponId = "thunderbolt")
        {
            CombatAoEEffect fx = Rent("ThunderboltStrike");
            if (fx != null)
            {
                fx.transform.position = new Vector3(targetPos.x, targetPos.y + 1.05f, 0f);
                fx.transform.rotation = Quaternion.identity;
                if (fx._sr != null)
                {
                    fx._sr.sprite = ResourceCache.GetSprite("Sprites/fx_lightning_bolt", 48f);
                    fx._sr.color = Color.white;
                    fx._sr.sortingOrder = 1820;
                }
                fx._duration = 0.36f;
                fx._startColor = Color.white;
                fx._startScale = new Vector3(1.35f, 1.45f, 1f);
                fx._endScale = new Vector3(0.75f, 1.45f, 1f);
                fx.transform.localScale = fx._startScale;
            }

            CombatAoEEffect rfx = Rent("ThunderboltGroundRing");
            if (rfx != null)
            {
                rfx.transform.position = new Vector3(targetPos.x, targetPos.y + 0.1f, 0f);
                rfx.transform.rotation = Quaternion.identity;
                if (rfx._sr != null)
                {
                    rfx._sr.sprite = ResourceCache.GetSprite("Sprites/fx_thunder_ring", 48f);
                    rfx._sr.color = new Color(0.8f, 0.95f, 1f, 1f);
                    rfx._sr.sortingOrder = 1810;
                }
                rfx._duration = 0.36f;
                rfx._startColor = new Color(0.8f, 0.95f, 1f, 1f);
                rfx._startScale = Vector3.one * 0.55f;
                rfx._endScale = Vector3.one * 1.45f;
                rfx.transform.localScale = rfx._startScale;
            }

            if (GrindAndGloryManager.Instance != null)
            {
                GrindAndGloryManager.Instance.TriggerCameraShake(0.13f, 0.14f);
            }

            var enemies = EnemyController.ActiveEnemies;
            for (int i = enemies.Count - 1; i >= 0; i--)
            {
                if (i >= enemies.Count) continue;
                EnemyController e = enemies[i];
                if (e == null || e.IsDead) continue;
                if (Vector2.Distance(targetPos, e.transform.position) <= 1.55f)
                {
                    e.TakeWeaponDamage(damage, true, sourceWeaponId);
                }
            }
        }

        public static void SpawnBossShockwave(Vector2 center, float radius, float monsterStrength, bool appliesBurn = false, bool appliesBleed = false)
        {
            CombatAoEEffect fx = Rent("BossShockwave");
            if (fx != null)
            {
                fx.transform.position = new Vector3(center.x, center.y, 0f);
                fx.transform.rotation = Quaternion.identity;
                if (fx._sr != null)
                {
                    fx._sr.sprite = ResourceCache.GetSprite("Sprites/fx_boss_aoe", 48f);
                    fx._sr.color = Color.white;
                    fx._sr.sortingOrder = -400;
                }

                fx._duration = 0.45f;
                fx._startColor = Color.white;
                fx._startScale = Vector3.one * (radius * 0.4f);
                fx._endScale = Vector3.one * radius;
                fx.transform.localScale = fx._startScale;

                fx._bossRadius = radius;
                fx._bossDamage = monsterStrength;
                fx._bossBurn = appliesBurn;
                fx._bossBleed = appliesBleed;
            }

            if (GrindAndGloryManager.Instance != null)
            {
                GrindAndGloryManager.Instance.TriggerCameraShake(0.28f, 0.28f);
            }
        }

        private void Update()
        {
            if (GrindAndGloryManager.Instance != null && !GrindAndGloryManager.Instance.IsGameplayActive) return;
            _timer += Time.deltaTime;
            if (_bossRadius > 0f && !_bossHit)
            {
                PlayerController player = PlayerController.Instance;
                float waveRadius = _bossRadius * Mathf.Lerp(0.4f, 1f, Mathf.Clamp01(_timer / _duration));
                if (player != null && !player.IsDead && Vector2.Distance(transform.position, player.transform.position) <= waveRadius + 0.3f)
                {
                    _bossHit = true;
                    player.TakeDamageFromMonster(_bossDamage, "Chấn Động Boss", _bossBurn, _bossBleed);
                }
            }
            float t = Mathf.Clamp01(_timer / _duration);
            transform.localScale = Vector3.Lerp(_startScale, _endScale, t);
            if (_sr != null)
            {
                _sr.color = new Color(_startColor.r, _startColor.g, _startColor.b, 1f - t);
            }
            if (_timer >= _duration)
            {
                ReturnToPool();
            }
        }
    }
}
