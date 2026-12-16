using System.Collections.Generic;
using UnityEngine;

namespace GrindAndGlory
{
    /// <summary>
    /// Component gắn trên Prefab VFX_CombatProjectile.prefab (Đạn người chơi, Lốc xoáy 2 lớp & Đạn quái vật).
    /// Toàn bộ SpriteRenderer thân đạn và lớp lõi xoáy VortexInnerCore đều kéo thả sẵn trên Prefab.
    /// </summary>
    public class CombatProjectile : MonoBehaviour
    {
        private const int MaxPoolSize = 120;
        private static readonly Queue<CombatProjectile> _pool = new Queue<CombatProjectile>();
        public static readonly List<CombatProjectile> ActiveProjectiles = new List<CombatProjectile>();

        [Header("Thành phần Kéo thả trên Prefab (VFX_CombatProjectile)")]
        [SerializeField] private SpriteRenderer _sr;
        [SerializeField] private Transform _secondarySwirlLayer;
        [SerializeField] private SpriteRenderer _innerSr;

        public bool IsEnemyProjectile;
        public string SourceWeaponId;
        public Vector2 Velocity;
        public float GravityY;
        public float SpinSpeed;
        public float Damage;
        public float HitRadius = 0.58f;
        public float Lifetime = 2.5f;
        public int PierceCount = 1;
        public float SlowPercent;
        public float SlowDuration;
        public bool AppliesBurnEffect;
        public bool AppliesBleedEffect;
        public bool IsTornadoVortex;
        public float VortexTickTimer;

        private float _age;
        private bool _inPool;
        private readonly HashSet<EnemyController> _hitEnemies = new HashSet<EnemyController>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void ClearPool()
        {
            _pool.Clear();
            ActiveProjectiles.Clear();
        }

        public static void ReturnAllActiveToPool()
        {
            for (int i = ActiveProjectiles.Count - 1; i >= 0; i--)
            {
                if (ActiveProjectiles[i] != null)
                {
                    ActiveProjectiles[i].ReturnToPool();
                }
            }
            ActiveProjectiles.Clear();
        }

        private static CombatProjectile Rent(string objName)
        {
            CombatProjectile proj = null;
            while (_pool.Count > 0)
            {
                CombatProjectile cached = _pool.Dequeue();
                if (cached != null)
                {
                    proj = cached;
                    proj._inPool = false;
                    proj.gameObject.name = objName;
                    proj.gameObject.SetActive(true);
                    break;
                }
            }

            if (proj == null)
            {
                GameObject prefab = GameDatabase.GetCombatProjectilePrefab();
                if (prefab == null) return null;

                GameObject inst = Instantiate(prefab);
                inst.name = objName;
                proj = inst.GetComponent<CombatProjectile>();
                if (proj != null && proj._sr == null)
                {
                    proj._sr = inst.GetComponent<SpriteRenderer>();
                }
            }

            if (proj == null) return null;

            proj._age = 0f;
            proj._hitEnemies.Clear();
            proj.IsEnemyProjectile = false;
            proj.SourceWeaponId = "";
            proj.Velocity = Vector2.zero;
            proj.GravityY = 0f;
            proj.SpinSpeed = 0f;
            proj.Damage = 0f;
            proj.HitRadius = 0.58f;
            proj.Lifetime = 2.5f;
            proj.PierceCount = 1;
            proj.SlowPercent = 0f;
            proj.SlowDuration = 0f;
            proj.AppliesBurnEffect = false;
            proj.AppliesBleedEffect = false;
            proj.IsTornadoVortex = false;
            proj.VortexTickTimer = 0f;
            if (proj._sr != null) proj._sr.color = Color.white;
            if (proj._secondarySwirlLayer != null)
            {
                proj._secondarySwirlLayer.gameObject.SetActive(false);
            }

            ActiveProjectiles.Add(proj);
            return proj;
        }

