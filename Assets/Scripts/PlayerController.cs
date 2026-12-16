using System;
using System.Collections.Generic;
using UnityEngine;

namespace GrindAndGlory
{
    [Serializable]
    public class UpgradeOption
    {
        public bool IsWeapon;
        public string ItemId;
        public string Title;
        public string Subtitle;
        public string Description;
        public string IconPath;
        public int TargetLevel;
        public int CardStyleIndex; // 0 = Pink (Main/Weapon), 1 = Blue (Sub Weapon), 2 = Silver (Passive Skill)
    }

    public enum PlayerAimMode
    {
        MouseCursor = 0,
        AutoTarget = 1,
        MoveDirection = 2
    }

    public class PlayerController : MonoBehaviour
    {
        public static PlayerController Instance { get; private set; }

        public HeroDefinition HeroDef { get; private set; }
        public int CurrentLevel { get; private set; } = 1;
        public int TotalExp { get; private set; } = 0;

        public float MaxHP { get; private set; }
        public float CurrentHP { get; private set; }
        public float BaseAttackStat { get; private set; }
        public float BaseEnduranceStat { get; private set; }
        public float BaseSpeedStat { get; private set; }

        public Vector2 LastMoveDirection { get; private set; } = Vector2.right;
        public bool IsDead { get; private set; }
        public bool GodMode { get; set; }
        public PlayerAimMode AimMode { get; set; } = PlayerAimMode.MouseCursor;
        public bool AutoAimEnabled
        {
            get => AimMode != PlayerAimMode.MoveDirection;
            set => AimMode = value ? PlayerAimMode.MouseCursor : PlayerAimMode.MoveDirection;
        }

        public const int MaxWeaponSlots = 6;

        // Equipped Weapons (Id -> Level 1..5, tối đa 6 vũ khí khớp 6 ô HUD) and Passive Skills (Id -> Level 1..2)
        public readonly Dictionary<string, int> EquippedWeapons = new Dictionary<string, int>();
        public readonly List<string> WeaponOrder = new List<string>();
        public readonly Dictionary<string, int> EquippedPassives = new Dictionary<string, int>();

        private readonly Dictionary<string, float> _weaponCooldownTimers = new Dictionary<string, float>();

        [Header("Cấu hình Kéo thả Nhân vật (Inspector / Prefab)")]
        [SerializeField] private HeroId _presetHeroId = HeroId.Mercy;
        [SerializeField] private HeroDataAsset _heroDataAsset;
        [SerializeField] private SpriteRenderer _spriteRenderer;
        [SerializeField] private SpriteAnimator _animator;
        [SerializeField] private GameObject _auraVisualObj;
        [SerializeField] private Transform _auraInnerObj;
        private GameObject _statusVfxObj;
        private SpriteAnimator _statusVfxAnim;
        [SerializeField] private Transform _worldHpFill;
        [SerializeField] private Transform _worldDashFill;
        [SerializeField] private SpriteRenderer _worldDashFillRenderer;
        private GameObject _worldDashRoot;
        private float _dashReadyVisibleTimer;

        public HeroId PresetHeroId => _heroDataAsset != null && _heroDataAsset.Data != null ? _heroDataAsset.Data.Id : _presetHeroId;
        public void SetInspectorHeroConfig(HeroId id, HeroDataAsset dataAsset, SpriteRenderer sr, SpriteAnimator anim, Transform hpFill)
        {
            _presetHeroId = id;
            _heroDataAsset = dataAsset;
            _spriteRenderer = sr;
            _animator = anim;
            _worldHpFill = hpFill;
        }

        // Held Weapon & Floating Sub-Weapon Mounts (Cầm súng ngắm bắn thay vì ném súng)
        private class MountedWeaponVisual
        {
            public string WeaponId;
            public Transform Pivot;
            public Transform InnerSprite;
            public SpriteRenderer Renderer;
            public Vector3 BaseLocalPos;
            public float RecoilOffset;
        }
        private readonly Dictionary<string, MountedWeaponVisual> _mountedWeapons = new Dictionary<string, MountedWeaponVisual>();
        private Vector2 _currentAimDir = Vector2.right;
        private GameObject _crosshairObj;
        private static Sprite _cachedCrosshairSprite;

        private float _dashActiveTimer;
        private float _dashCooldownTimer;
        private const float DashCooldownMax = 1.85f;
        private Vector2 _dashDirection;
        private float _eggSpeedBuffTimer;
        private float _bossSlowTimer;
        public float BossSlowRemaining => Mathf.Max(0f, _bossSlowTimer);
        private int _hoiPhucKillCounter;
        private float _hurtFlashTimer; private float _contactGraceUntil;

        // Monster Burn / Bleed status timers on Player
        private float _playerBurnTimer;
        private float _playerBleedTimer;
        private float _statusDotTickTimer;

        public float DashCooldownRemaining => Mathf.Max(0f, _dashCooldownTimer);
        public float DashCooldownDuration => DashCooldownMax;
        public float EggSpeedBuffRemaining => Mathf.Max(0f, _eggSpeedBuffTimer);
        public float PlayerBurnRemaining => Mathf.Max(0f, _playerBurnTimer);
        public float PlayerBleedRemaining => Mathf.Max(0f, _playerBleedTimer);

        public static void ClearInstance()
        {
            Instance = null;
        }

        private void Awake()
        {
            Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void InitializeHero(HeroId heroId)
        {
            Instance = this;
            if (!gameObject.activeSelf) gameObject.SetActive(true);
            HeroDef = GameDatabase.GetHero(heroId);
            CurrentLevel = 1;
            TotalExp = 0;
            IsDead = false;
            LastMoveDirection = Vector2.right;
            _bossSlowTimer = 0f;
            _playerBurnTimer = 0f;
            _playerBleedTimer = 0f;
            _eggSpeedBuffTimer = 0f;
            _dashCooldownTimer = 0f;
            _dashActiveTimer = 0f;
            _hoiPhucKillCounter = 0;
            _contactGraceUntil = -1f;

            EquippedWeapons.Clear();
            WeaponOrder.Clear();
            EquippedPassives.Clear();
            _weaponCooldownTimers.Clear();

            // Merchant permanent blessings (đồng bộ từ SaveSystem JSON & PlayerPrefs)
            int bonusHpLv = SaveSystem.GetShopLevel("GG_Shop_HP");
            int bonusAtkLv = SaveSystem.GetShopLevel("GG_Shop_ATK");
            int bonusEndLv = SaveSystem.GetShopLevel("GG_Shop_END");
            int bonusSpdLv = SaveSystem.GetShopLevel("GG_Shop_SPD");

            RecalculateStatsForCurrentLevel(bonusHpLv, bonusAtkLv, bonusEndLv, bonusSpdLv);
            CurrentHP = MaxHP;

            // Equip starting main weapon at Level 1
            EquipOrUpgradeWeapon(HeroDef.StartingWeaponId);

            if (GetComponent<BattleReadability>() == null) gameObject.AddComponent<BattleReadability>();
            // Visual setup (PPU = 58f giúp nhân vật gọn gàng, cân đối với góc nhìn toàn cảnh)
            _spriteRenderer = GetComponent<SpriteRenderer>();
            if (_spriteRenderer == null) _spriteRenderer = gameObject.AddComponent<SpriteRenderer>();
            _spriteRenderer.enabled = true;
            _spriteRenderer.color = Color.white;
            _spriteRenderer.sortingOrder = MapEnvironmentBuilder.GetEntitySortingOrder(transform.position.y, 2);

            _animator = GetComponent<SpriteAnimator>();
            if (_animator == null) _animator = gameObject.AddComponent<SpriteAnimator>();
            _animator.Initialize(HeroDef.AssetFolder, 58f, 10f, false);

            CreateWorldPlayerHud();
            CreateMouseCrosshairVisual();
            RebuildMountedWeaponVisuals();
            UpdateAuraVisual();
        }

        private void CreateMouseCrosshairVisual()
        {
            Transform oldCross = transform.Find("MouseCrosshair");
            if (oldCross != null)
            {
                _crosshairObj = oldCross.gameObject;
                SpriteRenderer existingSr = _crosshairObj.GetComponent<SpriteRenderer>();
                if (existingSr != null && existingSr.sprite == null)
                {
                    existingSr.sprite = GetOrCreateCrosshairSprite();
                }
                return;
            }

            _crosshairObj = new GameObject("MouseCrosshair");
            _crosshairObj.transform.SetParent(transform, false);
            _crosshairObj.transform.localScale = Vector3.one * 0.72f;

            SpriteRenderer sr = _crosshairObj.AddComponent<SpriteRenderer>();
            sr.sprite = GetOrCreateCrosshairSprite();
            sr.color = new Color(1f, 0.92f, 0.35f, 0.92f);
            sr.sortingOrder = 3200;
        }

        private static Sprite GetOrCreateCrosshairSprite()
        {
            if (_cachedCrosshairSprite != null) return _cachedCrosshairSprite;
            const int s = 64;
            Texture2D tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            Color[] cols = new Color[s * s];
            Vector2 center = new Vector2(31.5f, 31.5f);
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    float dx = Mathf.Abs(x - center.x);
                    float dy = Mathf.Abs(y - center.y);
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    Color c = Color.clear;

                    // Outer tactical ring + 4 crosshair ticks + center dot
                    bool onRing = dist >= 18f && dist <= 21.5f;
                    bool onTick = (dx <= 2.0f && dy >= 9f && dy <= 25f) || (dy <= 2.0f && dx >= 9f && dx <= 25f);
                    bool onDot = dist <= 3.2f;
                    bool onOutline = (dist >= 16.5f && dist <= 23.0f) || (dx <= 3.2f && dy >= 8f && dy <= 26f) || (dy <= 3.2f && dx >= 8f && dx <= 26f) || dist <= 4.5f;

                    if (onRing || onTick || onDot)
                    {
                        c = Color.white;
                    }
                    else if (onOutline)
                    {
                        c = new Color(0.05f, 0.06f, 0.1f, 0.85f);
                    }
                    cols[y * s + x] = c;
                }
            }
            tex.SetPixels(cols);
            tex.Apply();
            tex.filterMode = FilterMode.Trilinear;
            _cachedCrosshairSprite = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 64f, 0, SpriteMeshType.FullRect);
            return _cachedCrosshairSprite;
        }

        private void CreateWorldPlayerHud()
        {
            Transform hudRoot = transform.Find("PlayerWorldHP");
            Sprite white = ResourceCache.GetWhiteSprite();

            if (hudRoot == null)
            {
                GameObject root = new GameObject("PlayerWorldHP");
                root.transform.SetParent(transform, false);
                root.transform.localPosition = new Vector3(0f, -0.25f, 0f);
                hudRoot = root.transform;

                GameObject bg = new GameObject("BG");
                bg.transform.SetParent(hudRoot, false);
                bg.transform.localScale = new Vector3(1.1f, 0.13f, 1f);
                SpriteRenderer bgsr = bg.AddComponent<SpriteRenderer>();
                bgsr.sprite = white;
                bgsr.color = new Color(0.08f, 0.08f, 0.1f, 0.9f);
                bgsr.sortingOrder = 2500;

                GameObject fill = new GameObject("Fill");
                fill.transform.SetParent(hudRoot, false);
                fill.transform.localScale = new Vector3(1.06f, 0.09f, 1f);
                SpriteRenderer fsr = fill.AddComponent<SpriteRenderer>();
                fsr.sprite = white;
                fsr.color = new Color(0.2f, 0.95f, 0.35f, 1f);
                fsr.sortingOrder = 2501;
                _worldHpFill = fill.transform;
            }
            else if (_worldHpFill == null)
            {
                _worldHpFill = hudRoot.Find("Fill");
            }

            // Thanh hồi chiêu Lướt (Dash) mảnh màu xanh Cyan ngay dưới thanh máu nhân vật
            Transform existingDash = hudRoot.Find("DashBar");
            if (existingDash == null)
            {
                GameObject dashRoot = new GameObject("DashBar");
                dashRoot.transform.SetParent(hudRoot, false);
                dashRoot.transform.localPosition = new Vector3(0f, -0.105f, 0f);
                _worldDashRoot = dashRoot;

                GameObject dbg = new GameObject("DashBG");
                dbg.transform.SetParent(dashRoot.transform, false);
                dbg.transform.localScale = new Vector3(1.1f, 0.065f, 1f);
                SpriteRenderer dbgsr = dbg.AddComponent<SpriteRenderer>();
                dbgsr.sprite = white;
                dbgsr.color = new Color(0.05f, 0.08f, 0.14f, 0.85f);
                dbgsr.sortingOrder = 2500;

                GameObject dfill = new GameObject("DashFill");
                dfill.transform.SetParent(dashRoot.transform, false);
                dfill.transform.localScale = new Vector3(1.06f, 0.042f, 1f);
                _worldDashFillRenderer = dfill.AddComponent<SpriteRenderer>();
                _worldDashFillRenderer.sprite = white;
                _worldDashFillRenderer.color = new Color(0.25f, 0.92f, 1f, 1f);
                _worldDashFillRenderer.sortingOrder = 2501;
                _worldDashFill = dfill.transform;
            }
            else
            {
                _worldDashRoot = existingDash.gameObject;
                _worldDashFill = existingDash.Find("DashFill");
                if (_worldDashFill != null) _worldDashFillRenderer = _worldDashFill.GetComponent<SpriteRenderer>();
            }
            UpdateWorldDashBar(0f);
        }

        private void RecalculateStatsForCurrentLevel(int shopHp = -1, int shopAtk = -1, int shopEnd = -1, int shopSpd = -1)
        {
            if (shopHp < 0) shopHp = SaveSystem.GetShopLevel("GG_Shop_HP");
            if (shopAtk < 0) shopAtk = SaveSystem.GetShopLevel("GG_Shop_ATK");
            if (shopEnd < 0) shopEnd = SaveSystem.GetShopLevel("GG_Shop_END");
            if (shopSpd < 0) shopSpd = SaveSystem.GetShopLevel("GG_Shop_SPD");

            int lvlOffset = Mathf.Max(0, CurrentLevel - 1);
            float prevMax = MaxHP;

            MaxHP = HeroDef.BaseHP + HeroDef.HPPerLevel * lvlOffset + shopHp * 20f;
            BaseAttackStat = HeroDef.BaseAttack + HeroDef.AttackPerLevel * lvlOffset + shopAtk * 2f;
            BaseEnduranceStat = HeroDef.BaseEndurance + HeroDef.EndurancePerLevel * lvlOffset + shopEnd * 2f;
            BaseSpeedStat = HeroDef.BaseSpeed + HeroDef.SpeedPerLevel * lvlOffset + shopSpd * 0.15f;

            if (prevMax > 0f && CurrentHP > 0f)
            {
                CurrentHP = Mathf.Min(MaxHP, CurrentHP + (MaxHP - prevMax));
            }
            UpdateWorldHpBar();
        }

        public float GetEffectiveEndurance()
        {
            int giapLv = GetPassiveLevel("giap_cung");
            float bonus = giapLv == 1 ? 5f : (giapLv >= 2 ? 10f : 0f);
            return BaseEnduranceStat + bonus;
        }

        public float GetEffectiveMoveSpeed()
        {
            int thanTocLv = GetPassiveLevel("than_toc");
            float mult = thanTocLv == 1 ? 1.10f : (thanTocLv >= 2 ? 1.20f : 1.0f);
            if (_eggSpeedBuffTimer > 0f) mult *= 1.25f;
            if (_bossSlowTimer > 0f && _dashActiveTimer <= 0f) mult *= 0.75f;
            if (_dashActiveTimer > 0f) mult *= 2.35f;
            return BaseSpeedStat * mult;
        }

        public float GetAttackSpeedMultiplier()
        {
            int thanTocLv = GetPassiveLevel("than_toc");
            float mult = thanTocLv == 1 ? 1.10f : (thanTocLv >= 2 ? 1.20f : 1.0f);
            float spdBonus = 1.0f + Mathf.Max(0f, BaseSpeedStat - 4.0f) * 0.08f;
            return mult * spdBonus;
        }

        public float GetPickupMagnetRadius()
        {
            int magnetLv = GetPassiveLevel("tu_truong");
            float mult = magnetLv == 1 ? 1.30f : (magnetLv >= 2 ? 1.60f : 1.0f);
            return 2.4f * mult;
        }

        public int GetPassiveLevel(string skillId)
        {
            return EquippedPassives.TryGetValue(skillId, out int lv) ? lv : 0;
        }

        public int GetWeaponLevel(string weaponId)
        {
            return EquippedWeapons.TryGetValue(weaponId, out int lv) ? lv : 0;
        }

        public float GetComputedWeaponDamage(string weaponId)
        {
            if (!GameDatabase.Weapons.TryGetValue(weaponId, out WeaponDefinition wDef)) return 0f;
            int wLv = Mathf.Max(1, GetWeaponLevel(weaponId));
            int cuongLucLv = GetPassiveLevel("cuong_luc");
            return GameDatabase.CalculateWeaponDamage(wDef.BaseDamage, BaseAttackStat, wLv, cuongLucLv);
        }

        public float GetComputedWeaponCooldown(string weaponId)
        {
            if (!GameDatabase.Weapons.TryGetValue(weaponId, out WeaponDefinition wDef)) return 1f;
            int wLv = Mathf.Max(1, GetWeaponLevel(weaponId));
            float baseCd = Mathf.Max(0.25f, wDef.BaseCooldown - (wLv - 1) * wDef.CooldownReductionPerLevel);
            return baseCd / Mathf.Max(0.5f, GetAttackSpeedMultiplier());
        }

        public void EquipOrUpgradeWeapon(string weaponId)
        {
            if (!GameDatabase.Weapons.ContainsKey(weaponId)) return;
            if (EquippedWeapons.TryGetValue(weaponId, out int curLv))
            {
                EquippedWeapons[weaponId] = Mathf.Min(5, curLv + 1);
            }
            else
            {
                if (WeaponOrder.Count >= MaxWeaponSlots) return;
                EquippedWeapons[weaponId] = 1;
                WeaponOrder.Add(weaponId);
                _weaponCooldownTimers[weaponId] = 0.15f;
            }
            RebuildMountedWeaponVisuals();
            UpdateAuraVisual();
        }

        private static bool IsHoldableWeapon(string weaponId)
        {
            return weaponId == "weapon_00" ||
                   weaponId == "weapon_04" ||
                   weaponId == "weapon_06_1" ||
                   weaponId == "weapon_02_1" ||
                   weaponId == "weapon_05_4" ||
                   weaponId == "weapon_08";
        }

        private void RebuildMountedWeaponVisuals()
        {
            Transform oldContainer = transform.Find("MountedWeaponsRoot");
            if (oldContainer != null)
            {
                if (Application.isPlaying)
                {
                    oldContainer.name = "_DestroyingMountedWeapons";
                    Destroy(oldContainer.gameObject);
                }
                else
                {
                    DestroyImmediate(oldContainer.gameObject);
                }
            }
            _mountedWeapons.Clear();

            GameObject root = new GameObject("MountedWeaponsRoot");
            root.transform.SetParent(transform, false);
            root.transform.localPosition = Vector3.zero;

            // Slot 0 = Held in hand; Slots 1..3 = Floating tactical mounts around shoulders/back
            Vector3[] mountOffsets = new Vector3[]
            {
                new Vector3(0.22f, 0.25f, 0f),  // Primary held in character's hand
                new Vector3(-0.34f, 0.48f, 0f), // Left shoulder tactical gun mount
                new Vector3(0.34f, 0.50f, 0f),  // Right shoulder tactical gun mount
                new Vector3(0.0f, 0.68f, 0f)    // Top floating weapon mount
            };

            int mountIdx = 0;
            for (int i = 0; i < WeaponOrder.Count; i++)
            {
                string wId = WeaponOrder[i];
                if (!IsHoldableWeapon(wId)) continue;
                if (!GameDatabase.Weapons.TryGetValue(wId, out WeaponDefinition wDef)) continue;

                Vector3 baseOffset = mountOffsets[Mathf.Min(mountIdx, mountOffsets.Length - 1)];
                GameObject pivotObj = new GameObject($"HeldWeapon_{wId}");
                pivotObj.transform.SetParent(root.transform, false);
                pivotObj.transform.localPosition = baseOffset;

                GameObject innerObj = new GameObject("Sprite");
                innerObj.transform.SetParent(pivotObj.transform, false);
                innerObj.transform.localPosition = new Vector3(0.10f, 0f, 0f);

                SpriteRenderer sr = innerObj.AddComponent<SpriteRenderer>();
                sr.sprite = ResourceCache.GetSprite(wDef.IconSprite, 56f);
                sr.sortingOrder = MapEnvironmentBuilder.GetEntitySortingOrder(transform.position.y, 6 + mountIdx);

                // Normalize sprite orientation so barrel points along +X (0 degrees) in Pivot space:
                // weapon_00 and weapon_04 are drawn tilted at 145 deg (pointing up-left), while weapon_02_1, weapon_05_4, weapon_08 point right (0 deg)
                if (wId == "weapon_00" || wId == "weapon_04")
                {
                    sr.flipX = true;
                    innerObj.transform.localRotation = Quaternion.Euler(0f, 0f, -35f);
                    innerObj.transform.localScale = Vector3.one * 0.95f;
                }
                else if (wId == "weapon_06_1")
                {
                    sr.flipX = false;
                    innerObj.transform.localRotation = Quaternion.identity;
                    innerObj.transform.localScale = Vector3.one * 0.88f;
                }
                else
                {
                    sr.flipX = false;
                    innerObj.transform.localRotation = Quaternion.identity;
                    innerObj.transform.localScale = Vector3.one * 0.95f;
                }

                _mountedWeapons[wId] = new MountedWeaponVisual
                {
                    WeaponId = wId,
                    Pivot = pivotObj.transform,
                    InnerSprite = innerObj.transform,
                    Renderer = sr,
                    BaseLocalPos = baseOffset,
                    RecoilOffset = 0f
                };
                mountIdx++;
            }
        }

        private Vector2 TriggerWeaponFireVisual(string weaponId, Vector2 aimDir, Color flashColor)
        {
            Vector2 normAim = aimDir.sqrMagnitude > 0.001f ? aimDir.normalized : Vector2.right;
            _currentAimDir = normAim;

            if (_mountedWeapons.TryGetValue(weaponId, out MountedWeaponVisual m) && m.Pivot != null)
            {
                m.RecoilOffset = 0.16f;
                float angle = Mathf.Atan2(normAim.y, normAim.x) * Mathf.Rad2Deg;
                m.Pivot.localRotation = Quaternion.Euler(0f, 0f, angle);
                bool facingLeft = Mathf.Abs(angle) > 90f;
                m.Pivot.localScale = new Vector3(1f, facingLeft ? -1f : 1f, 1f);

                Vector2 muzzleWorldPos = (Vector2)m.Pivot.position + normAim * 0.42f;
                CombatAoEEffect.SpawnMuzzleFlash(muzzleWorldPos, normAim, flashColor, 0.85f);
                return muzzleWorldPos;
            }

            Vector2 fallbackMuzzle = (Vector2)transform.position + new Vector2(0f, 0.35f) + normAim * 0.45f;
            CombatAoEEffect.SpawnMuzzleFlash(fallbackMuzzle, normAim, flashColor, 0.80f);
            return fallbackMuzzle;
        }

        private void UpdateMountedWeaponsAimAndSorting(float dt)
        {
            Vector2 targetDir = GetSmartTargetDirection(9.5f, false);
            if (targetDir.sqrMagnitude > 0.001f)
            {
                float turnSpeed = AimMode == PlayerAimMode.MouseCursor ? 24f : 16f;
                _currentAimDir = Vector2.Lerp(_currentAimDir, targetDir.normalized, dt * turnSpeed).normalized;
            }

            // Update Mouse Crosshair position and visibility
            if (_crosshairObj != null)
            {
                bool showCrosshair = AimMode == PlayerAimMode.MouseCursor && InputHelper.TryGetMouseWorldPosition(out Vector2 mousePos);
                if (_crosshairObj.activeSelf != showCrosshair) _crosshairObj.SetActive(showCrosshair);
                if (showCrosshair && InputHelper.TryGetMouseWorldPosition(out Vector2 mp))
                {
                    _crosshairObj.transform.position = new Vector3(mp.x, mp.y, 0f);
                    _crosshairObj.transform.Rotate(0f, 0f, -65f * dt);
                }
            }

            float aimAngle = Mathf.Atan2(_currentAimDir.y, _currentAimDir.x) * Mathf.Rad2Deg;
            bool aimLeft = Mathf.Abs(aimAngle) > 90f;
            if (AimMode == PlayerAimMode.MouseCursor && _spriteRenderer != null && Mathf.Abs(_currentAimDir.x) > 0.05f)
            {
                _spriteRenderer.flipX = _currentAimDir.x > 0f;
            }
            int baseSort = MapEnvironmentBuilder.GetEntitySortingOrder(transform.position.y, 2);

            int idx = 0;
            foreach (var kv in _mountedWeapons)
            {
                MountedWeaponVisual m = kv.Value;
                if (m == null || m.Pivot == null) continue;

                if (m.RecoilOffset > 0f)
                {
                    m.RecoilOffset = Mathf.Max(0f, m.RecoilOffset - dt * 1.1f);
                }

                Vector3 basePos = m.BaseLocalPos;
                if (idx == 0)
                {
                    // Primary weapon held in front hand tracks left/right aim side
                    basePos.x = aimLeft ? -Mathf.Abs(m.BaseLocalPos.x) : Mathf.Abs(m.BaseLocalPos.x);
                }
                else
                {
                    // Gentle floating bob for shoulder/tactical sub-weapons
                    basePos.y += Mathf.Sin(Time.time * 4.5f + idx * 1.5f) * 0.05f;
                }

                Vector3 recoilVec = -(Vector3)(_currentAimDir * m.RecoilOffset);
                m.Pivot.localPosition = basePos + recoilVec;

                if (m.WeaponId == "weapon_06_1")
                {
                    // Spellbook stays upright and bobs gently
                    m.Pivot.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(Time.time * 5f) * 8f);
                    m.Pivot.localScale = Vector3.one;
                }
                else
                {
                    m.Pivot.localRotation = Quaternion.Euler(0f, 0f, aimAngle);
                    m.Pivot.localScale = new Vector3(1f, aimLeft ? -1f : 1f, 1f);
                }

                if (m.Renderer != null)
                {
                    m.Renderer.sortingOrder = baseSort + 4 + idx;
                }
                idx++;
            }
        }

        public void EquipOrUpgradePassive(string passiveId)
        {
            if (!GameDatabase.PassiveSkills.ContainsKey(passiveId)) return;
            if (EquippedPassives.TryGetValue(passiveId, out int curLv))
            {
                EquippedPassives[passiveId] = Mathf.Min(2, curLv + 1);
            }
            else
            {
                EquippedPassives[passiveId] = 1;
            }
        }

        private void UpdateAuraVisual()
        {
            int auraLv = GetWeaponLevel("awaken_aura");
            if (auraLv <= 0)
            {
                if (_auraVisualObj != null) _auraVisualObj.SetActive(false);
                return;
            }

            if (_auraVisualObj == null)
            {
                _auraVisualObj = new GameObject("AwakenAuraRing");
                _auraVisualObj.transform.SetParent(transform, false);
                _auraVisualObj.transform.localPosition = new Vector3(0f, 0.1f, 0f);
                SpriteRenderer sr = _auraVisualObj.AddComponent<SpriteRenderer>();
                sr.sprite = ResourceCache.GetSprite("Sprites/fx_aura_ring", 48f);
                sr.color = new Color(1f, 0.94f, 0.55f, 0.92f);
                sr.sortingOrder = -500; // Always above ground (-10000), always below entities (300..700)

                GameObject inner = new GameObject("AuraInnerRune");
                inner.transform.SetParent(_auraVisualObj.transform, false);
                inner.transform.localScale = Vector3.one * 0.72f;
                SpriteRenderer isr = inner.AddComponent<SpriteRenderer>();
                isr.sprite = ResourceCache.GetSprite("Sprites/fx_aura_ring", 48f);
                isr.color = new Color(0.55f, 0.98f, 1f, 0.85f);
                isr.sortingOrder = -499;
                _auraInnerObj = inner.transform;
            }
            _auraVisualObj.SetActive(true);
            float radiusMult = 1.0f + (auraLv - 1) * 0.12f;
            _auraVisualObj.transform.localScale = Vector3.one * (1.65f * radiusMult);
        }

        public void ApplyMonsterStatusEffect(bool burn, bool bleed)
        {
            if (IsDead || GodMode || _dashActiveTimer > 0f || Time.time < _contactGraceUntil) return;

            if (burn)
            {
                _playerBurnTimer = Mathf.Max(_playerBurnTimer, 3.0f);
                FloatingTextPopup.Spawn(transform.position + Vector3.up * 0.35f, "BỎNG LỬA!", new Color(1f, 0.55f, 0.15f), 0.13f);
            }
            if (bleed)
            {
                _playerBleedTimer = Mathf.Max(_playerBleedTimer, 3.0f);
                FloatingTextPopup.Spawn(transform.position + Vector3.up * 0.35f, "CHẢY MÁU!", new Color(0.95f, 0.2f, 0.3f), 0.13f);
            }
            if (_statusDotTickTimer <= 0f) _statusDotTickTimer = 1.0f;
            RefreshPlayerStatusVfx();
        }

                public void ApplyBossSlow(float duration)
        {
            if (IsDead || GodMode || _dashActiveTimer > 0f || Time.time < _contactGraceUntil) return;
            _bossSlowTimer = Mathf.Max(_bossSlowTimer, duration);
            FloatingTextPopup.Spawn(transform.position + Vector3.up, "CHẬM CHÂN", new Color(0.5f, 0.85f, 1f), 0.13f);
        }

        public void CleanseStatusEffects()
        {
            _bossSlowTimer = 0f;
            _playerBurnTimer = 0f;
            _playerBleedTimer = 0f;
            RefreshPlayerStatusVfx();
        }

        private void MitigateStatusEffectsOnDash()
        {
            _bossSlowTimer = 0f;
            _playerBurnTimer *= 0.5f;
            _playerBleedTimer *= 0.5f;
            if (_playerBurnTimer < 0.25f) _playerBurnTimer = 0f;
            if (_playerBleedTimer < 0.25f) _playerBleedTimer = 0f;
            RefreshPlayerStatusVfx();
        }

        public void NotifyEnemyKilled()
        {
            if (IsDead) return;
            int hoiPhucLv = GetPassiveLevel("hoi_phuc");
            if (hoiPhucLv <= 0) return;

            _hoiPhucKillCounter++;
            if (_hoiPhucKillCounter >= 12)
            {
                _hoiPhucKillCounter = 0;
                if (CurrentHP < MaxHP)
                {
                    float pct = hoiPhucLv == 1 ? 0.04f : 0.08f;
                    Heal(MaxHP * pct, true);
                }
            }
        }

        private void RefreshPlayerStatusVfx()
        {
            bool active = _playerBurnTimer > 0f || _playerBleedTimer > 0f;
            if (!active)
            {
                if (_statusVfxObj != null) _statusVfxObj.SetActive(false);
                return;
            }

            if (_statusVfxObj == null)
            {
                _statusVfxObj = new GameObject("PlayerStatusVFX");
                _statusVfxObj.transform.SetParent(transform, false);
                _statusVfxObj.transform.localPosition = new Vector3(0f, 0.45f, 0f);
                _statusVfxObj.transform.localScale = Vector3.one * 0.75f;
                SpriteRenderer sr = _statusVfxObj.AddComponent<SpriteRenderer>();
                sr.sortingOrder = 2600;
                _statusVfxAnim = _statusVfxObj.AddComponent<SpriteAnimator>();
            }

            _statusVfxObj.SetActive(true);
            string folder = _playerBurnTimer >= _playerBleedTimer ? "burn" : "bleeding";
            _statusVfxAnim.Initialize(folder, 64f, 12f, false, true, "attack");
        }

        private void Update()
        {
            if (IsDead) return;
            if (GrindAndGloryManager.Instance == null || !GrindAndGloryManager.Instance.IsGameplayActive) return;

            float dt = Time.deltaTime;
            _bossSlowTimer = Mathf.Max(0f, _bossSlowTimer - dt);

            if (_dashCooldownTimer > 0f) _dashCooldownTimer = Mathf.Max(0f, _dashCooldownTimer - dt);
            if (_dashActiveTimer > 0f) _dashActiveTimer = Mathf.Max(0f, _dashActiveTimer - dt);
            UpdateWorldDashBar(dt);
            if (_eggSpeedBuffTimer > 0f) _eggSpeedBuffTimer -= dt;
            if (_hurtFlashTimer > 0f)
            {
                _hurtFlashTimer -= dt;
                if (_hurtFlashTimer <= 0f && _spriteRenderer != null)
                {
                    _spriteRenderer.color = Color.white;
                }
            }

            // Status Effect DoT on Player (Burn / Bleed — có thể rút máu tới 0 HP)
            if (_playerBurnTimer > 0f || _playerBleedTimer > 0f)
            {
                bool hadBurn = _playerBurnTimer > 0f;
                bool hadBleed = _playerBleedTimer > 0f;
                if (_playerBurnTimer > 0f) _playerBurnTimer -= dt;
                if (_playerBleedTimer > 0f) _playerBleedTimer -= dt;
                _statusDotTickTimer -= dt;
                if (_statusDotTickTimer <= 0f)
                {
                    _statusDotTickTimer = 1.0f;
                    if (!GodMode && CurrentHP > 0f)
                    {
                        float tickPerEffect = Mathf.Max(4f, MaxHP * 0.04f);
                        float dotDmg = (hadBurn ? tickPerEffect : 0f) + (hadBleed ? tickPerEffect : 0f);
                        CurrentHP = Mathf.Max(0f, CurrentHP - dotDmg);
                        UpdateWorldHpBar();
                        FloatingTextPopup.Spawn(transform.position, $"-{Mathf.RoundToInt(dotDmg)}", new Color(1f, 0.5f, 0.2f), 0.12f);
                        if (CurrentHP <= 0f)
                        {
                            IsDead = true;
                            CleanseStatusEffects();
                            if (_animator != null) _animator.Play("die", false, true);
                            if (GrindAndGloryManager.Instance != null)
                            {
                                GrindAndGloryManager.Instance.OnPlayerDefeated();
                            }
                            return;
                        }
                    }
                }
                if (_playerBurnTimer <= 0f && _playerBleedTimer <= 0f)
                {
                    RefreshPlayerStatusVfx();
                }
            }

            // Toggle Aim Mode with [T]: MouseCursor -> AutoTarget -> MoveDirection
            if (InputHelper.IsAutoAimTogglePressedThisFrame())
            {
                if (AimMode == PlayerAimMode.MouseCursor) AimMode = PlayerAimMode.AutoTarget;
                else if (AimMode == PlayerAimMode.AutoTarget) AimMode = PlayerAimMode.MoveDirection;
                else AimMode = PlayerAimMode.MouseCursor;

                string modeTxt = AimMode == PlayerAimMode.MouseCursor
                    ? "NGẮM BẮN THEO CON TRỎ CHUỘT"
                    : (AimMode == PlayerAimMode.AutoTarget ? "TỰ ĐỘNG KHÓA QUÁI GẦN NHẤT" : "BẮN THEO HƯỚNG DI CHUYỂN");
                FloatingTextPopup.Spawn(transform.position + Vector3.up * 0.5f, modeTxt, new Color(0.6f, 1f, 0.7f), 0.13f);
            }

            // 1. Movement & Dash Input (W/A/S/D or Arrows, LeftShift/Space to Dash)
            Vector2 moveInput = InputHelper.GetMoveVector();
            if (moveInput.sqrMagnitude > 0.01f)
            {
                LastMoveDirection = moveInput.normalized;
            }

            if (InputHelper.IsDashPressedThisFrame() && _dashCooldownTimer <= 0f)
            {
                _dashActiveTimer = 0.25f;
                _dashCooldownTimer = DashCooldownMax;
                _dashDirection = LastMoveDirection;
                MitigateStatusEffectsOnDash();
                if (_animator != null) _animator.PlayOneShot("dash", "run");
                if (AudioManager.Instance != null) AudioManager.Instance.PlaySfx("sfx_dash", 0.65f);
                FloatingTextPopup.Spawn(transform.position, "LƯỚT NÉ!", new Color(0.55f, 0.95f, 1f), 0.12f);
            }

            Vector2 activeMoveDir = _dashActiveTimer > 0f ? _dashDirection : moveInput;
            if (activeMoveDir.sqrMagnitude > 0.001f)
            {
                float moveSpeed = GetEffectiveMoveSpeed();
                Vector2 desiredPos = (Vector2)transform.position + activeMoveDir * (moveSpeed * dt);
                if (MapEnvironmentBuilder.Instance != null)
                {
                    desiredPos = MapEnvironmentBuilder.Instance.ClampAndResolveMovement(desiredPos, 0.40f);
                }
                transform.position = new Vector3(desiredPos.x, desiredPos.y, 0f);

                if (_spriteRenderer != null)
                {
                    if (Mathf.Abs(LastMoveDirection.x) > 0.05f)
                    {
                        _spriteRenderer.flipX = LastMoveDirection.x > 0f;
                    }
                    _spriteRenderer.sortingOrder = MapEnvironmentBuilder.GetEntitySortingOrder(desiredPos.y, 2);
                }

                if (_animator != null && _dashActiveTimer <= 0f)
                {
                    _animator.Play("run", true, false);
                }
            }
            else
            {
                if (_spriteRenderer != null)
                {
                    _spriteRenderer.sortingOrder = MapEnvironmentBuilder.GetEntitySortingOrder(transform.position.y, 2);
                }
                if (_animator != null && _dashActiveTimer <= 0f)
                {
                    _animator.Play("idle", true, false);
                }
            }

            // Update Held Weapons & Floating Sub-Weapon Mounts Aiming
            UpdateMountedWeaponsAimAndSorting(dt);

            // 2. Rotate Aura visual
            if (_auraVisualObj != null && _auraVisualObj.activeSelf)
            {
                _auraVisualObj.transform.Rotate(0f, 0f, 90f * dt);
                if (_auraInnerObj != null) _auraInnerObj.Rotate(0f, 0f, -150f * dt);
            }

            // 4. Auto-Attack Cycle for all Equipped Weapons
            UpdateAutoAttackWeapons(dt);
        }

        private void UpdateAutoAttackWeapons(float dt)
        {
            float atkSpeedMult = GetAttackSpeedMultiplier();
            int cuongLucLv = GetPassiveLevel("cuong_luc");

            for (int i = 0; i < WeaponOrder.Count; i++)
            {
                string wId = WeaponOrder[i];
                if (!EquippedWeapons.TryGetValue(wId, out int wLv) || wLv <= 0) continue;
                if (!GameDatabase.Weapons.TryGetValue(wId, out WeaponDefinition wDef)) continue;

                if (!_weaponCooldownTimers.TryGetValue(wId, out float timer)) timer = 0f;
                timer -= dt * atkSpeedMult;

                if (timer <= 0f)
                {
                    float cd = Mathf.Max(0.25f, wDef.BaseCooldown - (wLv - 1) * wDef.CooldownReductionPerLevel);
                    _weaponCooldownTimers[wId] = cd;
                    FireWeapon(wDef, wLv, cuongLucLv);
                }
                else
                {
                    _weaponCooldownTimers[wId] = timer;
                }
            }
        }

        private Vector2 GetSmartTargetDirection(float maxRange, bool isMeleeCleave)
        {
            Vector2 moveDir = LastMoveDirection.sqrMagnitude > 0.01f ? LastMoveDirection.normalized : Vector2.right;
            if (AimMode == PlayerAimMode.MoveDirection) return moveDir;

            Vector2 origin = transform.position;
            if (AimMode == PlayerAimMode.MouseCursor && InputHelper.TryGetMouseWorldPosition(out Vector2 mouseWorldPos))
            {
                Vector2 toMouse = mouseWorldPos - origin;
                if (toMouse.sqrMagnitude > 0.001f)
                {
                    return toMouse.normalized;
                }
            }

            EnemyController bestTarget = null;
            float bestScore = float.MaxValue;

            var enemies = EnemyController.ActiveEnemies;
            for (int i = 0; i < enemies.Count; i++)
            {
                EnemyController e = enemies[i];
                if (e == null || e.IsDead) continue;

                Vector2 toE = (Vector2)e.transform.position - origin;
                float dist = toE.magnitude;
                if (dist > maxRange || dist < 0.001f) continue;

                // If melee cleave and there are enemies roughly in front of moveDir, prefer moveDir unless nothing is in front
                float score = dist;
                if (e.Definition.Category != MonsterCategory.Regular && dist <= maxRange * 0.85f)
                {
                    score *= 0.7f; // Prioritize Bosses in range
                }
                if (isMeleeCleave && Vector2.Dot(toE / dist, moveDir) > 0.25f)
                {
                    score *= 0.65f; // Favor enemies in front of movement for melee
                }

                if (score < bestScore)
                {
                    bestScore = score;
                    bestTarget = e;
                }
            }

            if (bestTarget != null)
            {
                Vector2 diff = (Vector2)bestTarget.transform.position - origin;
                if (diff.sqrMagnitude > 0.001f) return diff.normalized;
            }
            return moveDir;
        }

        private void FireWeapon(WeaponDefinition wDef, int wLv, int cuongLucLv)
        {
            // Công thức từ Phần 3.1 (đã cân bằng):
            // Sát thương = (Base Vũ khí + Strength/Magic * 0.80) * (1 + 0.14 * (Cấp độ Vũ khí - 1)) * Hệ số Cường Lực
            float totalDmg = GameDatabase.CalculateWeaponDamage(wDef.BaseDamage, BaseAttackStat, wLv, cuongLucLv);

            Vector2 origin = transform.position;
            Vector2 moveDir = LastMoveDirection.sqrMagnitude > 0.01f ? LastMoveDirection.normalized : Vector2.right;

            switch (wDef.Id)
            {
                case "weapon_00": // Kiếm / Súng Năng Lượng Ánh Sáng (Mercy)
                {
                    float range = 2.45f * (1f + (wLv - 1) * wDef.RangeOrRadiusBonusPerLevel);
                    Vector2 slashDir = GetSmartTargetDirection(range + 2.5f, true);
                    Vector2 muzzlePos = TriggerWeaponFireVisual("weapon_00", slashDir, new Color(1f, 0.92f, 0.45f, 1f));
                    CombatAoEEffect.SpawnSlashArc(origin, slashDir, range, totalDmg, false, 1.8f, "weapon_00");
                    CombatProjectile.SpawnPlayerLinearProjectile(muzzlePos, slashDir, 13.0f, totalDmg * 0.35f, "Sprites/fx_bullet_gold", 1, 0f, 0f, 1.10f, "", false, "weapon_00");
                    if (_animator != null) _animator.PlayOneShot("attack", "idle");
                    if (AudioManager.Instance != null) AudioManager.Instance.PlaySfx("sfx_slash", 0.55f);
                    break;
                }
                case "weapon_04": // Trượng / Súng Nguyên Tố Lửa (Inirius - Fire/Burn)
                {
                    int count = wLv >= 5 ? 3 : (wLv >= 3 ? 2 : 1);
                    Vector2 aimDir = GetSmartTargetDirection(9.5f, false);
                    Vector2 muzzlePos = TriggerWeaponFireVisual("weapon_04", aimDir, new Color(1f, 0.65f, 0.2f, 1f));
                    float baseAng = Mathf.Atan2(aimDir.y, aimDir.x) * Mathf.Rad2Deg;
                    for (int k = 0; k < count; k++)
                    {
                        float offset = (k - (count - 1) * 0.5f) * 12f;
                        float rad = (baseAng + offset) * Mathf.Deg2Rad;
                        Vector2 fireDir = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad));
                        CombatProjectile.SpawnPlayerLinearProjectile(muzzlePos, fireDir, 10.2f, totalDmg, "Sprites/fx_proj_fire", 2, 0f, 0f, 1.15f, "", true, "weapon_04");
                    }
                    if (_animator != null) _animator.PlayOneShot("attack", "idle");
                    if (AudioManager.Instance != null) AudioManager.Instance.PlaySfx("sfx_fireball", 0.55f);
                    break;
                }
                case "weapon_06_1": // Sách Phép Cổ Đại (Eni - Freezing)
                {
                    float slowPct = Mathf.Min(0.50f, wDef.SlowPercentBase + (wLv - 1) * wDef.SlowPercentPerLevel);
                    int rays = wLv >= 4 ? 2 : 1;
                    Vector2 aimDir = GetSmartTargetDirection(9.5f, false);
                    Vector2 muzzlePos = TriggerWeaponFireVisual("weapon_06_1", aimDir, new Color(0.55f, 0.95f, 1f, 1f));
                    float baseAng = Mathf.Atan2(aimDir.y, aimDir.x) * Mathf.Rad2Deg;
                    for (int k = 0; k < rays; k++)
                    {
                        float offset = (k - (rays - 1) * 0.5f) * 14f;
                        float rad = (baseAng + offset) * Mathf.Deg2Rad;
                        Vector2 iceDir = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad));
                        CombatProjectile.SpawnPlayerLinearProjectile(muzzlePos, iceDir, 10.8f, totalDmg, "Sprites/fx_proj_ice", 3, slowPct, 0f, 1.15f, "", false, "weapon_06_1");
                    }
                    if (_animator != null) _animator.PlayOneShot("attack", "idle");
                    if (AudioManager.Instance != null) AudioManager.Instance.PlaySfx("sfx_ice", 0.55f);
                    break;
                }
                case "weapon_02_1": // Súng Tiểu Liên Xuyên Phá / Rìu Chiến
                {
                    int bulletCount = wLv >= 5 ? 3 : (wLv >= 3 ? 2 : 1);
                    Vector2 aimDir = GetSmartTargetDirection(9.0f, false);
                    Vector2 muzzlePos = TriggerWeaponFireVisual("weapon_02_1", aimDir, new Color(0.45f, 0.9f, 1f, 1f));
                    for (int k = 0; k < bulletCount; k++)
                    {
                        CombatProjectile.SpawnSpinningAxe(muzzlePos, aimDir, k, bulletCount, totalDmg, "weapon_02_1");
                    }
                    if (AudioManager.Instance != null) AudioManager.Instance.PlaySfx("sfx_slash", 0.45f);
                    break;
                }
                case "weapon_05_4": // Súng Laser Tốc Độ Cao / Phi Tiêu
                {
                    int laserCount = wLv >= 4 ? 3 : (wLv >= 2 ? 2 : 1);
                    Vector2 aimDir = GetSmartTargetDirection(10.5f, false);
                    Vector2 muzzlePos = TriggerWeaponFireVisual("weapon_05_4", aimDir, new Color(0.55f, 1f, 0.45f, 1f));
                    float baseAng = Mathf.Atan2(aimDir.y, aimDir.x) * Mathf.Rad2Deg;
                    for (int k = 0; k < laserCount; k++)
                    {
                        float offset = (k - (laserCount - 1) * 0.5f) * 9f;
                        float rad = (baseAng + offset) * Mathf.Deg2Rad;
                        Vector2 sDir = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad));
                        CombatProjectile.SpawnPlayerLinearProjectile(muzzlePos, sDir, 14.5f, totalDmg, "Sprites/fx_bullet_laser", 2, 0f, 0f, 1.15f, "", false, "weapon_05_4");
                    }
                    if (AudioManager.Instance != null) AudioManager.Instance.PlaySfx("sfx_slash", 0.35f);
                    break;
                }
                case "weapon_08": // Đại Pháo / Đại Đao Phán Quyết
                {
                    float range = 3.1f * (1f + (wLv - 1) * 0.08f);
                    Vector2 cleaveDir = GetSmartTargetDirection(range + 2.5f, true);
                    Vector2 muzzlePos = TriggerWeaponFireVisual("weapon_08", cleaveDir, new Color(1f, 0.65f, 0.2f, 1f));
                    CombatAoEEffect.SpawnSlashArc(origin, cleaveDir, range, totalDmg, true, 5.2f, "weapon_08");
                    CombatProjectile.SpawnPlayerLinearProjectile(muzzlePos, cleaveDir, 11.5f, totalDmg * 0.40f, "Sprites/fx_cannon_shell", 3, 0f, 0f, 1.20f, "", true, "weapon_08");
                    if (AudioManager.Instance != null) AudioManager.Instance.PlaySfx("sfx_slash", 0.75f);
                    break;
                }
                case "hurricane": // Cuồng Phong
                {
                    float radScale = 1.0f + (wLv - 1) * wDef.RangeOrRadiusBonusPerLevel;
                    Vector2 vortexDir = GetSmartTargetDirection(8.5f, false);
                    CombatProjectile.SpawnHurricaneVortex(origin + vortexDir * 0.6f, vortexDir, totalDmg, radScale, "hurricane");
                    if (AudioManager.Instance != null) AudioManager.Instance.PlaySfx("sfx_wind", 0.55f);
                    break;
                }
                case "thunderbolt": // Thiên Lôi
                {
                    int strikes = wLv >= 5 ? 3 : (wLv >= 3 ? 2 : 1);
                    var enemies = EnemyController.ActiveEnemies;
                    for (int k = 0; k < strikes; k++)
                    {
                        Vector2 strikePos;
                        if (enemies.Count > 0)
                        {
                            EnemyController target = enemies[UnityEngine.Random.Range(0, enemies.Count)];
                            strikePos = target != null ? (Vector2)target.transform.position : origin + UnityEngine.Random.insideUnitCircle * 4f;
                        }
                        else
                        {
                            strikePos = origin + moveDir * 3f + UnityEngine.Random.insideUnitCircle * 2f;
                        }
                        CombatAoEEffect.SpawnThunderboltStrike(strikePos, totalDmg, "thunderbolt");
                    }
                    if (AudioManager.Instance != null) AudioManager.Instance.PlaySfx("sfx_thunder", 0.60f);
                    break;
                }
                case "awaken_aura": // Hào Quang Thức Tỉnh (tick every 0.6s)
                {
                    float tickDmg = totalDmg * 0.5f;
                    float auraRadius = 2.15f * (1f + (wLv - 1) * wDef.RangeOrRadiusBonusPerLevel);
                    var enemies = EnemyController.ActiveEnemies;
                    for (int k = enemies.Count - 1; k >= 0; k--)
                    {
                        if (k >= enemies.Count) continue;
                        EnemyController e = enemies[k];
                        if (e == null || e.IsDead) continue;
                        if (Vector2.Distance(origin, e.transform.position) <= auraRadius)
                        {
                            CombatAoEEffect.SpawnImpactBurst(e.transform.position, "Sprites/fx_muzzle_flash", new Color(1f, 0.9f, 0.35f, 0.85f), 0.55f);
                            e.TakeWeaponDamage(tickDmg, false, "awaken_aura");
                        }
                    }
                    break;
                }
            }
        }

        public void TakeDamageFromMonster(float monsterStrength, string attackerName = "", bool appliesBurn = false, bool appliesBleed = false)
        {
            if (IsDead || GodMode || _dashActiveTimer > 0f || Time.time < _contactGraceUntil) return;

            ApplyMonsterStatusEffect(appliesBurn, appliesBleed);
            _contactGraceUntil = Application.isPlaying ? (Time.time + 0.35f) : -1f;
            float dmgTaken = GameDatabase.CalculateDamageTaken(monsterStrength, GetEffectiveEndurance());
            CurrentHP = Mathf.Max(0f, CurrentHP - dmgTaken);
            UpdateWorldHpBar();

            FloatingTextPopup.Spawn(transform.position, $"-{Mathf.RoundToInt(dmgTaken)}", new Color(1f, 0.25f, 0.25f), 0.15f);
            if (GrindAndGloryManager.Instance != null)
            {
                float shake = dmgTaken >= 12f ? 0.22f : 0.10f;
                GrindAndGloryManager.Instance.TriggerCameraShake(shake, 0.18f);
            }
            _hurtFlashTimer = 0.15f;
            if (_spriteRenderer != null) _spriteRenderer.color = new Color(1f, 0.4f, 0.4f, 1f);
            if (_animator != null) _animator.PlayOneShot("hurt", "idle");
            if (AudioManager.Instance != null) AudioManager.Instance.PlaySfx("sfx_hit", 0.7f);

            if (CurrentHP <= 0f)
            {
                IsDead = true;
                CleanseStatusEffects();
                if (_animator != null) _animator.Play("die", false, true);
                if (GrindAndGloryManager.Instance != null)
                {
                    GrindAndGloryManager.Instance.OnPlayerDefeated();
                }
            }
        }

        public void Heal(float amount, bool showPopup = true)
        {
            if (IsDead || amount <= 0f) return;
            CurrentHP = Mathf.Min(MaxHP, CurrentHP + amount);
            UpdateWorldHpBar();
            if (showPopup)
            {
                FloatingTextPopup.Spawn(transform.position, $"+{Mathf.RoundToInt(amount)} HP", new Color(0.25f, 1f, 0.45f), 0.14f);
            }
        }

        private void UpdateWorldHpBar()
        {
            if (_worldHpFill == null) return;
            float ratio = Mathf.Clamp01(CurrentHP / Mathf.Max(1f, MaxHP));
            _worldHpFill.localScale = new Vector3(1.06f * ratio, 0.09f, 1f);
            _worldHpFill.localPosition = new Vector3(-1.06f * (1f - ratio) * 0.5f, 0f, 0f);
        }

        private void UpdateWorldDashBar(float dt)
        {
            if (_worldDashFill == null) return;
            float readyRatio = 1f - Mathf.Clamp01(_dashCooldownTimer / DashCooldownMax);
            _worldDashFill.localScale = new Vector3(1.06f * readyRatio, 0.042f, 1f);
            _worldDashFill.localPosition = new Vector3(-1.06f * (1f - readyRatio) * 0.5f, 0f, 0f);

            if (_dashCooldownTimer > 0.01f)
            {
                _dashReadyVisibleTimer = 1.2f;
                if (_worldDashRoot != null && !_worldDashRoot.activeSelf) _worldDashRoot.SetActive(true);
                if (_worldDashFillRenderer != null) _worldDashFillRenderer.color = new Color(0.28f, 0.72f, 0.95f, 0.95f);
            }
            else
            {
                if (_worldDashFillRenderer != null) _worldDashFillRenderer.color = new Color(0.35f, 1f, 0.95f, 1f);
                if (Application.isPlaying && _worldDashRoot != null)
                {
                    if (_dashReadyVisibleTimer > 0f)
                    {
                        _dashReadyVisibleTimer -= dt;
                        _worldDashRoot.SetActive(true);
                    }
                    else
                    {
                        _worldDashRoot.SetActive(false);
                    }
                }
            }
        }

        public void CollectDropItem(DropItemController drop)
        {
            if (drop == null || IsDead) return;

            switch (drop.ItemType)
            {
                case DropItemType.EnergyCapsule:
                    if (AudioManager.Instance != null) AudioManager.Instance.PlaySfx("sfx_exp", 0.45f);
                    if (GrindAndGloryManager.Instance != null && drop.GoldValue > 0)
                    {
                        GrindAndGloryManager.Instance.AddGold(drop.GoldValue);
                    }
                    GainExp(drop.ExpValue);
                    break;

                case DropItemType.RedBall:
                    // Cầu Sinh Lực 1: Hồi 15% lượng máu tối đa
                    if (AudioManager.Instance != null) AudioManager.Instance.PlaySfx("sfx_heal", 0.75f);
                    CleanseStatusEffects();
                    Heal(MaxHP * 0.15f, true);
                    break;

                case DropItemType.ItemEgg:
                    // Cầu Sinh Lực 2: Hồi 25% lượng máu và tăng nhẹ tốc độ di chuyển tạm thời
                    if (AudioManager.Instance != null) AudioManager.Instance.PlaySfx("sfx_heal", 0.85f);
                    CleanseStatusEffects();
                    Heal(MaxHP * 0.25f, true);
                    _eggSpeedBuffTimer = 5.0f;
                    FloatingTextPopup.Spawn(transform.position + Vector3.up * 0.4f, "TĂNG TỐC!", new Color(0.4f, 0.95f, 1f), 0.14f);
                    break;

                case DropItemType.ItemBox:
                {
                    // Rương Vũ Khí: Ưu tiên nâng cấp tức thì +1 cấp độ cho 1 vũ khí đang có chưa đạt Lv.5 và thưởng Vàng
                    if (AudioManager.Instance != null) AudioManager.Instance.PlaySfx("sfx_chest", 0.9f);
                    const int levelsToGrant = 1;
                    int goldBonus = Mathf.Max(150, drop.GoldValue);
                    List<string> upgradableWeapons = new List<string>();
                    for (int i = 0; i < WeaponOrder.Count; i++)
                    {
                        string candidateId = WeaponOrder[i];
                        if (GetWeaponLevel(candidateId) < 5)
                        {
                            upgradableWeapons.Add(candidateId);
                        }
                    }

                    if (upgradableWeapons.Count > 0)
                    {
                        string wId = upgradableWeapons[UnityEngine.Random.Range(0, upgradableWeapons.Count)];
                        EquipOrUpgradeWeapon(wId);
                        string wName = GameDatabase.Weapons.TryGetValue(wId, out WeaponDefinition wDef) ? wDef.DisplayName : wId;
                        int newLv = GetWeaponLevel(wId);
                        if (GrindAndGloryManager.Instance != null)
                        {
                            GrindAndGloryManager.Instance.AddGold(goldBonus);
                            GrindAndGloryManager.Instance.ShowBannerMessage($"MỞ RƯƠNG VŨ KHÍ! {wName} lên Lv.{newLv} (+{levelsToGrant} cấp) & +{goldBonus} Gold!");
                        }
                        FloatingTextPopup.Spawn(transform.position, $"RƯƠNG VŨ KHÍ +{levelsToGrant} CẤP!", new Color(1f, 0.85f, 0.2f), 0.16f);
                    }
                    else
                    {
                        int extraGold = goldBonus + 100;
                        Heal(MaxHP * 0.25f, true);
                        if (GrindAndGloryManager.Instance != null)
                        {
                            GrindAndGloryManager.Instance.AddGold(extraGold);
                            GrindAndGloryManager.Instance.ShowBannerMessage($"MỞ RƯƠNG VŨ KHÍ! Toàn bộ vũ khí đã tối đa Lv.5 — Thưởng +{extraGold} Gold & hồi 25% HP!");
                        }
                        FloatingTextPopup.Spawn(transform.position, $"RƯƠNG VÀNG +{extraGold}G!", new Color(1f, 0.85f, 0.2f), 0.16f);
                    }
                    break;
                }
            }
        }

        public void GainExp(int expAmount)
        {
            if (expAmount <= 0 || IsDead) return;
            TotalExp += expAmount;

            while (TotalExp >= GameDatabase.GetCumulativeExpThreshold(CurrentLevel))
            {
                CurrentLevel++;
                RecalculateStatsForCurrentLevel();
                if (AudioManager.Instance != null) AudioManager.Instance.PlaySfx("sfx_levelup", 0.85f);
                FloatingTextPopup.Spawn(transform.position, $"LEVEL UP! (Lv.{CurrentLevel})", new Color(1f, 0.92f, 0.25f), 0.18f);

                if (GrindAndGloryManager.Instance != null)
                {
                    GrindAndGloryManager.Instance.TriggerLevelUpSelection();
                }
            }
        }

        public List<UpgradeOption> GenerateUpgradeChoices()
        {
            List<UpgradeOption> pool = new List<UpgradeOption>();

            bool weaponSlotsFull = WeaponOrder.Count >= MaxWeaponSlots;

            // Build candidate weapon upgrades
            foreach (var kv in GameDatabase.Weapons)
            {
                WeaponDefinition w = kv.Value;
                // Only offer character's own main weapon or sub-weapons
                bool isOtherHeroMain = (w.Category == WeaponType.MainPhysical || w.Category == WeaponType.MainMagic) && w.Id != HeroDef.StartingWeaponId;
                if (isOtherHeroMain) continue;

                int curLv = GetWeaponLevel(w.Id);
                if (curLv >= 5) continue;
                if (curLv == 0 && weaponSlotsFull) continue;

                int nextLv = curLv + 1;
                float nextDmg = GameDatabase.CalculateWeaponDamage(w.BaseDamage, BaseAttackStat, nextLv, GetPassiveLevel("cuong_luc"));
                pool.Add(new UpgradeOption
                {
                    IsWeapon = true,
                    ItemId = w.Id,
                    TargetLevel = nextLv,
                    Title = $"{w.DisplayName} (Lv.{nextLv})",
                    Subtitle = curLv == 0 ? "Vũ khí Phụ Mới" : (w.Id == HeroDef.StartingWeaponId ? "Nâng cấp Vũ khí Chính" : "Nâng cấp Vũ khí Phụ"),
                    Description = $"{w.Description}\n<color=#FFE066>{w.LevelUpNote}</color>\n<color=#7FFFD4>Sát thương cấp {nextLv}: {nextDmg:0.#}</color>",
                    IconPath = w.IconSprite,
                    CardStyleIndex = w.Id == HeroDef.StartingWeaponId ? 0 : 1
                });
            }

            // Build candidate passive skill upgrades
            foreach (var kv in GameDatabase.PassiveSkills)
            {
                PassiveSkillDefinition p = kv.Value;
                int curLv = GetPassiveLevel(p.Id);
                if (curLv >= p.MaxLevel) continue;

                int nextLv = curLv + 1;
                pool.Add(new UpgradeOption
                {
                    IsWeapon = false,
                    ItemId = p.Id,
                    TargetLevel = nextLv,
                    Title = $"{p.DisplayName} {nextLv}",
                    Subtitle = "Kỹ năng Nội tại (Passive Skill)",
                    Description = nextLv == 1 ? p.DescriptionLv1 : p.DescriptionLv2,
                    IconPath = p.IconSprite,
                    CardStyleIndex = 2
                });
            }

            // Prioritize signature milestone upgrades from Bảng 3 Nhân vật (Lv3, Lv5, Lv10, Lv15)
            List<string> preferredIds = GetPreferredMilestoneIds(HeroDef.Id, CurrentLevel);
            List<UpgradeOption> result = new List<UpgradeOption>();

            foreach (string prefId in preferredIds)
            {
                UpgradeOption match = pool.Find(o => o.ItemId == prefId);
                if (match != null && !result.Contains(match) && result.Count < 3)
                {
                    result.Add(match);
                }
            }

            // Fill remaining slots randomly
            while (result.Count < 3 && pool.Count > result.Count)
            {
                UpgradeOption candidate = pool[UnityEngine.Random.Range(0, pool.Count)];
                if (!result.Contains(candidate))
                {
                    result.Add(candidate);
                }
            }

            // Fallback if all weapons & passives are maxed
            while (result.Count < 3)
            {
                result.Add(new UpgradeOption
                {
                    IsWeapon = false,
                    ItemId = "__heal_gold__",
                    TargetLevel = CurrentLevel,
                    Title = "Phước Lành Astral",
                    Subtitle = "Hồi phục & Thưởng Vàng",
                    Description = "Hồi ngay 50% HP tối đa và nhận +100 Gold.",
                    IconPath = "Sprites/item_egg",
                    CardStyleIndex = 2
                });
            }

            return result;
        }

        private List<string> GetPreferredMilestoneIds(HeroId id, int level)
        {
            List<string> list = new List<string>();
            if (id == HeroId.Mercy)
            {
                if (level <= 3) { list.Add("weapon_02_1"); list.Add("cuong_luc"); }
                else if (level <= 5) { list.Add("weapon_00"); list.Add("giap_cung"); }
                else if (level <= 10) { list.Add("awaken_aura"); list.Add("weapon_08"); }
                else { list.Add("hoi_phuc"); list.Add("weapon_00"); }
            }
            else if (id == HeroId.Inirius)
            {
                if (level <= 3) { list.Add("thunderbolt"); list.Add("cuong_luc"); }
                else if (level <= 5) { list.Add("weapon_04"); }
                else if (level <= 10) { list.Add("hurricane"); list.Add("than_toc"); }
                else { list.Add("awaken_aura"); list.Add("weapon_04"); }
            }
            else // Eni
            {
                if (level <= 3) { list.Add("weapon_05_4"); list.Add("tu_truong"); }
                else if (level <= 5) { list.Add("weapon_06_1"); list.Add("hoi_phuc"); }
                else if (level <= 10) { list.Add("hurricane"); list.Add("thunderbolt"); }
                else { list.Add("than_toc"); list.Add("weapon_06_1"); }
            }
            return list;
        }

        public void ApplyUpgradeOption(UpgradeOption opt)
        {
            if (opt == null) return;
            if (opt.ItemId == "__heal_gold__")
            {
                Heal(MaxHP * 0.5f, true);
                if (GrindAndGloryManager.Instance != null) GrindAndGloryManager.Instance.AddGold(100);
                return;
            }

            if (opt.IsWeapon)
            {
                EquipOrUpgradeWeapon(opt.ItemId);
            }
            else
            {
                EquipOrUpgradePassive(opt.ItemId);
            }
        }
    }
}