        public void ReturnToPool()
        {
            if (_inPool) return;
            ActiveProjectiles.Remove(this);
            _hitEnemies.Clear();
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

        private void OnDestroy()
        {
            ActiveProjectiles.Remove(this);
        }

        public static void SpawnPlayerLinearProjectile(
            Vector2 startPos,
            Vector2 dir,
            float speed,
            float damage,
            string spritePath,
            int pierce = 2,
            float slowPct = 0f,
            float spinSpeed = 0f,
            float scale = 1.05f,
            string animFolder = "",
            bool appliesBurn = false,
            string sourceWeaponId = "")
        {
            CombatProjectile proj = Rent("PlayerProjectile");
            if (proj == null) return;
            proj.transform.position = new Vector3(startPos.x, startPos.y, 0f);
            proj.transform.localScale = Vector3.one * scale;
            float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
            proj.transform.rotation = Quaternion.Euler(0f, 0f, angle);

            if (proj._sr != null)
            {
                proj._sr.sprite = ResourceCache.GetSprite(spritePath, 48f);
                proj._sr.color = Color.white;
                proj._sr.sortingOrder = 1520;
            }

            proj.IsEnemyProjectile = false;
            proj.SourceWeaponId = sourceWeaponId;
            proj.Velocity = dir.normalized * speed;
            proj.Damage = damage;
            proj.PierceCount = pierce;
            proj.SlowPercent = slowPct;
            proj.SlowDuration = slowPct > 0f ? 2.6f : 0f;
            proj.AppliesBurnEffect = appliesBurn;
            proj.SpinSpeed = spinSpeed;
            proj.Lifetime = 2.1f;
        }

        public static void SpawnSpinningAxe(Vector2 startPos, Vector2 generalDir, int index, int totalCount, float damage, string sourceWeaponId = "weapon_02_1")
        {
            Vector2 aimDir = generalDir.sqrMagnitude > 0.001f ? generalDir.normalized : Vector2.right;
            float baseAngle = Mathf.Atan2(aimDir.y, aimDir.x) * Mathf.Rad2Deg;
            float spreadAngle = (index - (totalCount - 1) * 0.5f) * 11f;
            float rad = (baseAngle + spreadAngle) * Mathf.Deg2Rad;
            Vector2 bulletDir = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad));

            CombatProjectile proj = Rent("SmgPiercingBullet");
            if (proj == null) return;
            proj.transform.position = new Vector3(startPos.x, startPos.y, 0f);
            proj.transform.localScale = Vector3.one * 1.15f;
            proj.transform.rotation = Quaternion.Euler(0f, 0f, baseAngle + spreadAngle);

            if (proj._sr != null)
            {
                proj._sr.sprite = ResourceCache.GetSprite("Sprites/fx_bullet_smg", 48f);
                proj._sr.color = Color.white;
                proj._sr.sortingOrder = 1550;
            }

            proj.IsEnemyProjectile = false;
            proj.SourceWeaponId = sourceWeaponId;
            proj.Velocity = bulletDir * 12.8f;
            proj.GravityY = 0f;
            proj.SpinSpeed = 0f;
            proj.Damage = damage;
            proj.HitRadius = 0.65f;
            proj.PierceCount = 5;
            proj.Lifetime = 1.8f;
        }

        public static void SpawnHurricaneVortex(Vector2 startPos, Vector2 moveDir, float damage, float radiusScale, string sourceWeaponId = "hurricane")
        {
            CombatProjectile proj = Rent("HurricaneVortex");
            if (proj == null) return;
            proj.transform.position = new Vector3(startPos.x, startPos.y, 0f);
            float finalScale = 1.25f * radiusScale;
            proj.transform.localScale = Vector3.one * finalScale;
            proj.transform.rotation = Quaternion.identity;

            Sprite vortexSp = ResourceCache.GetSprite("Sprites/fx_vortex", 48f);
            if (proj._sr != null)
            {
                proj._sr.sprite = vortexSp;
                proj._sr.color = new Color(0.85f, 1f, 0.98f, 0.95f);
                proj._sr.sortingOrder = 1480;
            }

            if (proj._secondarySwirlLayer != null)
            {
                proj._secondarySwirlLayer.gameObject.SetActive(true);
                proj._secondarySwirlLayer.localRotation = Quaternion.identity;
                if (proj._innerSr != null)
                {
                    proj._innerSr.sprite = vortexSp;
                    proj._innerSr.color = new Color(1f, 1f, 1f, 0.9f);
                    proj._innerSr.sortingOrder = 1481;
                }
            }

            proj.IsEnemyProjectile = false;
            proj.SourceWeaponId = sourceWeaponId;
            proj.Velocity = moveDir.normalized * 3.8f;
            proj.SpinSpeed = 320f;
            proj.Damage = damage;
            proj.HitRadius = 1.55f * radiusScale;
            proj.IsTornadoVortex = true;
            proj.PierceCount = 999;
            proj.Lifetime = 2.7f;
        }

        public static void SpawnEnemyProjectile(Vector2 startPos, Vector2 dir, float monsterStrength, bool appliesBurn = false, bool appliesBleed = false)
        {
            CombatProjectile proj = Rent("EnemyProjectile");
            if (proj == null) return;
            proj.transform.position = new Vector3(startPos.x, startPos.y, 0f);
            proj.transform.localScale = Vector3.one * 0.95f;
            proj.transform.rotation = Quaternion.identity;

            if (proj._sr != null)
            {
                proj._sr.sprite = ResourceCache.GetSprite("Sprites/fx_proj_enemy", 48f);
                proj._sr.color = appliesBurn ? new Color(1f, 0.55f, 0.2f, 1f) : new Color(1f, 0.35f, 0.65f, 1f);
                proj._sr.sortingOrder = 1520;
            }

            proj.IsEnemyProjectile = true;
            proj.SourceWeaponId = "";
            proj.Velocity = dir.normalized * 5.6f;
            proj.SpinSpeed = 240f;
            proj.Damage = monsterStrength;
            proj.AppliesBurnEffect = appliesBurn;
            proj.AppliesBleedEffect = appliesBleed;
            proj.HitRadius = 0.44f;
            proj.Lifetime = 2.8f;
        }

        public static bool SegmentHitsCircle(Vector2 start, Vector2 end, Vector2 center, float radius)
        {
            Vector2 segment = end - start;
            float t = segment.sqrMagnitude > 0.000001f
                ? Mathf.Clamp01(Vector2.Dot(center - start, segment) / segment.sqrMagnitude) : 0f;
            return (center - (start + segment * t)).sqrMagnitude <= radius * radius;
        }

        private void Update()
        {
            if (GrindAndGloryManager.Instance != null && !GrindAndGloryManager.Instance.IsGameplayActive) return;

            float dt = Time.deltaTime;
            _age += dt;
            if (_age >= Lifetime)
            {
                ReturnToPool();
                return;
            }

            if (Mathf.Abs(GravityY) > 0.01f)
            {
                Velocity.y += GravityY * dt;
            }

            Vector2 previousPosition = transform.position;
            transform.position += (Vector3)(Velocity * dt);

            if (Mathf.Abs(SpinSpeed) > 0.01f)
            {
                transform.Rotate(0f, 0f, SpinSpeed * dt);
            }
            if (_secondarySwirlLayer != null && _secondarySwirlLayer.gameObject.activeSelf)
            {
                _secondarySwirlLayer.Rotate(0f, 0f, -SpinSpeed * 1.6f * dt);
            }

            Vector2 pos = transform.position;

            if (IsEnemyProjectile)
            {
                PlayerController player = PlayerController.Instance;
                if (player != null && !player.IsDead)
                {
                    if (SegmentHitsCircle(previousPosition, pos, (Vector2)player.transform.position + Vector2.up * 0.35f, HitRadius + 0.3f))
                    {
                        player.TakeDamageFromMonster(Damage, "Đạn Quái Vật", AppliesBurnEffect, AppliesBleedEffect);
                        ReturnToPool();
                    }
                }
                return;
            }

            if (IsTornadoVortex)
            {
                VortexTickTimer -= dt;
                bool doDamageTick = VortexTickTimer <= 0f;
                if (doDamageTick) VortexTickTimer = 0.35f;

                var enemies = EnemyController.ActiveEnemies;
                for (int i = enemies.Count - 1; i >= 0; i--)
                {
                    if (i >= enemies.Count) continue;
                    EnemyController e = enemies[i];
                    if (e == null || e.IsDead) continue;

                    Vector2 ePos = e.transform.position;
                    float dist = Vector2.Distance(pos, ePos);
                    if (dist <= HitRadius)
                    {
                        Vector2 pull = (pos - ePos).normalized * 2.4f;
                        e.ApplyKnockback(pull * dt * 8.5f);
                        if (doDamageTick)
                        {
                            e.TakeWeaponDamage(Damage * 0.45f, false, SourceWeaponId);
                        }
                    }
                }
                return;
            }

            var activeList = EnemyController.ActiveEnemies;
            for (int i = activeList.Count - 1; i >= 0; i--)
            {
                if (i >= activeList.Count) continue;
                EnemyController e = activeList[i];
                if (e == null || e.IsDead || _hitEnemies.Contains(e)) continue;

                float dist = Vector2.Distance(pos, e.transform.position);
                if (dist <= HitRadius + 0.38f)
                {
                    _hitEnemies.Add(e);
                    if (SlowPercent > 0f)
                    {
                        e.ApplySlow(SlowPercent, SlowDuration);
                        CombatAoEEffect.SpawnImpactBurst(e.transform.position, "Sprites/fx_ice_burst", new Color(0.65f, 0.95f, 1f, 0.95f), 0.7f);
                    }
                    else if (AppliesBurnEffect)
                    {
                        e.ApplyBurn(Damage * 0.18f, 2.5f);
                        CombatAoEEffect.SpawnImpactBurst(e.transform.position, "Sprites/fx_muzzle_flash", new Color(1f, 0.65f, 0.2f, 0.95f), 0.8f);
                    }
                    else
                    {
                        CombatAoEEffect.SpawnImpactBurst(e.transform.position, "Sprites/fx_muzzle_flash", new Color(0.8f, 0.95f, 1f, 0.9f), 0.65f);
                    }

                    e.TakeWeaponDamage(Damage, false, SourceWeaponId);
                    PierceCount--;
                    if (PierceCount <= 0)
                    {
                        ReturnToPool();
                        return;
                    }
                }
            }
        }
    }
}
