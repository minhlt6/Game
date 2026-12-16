using System;
using System.Collections.Generic;
using UnityEngine;

namespace GrindAndGlory
{
    // Dữ liệu của 1 lá bài nâng cấp hiển thị trên Popup khi nhân vật Lên cấp (Level Up)
    [Serializable]
    public class UpgradeOption
    {
        public bool IsWeapon;          // true = Thẻ Vũ khí, false = Thẻ Kỹ năng Nội tại (hoặc thẻ hồi máu dự phòng)
        public string ItemId;          // Mã định danh gốc trong GameDatabase (vd: "weapon_00", "cuong_luc")
        public string Title;           // Tên hiển thị + cấp độ mục tiêu trên thẻ bài
        public string Subtitle;        // Nhãn phân loại: Vũ khí Chính / Vũ khí Phụ / Kỹ năng Nội tại
        public string Description;     // Mô tả hiệu ứng kèm sát thương tính trước ở cấp tiếp theo
        public string IconPath;        // Đường dẫn Sprite icon trong thư mục Resources/
        public int TargetLevel;        // Cấp độ sẽ đạt được sau khi chọn thẻ này
        public int CardStyleIndex;     // Khung màu thẻ: 0 = Hồng/Vàng (VK Chính), 1 = Xanh (VK Phụ), 2 = Bạc (Nội tại)
    }

    // 3 chế độ ngắm bắn chiến thuật, chuyển đổi xoay vòng bằng phím [T] trong trận đấu
    public enum PlayerAimMode
    {
        MouseCursor = 0,   // Ngắm 360° theo vị trí Con trỏ Chuột trên bản đồ (Mặc định)
        AutoTarget = 1,    // Tự động khóa mục tiêu quái gần nhất (ưu tiên Mini Boss & Final Boss)
        MoveDirection = 2  // Khai hỏa thẳng theo hướng di chuyển hiện tại của nhân vật
    }

    // Component trung tâm điều khiển Anh hùng: quản lý chỉ số, di chuyển 8 hướng, Lướt né (Dash),
    // ngắm bắn 3 chế độ [T], cầm súng xoay 360 độ, khai hỏa 9 Vũ khí, 5 Kỹ năng Nội tại và Lên cấp
    public class PlayerController : MonoBehaviour
    {
        // Singleton tĩnh giúp Quái vật, Vật phẩm rơi và UI truy cập nhanh nhân vật đang chiến đấu
        public static PlayerController Instance { get; private set; }

        public HeroDefinition HeroDef { get; private set; } // Hồ sơ thông số gốc của tướng (Mercy / Inirius / Eni)
        public int CurrentLevel { get; private set; } = 1;  // Cấp độ hiện tại trong trận (khởi đầu Lv.1)
        public int TotalExp { get; private set; } = 0;      // Tổng EXP tích lũy từ đầu trận

        // 5 chỉ số chiến đấu thực tế (chỉ cho phép đọc từ bên ngoài, sửa nội bộ qua RecalculateStats)
        public float MaxHP { get; private set; }
        public float CurrentHP { get; private set; }
        public float BaseAttackStat { get; private set; }    // Sức mạnh Vật lý (Strength) hoặc Phép thuật (Magic)
        public float BaseEnduranceStat { get; private set; } // Chỉ số Giáp gốc (Endurance)
        public float BaseSpeedStat { get; private set; }     // Tốc độ di chuyển cơ bản (Speed)

        public Vector2 LastMoveDirection { get; private set; } = Vector2.right; // Hướng đi gần nhất khác (0,0) để xác định hướng Lướt
        public bool IsDead { get; private set; }
        public bool GodMode { get; set; } // Bật miễn nhiễm sát thương khi chạy kiểm thử tự động
        public PlayerAimMode AimMode { get; set; } = PlayerAimMode.MouseCursor;
        public bool AutoAimEnabled
        {
            get => AimMode != PlayerAimMode.MoveDirection;
            set => AimMode = value ? PlayerAimMode.MouseCursor : PlayerAimMode.MoveDirection;
        }

        // Kho trang bị trong trận: tối đa 6 ô Vũ khí trên HUD (mỗi vũ khí tối đa Lv.5) và 5 Kỹ năng Nội tại (theo MaxLevel trên SO)
        public const int MaxWeaponSlots = 6;
        public const int MaxWeaponLevel = 5;
        public readonly Dictionary<string, int> EquippedWeapons = new Dictionary<string, int>();
        public readonly List<string> WeaponOrder = new List<string>();
        public readonly Dictionary<string, int> EquippedPassives = new Dictionary<string, int>();

        // Đồng hồ đếm ngược thời gian hồi chiêu riêng cho từng vũ khí đang trang bị
        private readonly Dictionary<string, float> _weaponCooldownTimers = new Dictionary<string, float>();

        [Header("Cấu hình Kéo thả Nhân vật (Inspector / Prefab)")]
        [SerializeField] private HeroId _presetHeroId = HeroId.Mercy;
        [SerializeField] private HeroDataAsset _heroDataAsset;
        [SerializeField] private SpriteRenderer _spriteRenderer;
        [SerializeField] private SpriteAnimator _animator;
        [SerializeField] private GameObject _auraVisualObj;
        [SerializeField] private Transform _auraInnerObj;
        [SerializeField] private GameObject _statusVfxObj;
        [SerializeField] private SpriteAnimator _statusVfxAnim;
        [SerializeField] private Transform _worldHpFill;
        [SerializeField] private GameObject _worldDashRoot;
        [SerializeField] private Transform _worldDashFill;
        [SerializeField] private SpriteRenderer _worldDashFillRenderer;
        [SerializeField] private GameObject _crosshairObj;
        [SerializeField] private Transform _mountedWeaponsRoot;
        [SerializeField] private Transform[] _weaponMountSlots = new Transform[4];
        private Vector3[] _cachedMountBasePositions;
        private float _dashReadyVisibleTimer;

        public HeroId PresetHeroId => _heroDataAsset != null && _heroDataAsset.Data != null ? _heroDataAsset.Data.Id : _presetHeroId;

        // Cấu trúc quản lý khớp xoay (Pivot) cho Vũ khí chính cầm tay & các Vũ khí phụ bay hộ vệ quanh vai
        private class MountedWeaponVisual
        {
            public string WeaponId;
            public Transform Pivot;         // Khớp tâm xoay hướng về mục tiêu ngắm
            public Transform InnerSprite;   // Đối tượng con chứa Sprite đã chuẩn hóa góc nòng súng về 0°
            public SpriteRenderer Renderer;
            public Vector3 BaseLocalPos;    // Tọa độ gắn gốc trên tay hoặc quanh vai nhân vật
            public float RecoilOffset;      // Độ giật lùi hiện tại của súng ngay sau khi khai hỏa
        }
        private readonly Dictionary<string, MountedWeaponVisual> _mountedWeapons = new Dictionary<string, MountedWeaponVisual>();
        private Vector2 _currentAimDir = Vector2.right;

        // Bộ đếm Lướt né (Dash: lướt trong 0.25s với tốc độ x2.35, hồi chiêu cố định 1.85s)
        private float _dashActiveTimer;             // > 0 nghĩa là đang trong cú lướt (miễn nhiễm sát thương)
        private float _dashCooldownTimer;           // Thời gian chờ hồi chiêu Lướt còn lại
        private const float DashCooldownMax = 1.85f;
        private Vector2 _dashDirection;             // Khóa hướng vector tại thời điểm bấm nút Lướt
        private float _eggSpeedBuffTimer;           // Thời gian tăng 25% tốc chạy sau khi ăn Trứng (item_egg)
        private float _bossSlowTimer;               // Thời gian bị làm chậm chân bởi kỹ năng AoE của Boss
        public float BossSlowRemaining => Mathf.Max(0f, _bossSlowTimer);
        private int _hoiPhucKillCounter;            // Đếm số quái tiêu diệt (đủ 12 quái kích hoạt hồi máu nội tại Hồi Phục)
        private float _hurtFlashTimer;              // Đếm 0.15s nháy đỏ nhân vật khi trúng đòn
        private float _contactGraceUntil;           // Mốc thời gian miễn nhiễm va chạm ngắn (0.35s) tránh mất máu liên tiếp mỗi frame

        // Bộ đếm hiệu ứng sát thương theo thời gian (DoT) từ Quái/Boss: Bỏng lửa (Burn) & Chảy máu (Bleed)
        private float _playerBurnTimer;
        private float _playerBleedTimer;
        private float _statusDotTickTimer;          // Nhịp đếm mỗi 1.0s rút 4% MaxHP cho từng hiệu ứng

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

        // Khởi tạo toàn bộ trạng thái Anh hùng đầu trận: nạp dữ liệu tướng, reset cấp độ/hiệu ứng,
        // cộng chỉ số Thương gia, trao Vũ khí chính Lv.1 và dựng HUD/Tâm ngắm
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

            // Đọc cấp độ 4 gói nâng cấp vĩnh viễn tại Thương gia xứ Astral (đồng bộ từ SaveSystem JSON & PlayerPrefs)
            int bonusHpLv = SaveSystem.GetShopLevel("GG_Shop_HP");
            int bonusAtkLv = SaveSystem.GetShopLevel("GG_Shop_ATK");
            int bonusEndLv = SaveSystem.GetShopLevel("GG_Shop_END");
            int bonusSpdLv = SaveSystem.GetShopLevel("GG_Shop_SPD");

            RecalculateStatsForCurrentLevel(bonusHpLv, bonusAtkLv, bonusEndLv, bonusSpdLv);
            CurrentHP = MaxHP;

            // Tự động trang bị Vũ khí chính đặc trưng cấp 1 của vị tướng đã chọn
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

        // Liên kết đối tượng Tâm ngắm Chuột (MouseCrosshair) đặt sẵn trong Hero Prefab (hoặc Instantiate từ World_MouseCrosshair.prefab)
        private void CreateMouseCrosshairVisual()
        {
            if (_crosshairObj == null)
            {
                Transform existing = transform.Find("MouseCrosshair");
                if (existing != null) _crosshairObj = existing.gameObject;
            }
            if (_crosshairObj == null)
            {
                GameObject crosshairPrefab = GameDatabase.GetMouseCrosshairPrefab();
                if (crosshairPrefab != null)
                {
                    _crosshairObj = Instantiate(crosshairPrefab, transform, false);
                    _crosshairObj.name = "MouseCrosshair";
                }
            }
        }

        // Liên kết cụm Thanh máu xanh lá (PlayerWorldHP) và Thanh hồi chiêu Lướt màu xanh Cyan (DashBar) đặt sẵn dưới chân Hero Prefab
        private void CreateWorldPlayerHud()
        {
            Transform hudRoot = transform.Find("PlayerWorldHP");
            if (hudRoot != null)
            {
                if (_worldHpFill == null) _worldHpFill = hudRoot.Find("Fill");
                Transform existingDash = hudRoot.Find("DashBar");
                if (existingDash != null)
                {
                    if (_worldDashRoot == null) _worldDashRoot = existingDash.gameObject;
                    if (_worldDashFill == null) _worldDashFill = existingDash.Find("DashFill");
                    if (_worldDashFillRenderer == null && _worldDashFill != null)
                        _worldDashFillRenderer = _worldDashFill.GetComponent<SpriteRenderer>();
                }
            }
            UpdateWorldDashBar(0f);
        }

        // Tổng hợp 4 chỉ số gốc: Chỉ số cơ bản + Tăng trưởng * (Level - 1) + Cấp Thương gia * Mức cộng
        // Khi lên cấp làm tăng MaxHP, tự động cộng bù phần máu tăng thêm vào CurrentHP
        private void RecalculateStatsForCurrentLevel(int shopHp = -1, int shopAtk = -1, int shopEnd = -1, int shopSpd = -1)
        {
            if (shopHp < 0) shopHp = SaveSystem.GetShopLevel("GG_Shop_HP");
            if (shopAtk < 0) shopAtk = SaveSystem.GetShopLevel("GG_Shop_ATK");
            if (shopEnd < 0) shopEnd = SaveSystem.GetShopLevel("GG_Shop_END");
            if (shopSpd < 0) shopSpd = SaveSystem.GetShopLevel("GG_Shop_SPD");

            int lvlOffset = Mathf.Max(0, CurrentLevel - 1);
            float prevMax = MaxHP;

            // Cộng chỉ số tăng trưởng theo cấp + phúc lợi vĩnh viễn từ Thương gia (+20 HP, +2 ATK, +2 END, +0.15 SPD mỗi cấp)
            MaxHP = HeroDef.BaseHP + HeroDef.HPPerLevel * lvlOffset + shopHp * 20f;
            BaseAttackStat = HeroDef.BaseAttack + HeroDef.AttackPerLevel * lvlOffset + shopAtk * 2f;
            BaseEnduranceStat = HeroDef.BaseEndurance + HeroDef.EndurancePerLevel * lvlOffset + shopEnd * 2f;
            BaseSpeedStat = HeroDef.BaseSpeed + HeroDef.SpeedPerLevel * lvlOffset + shopSpd * 0.15f;

            // Cộng bù lượng máu tối đa vừa tăng thêm khi nhân vật lên cấp
            if (prevMax > 0f && CurrentHP > 0f)
            {
                CurrentHP = Mathf.Min(MaxHP, CurrentHP + (MaxHP - prevMax));
            }
            UpdateWorldHpBar();
        }

        // Nội tại Giáp Cứng (giap_cung): Cộng thêm +5 Giáp mỗi cấp (+5 ở Lv.1, +10 ở Lv.2...)
        public float GetEffectiveEndurance()
        {
            int giapLv = Mathf.Max(0, GetPassiveLevel("giap_cung"));
            return BaseEnduranceStat + giapLv * 5f;
        }

        // Tốc độ chạy thực tế: Kết hợp nội tại Thần Tốc (+10%/cấp), buff ăn Trứng (x1.25), làm chậm Boss (x0.75) và Lướt né (x2.35)
        public float GetEffectiveMoveSpeed()
        {
            int thanTocLv = Mathf.Max(0, GetPassiveLevel("than_toc"));
            float mult = 1.0f + thanTocLv * 0.10f;
            if (_eggSpeedBuffTimer > 0f) mult *= 1.25f;
            if (_bossSlowTimer > 0f && _dashActiveTimer <= 0f) mult *= 0.75f; // Đang Lướt sẽ bỏ qua làm chậm
            if (_dashActiveTimer > 0f) mult *= 2.35f;
            return BaseSpeedStat * mult;
        }

        // Hệ số tốc độ ra đòn của vũ khí: Kết hợp nội tại Thần Tốc (+10%/cấp) và phần thưởng từ Speed của tướng
        public float GetAttackSpeedMultiplier()
        {
            int thanTocLv = Mathf.Max(0, GetPassiveLevel("than_toc"));
            float mult = 1.0f + thanTocLv * 0.10f;
            float spdBonus = 1.0f + Mathf.Max(0f, BaseSpeedStat - 4.0f) * 0.08f;
            return mult * spdBonus;
        }

        // Nội tại Từ Trường (tu_truong): Tăng bán kính nam châm hút EXP/vật phẩm gốc (2.4m) thêm +30% mỗi cấp
        public float GetPickupMagnetRadius()
        {
            int magnetLv = Mathf.Max(0, GetPassiveLevel("tu_truong"));
            return 2.4f * (1.0f + magnetLv * 0.30f);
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

        // Mở khóa Vũ khí mới ở Lv.1 (tối đa 6 ô Vũ khí khớp thanh HUD) hoặc nâng cấp Vũ khí đang có lên tối đa Lv.5
        public void EquipOrUpgradeWeapon(string weaponId)
        {
            if (!GameDatabase.Weapons.ContainsKey(weaponId)) return;
            if (EquippedWeapons.TryGetValue(weaponId, out int curLv))
            {
                EquippedWeapons[weaponId] = Mathf.Min(MaxWeaponLevel, curLv + 1);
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

        // Cập nhật Vũ khí chính cầm trên tay (WeaponMount_0) và các Vũ khí phụ bay quanh vai/đỉnh đầu (WeaponMount_1..3)
        // Bảo toàn 100% vị trí các điểm gắn WeaponMount_0..3 người dùng kéo thả trong Hero Prefab / Scene (không Destroy!)
        private void RebuildMountedWeaponVisuals()
        {
            _mountedWeapons.Clear();
            EnsureMountedWeaponSlotsBound();
            if (_weaponMountSlots == null || _weaponMountSlots.Length == 0) return;

            int mountIdx = 0;
            for (int i = 0; i < WeaponOrder.Count && mountIdx < _weaponMountSlots.Length; i++)
            {
                string wId = WeaponOrder[i];
                if (!IsHoldableWeapon(wId)) continue;
                if (!GameDatabase.Weapons.TryGetValue(wId, out WeaponDefinition wDef)) continue;

                Transform pivotTr = _weaponMountSlots[mountIdx];
                if (pivotTr == null) continue;
                pivotTr.gameObject.SetActive(true);

                Vector3 baseOffset = (_cachedMountBasePositions != null && mountIdx < _cachedMountBasePositions.Length)
                    ? _cachedMountBasePositions[mountIdx]
                    : pivotTr.localPosition;
                pivotTr.localPosition = baseOffset;

                Transform innerTr = pivotTr.childCount > 0 ? pivotTr.GetChild(0) : pivotTr;
                SpriteRenderer sr = innerTr.GetComponent<SpriteRenderer>();
                if (sr != null)
                {
                    Sprite iconSp = GameDatabase.GetWeaponIconSprite(wId, 56f);
                    sr.sprite = iconSp != null ? iconSp : ResourceCache.GetSprite(wDef.IconSprite, 56f);
                    sr.sortingOrder = MapEnvironmentBuilder.GetEntitySortingOrder(transform.position.y, 6 + mountIdx);

                    // Chuẩn hóa hướng vẽ của Sprite gốc để nòng súng chỉ thẳng sang trục +X (0°):
                    // Ảnh weapon_00 và weapon_04 gốc vẽ nghiêng 145° hướng lên-trái nên cần lật flipX và xoay bù -35°
                    if (wId == "weapon_00" || wId == "weapon_04")
                    {
                        sr.flipX = true;
                        innerTr.localRotation = Quaternion.Euler(0f, 0f, -35f);
                        innerTr.localScale = Vector3.one * 0.95f;
                    }
                    else if (wId == "weapon_06_1")
                    {
                        sr.flipX = false;
                        innerTr.localRotation = Quaternion.identity;
                        innerTr.localScale = Vector3.one * 0.88f;
                    }
                    else
                    {
                        sr.flipX = false;
                        innerTr.localRotation = Quaternion.identity;
                        innerTr.localScale = Vector3.one * 0.95f;
                    }
                }

                _mountedWeapons[wId] = new MountedWeaponVisual
                {
                    WeaponId = wId,
                    Pivot = pivotTr,
                    InnerSprite = innerTr,
                    Renderer = sr,
                    BaseLocalPos = baseOffset,
                    RecoilOffset = 0f
                };
                mountIdx++;
            }

            for (int k = mountIdx; k < _weaponMountSlots.Length; k++)
            {
                if (_weaponMountSlots[k] != null)
                {
                    _weaponMountSlots[k].gameObject.SetActive(false);
                }
            }
        }

        private void EnsureMountedWeaponSlotsBound()
        {
            if (_mountedWeaponsRoot == null)
            {
                _mountedWeaponsRoot = transform.Find("MountedWeaponsRoot");
            }
            if (_mountedWeaponsRoot == null)
            {
                GameObject mountPrefab = GameDatabase.GetMountedWeaponsRootPrefab();
                if (mountPrefab != null)
                {
                    GameObject inst = Instantiate(mountPrefab, transform, false);
                    inst.name = "MountedWeaponsRoot";
                    _mountedWeaponsRoot = inst.transform;
                }
            }
            if (_mountedWeaponsRoot == null) return;

            bool needsScan = _weaponMountSlots == null || _weaponMountSlots.Length == 0 || _weaponMountSlots[0] == null;
            if (needsScan)
            {
                int count = _mountedWeaponsRoot.childCount;
                _weaponMountSlots = new Transform[count];
                for (int i = 0; i < count; i++)
                {
                    _weaponMountSlots[i] = _mountedWeaponsRoot.GetChild(i);
                }
            }

            if (_cachedMountBasePositions == null || _cachedMountBasePositions.Length != _weaponMountSlots.Length)
            {
                _cachedMountBasePositions = new Vector3[_weaponMountSlots.Length];
                for (int i = 0; i < _weaponMountSlots.Length; i++)
                {
                    if (_weaponMountSlots[i] != null)
                    {
                        _cachedMountBasePositions[i] = _weaponMountSlots[i].localPosition;
                    }
                }
            }
        }

        // Phản hồi thị giác khi súng khai hỏa: tạo độ giật lùi (RecoilOffset = 0.16m),
        // chớp tia lửa đầu nòng (SpawnMuzzleFlash) và trả về tọa độ đầu nòng súng để sinh viên đạn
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

        // Xoay mượt súng theo hướng ngắm (Vector2.Lerp), đặt tâm ngắm chuột, phục hồi độ giật Recoil,
        // tạo nhịp bay nhấp nhô hình Sin cho súng phụ và lật súng khi ngắm sang bên trái
        private void UpdateMountedWeaponsAimAndSorting(float dt)
        {
            Vector2 targetDir = GetSmartTargetDirection(9.5f, false);
            if (targetDir.sqrMagnitude > 0.001f)
            {
                float turnSpeed = AimMode == PlayerAimMode.MouseCursor ? 24f : 16f;
                _currentAimDir = Vector2.Lerp(_currentAimDir, targetDir.normalized, dt * turnSpeed).normalized;
            }

            // Cập nhật vị trí và ẩn/hiện Tâm ngắm Chuột (chỉ hiển thị khi đang ở chế độ ngắm MouseCursor)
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
                    // Vũ khí chính cầm trên tay tự đổi sang tay trái hoặc tay phải theo hướng ngắm
                    basePos.x = aimLeft ? -Mathf.Abs(m.BaseLocalPos.x) : Mathf.Abs(m.BaseLocalPos.x);
                }
                else
                {
                    // Súng phụ quanh vai bay nhấp nhô nhẹ theo sóng hình Sin lệch pha nhau
                    basePos.y += Mathf.Sin(Time.time * 4.5f + idx * 1.5f) * 0.05f;
                }

                Vector3 recoilVec = -(Vector3)(_currentAimDir * m.RecoilOffset);
                m.Pivot.localPosition = basePos + recoilVec;

                if (m.WeaponId == "weapon_06_1")
                {
                    // Riêng Sách Phép Cổ Đại giữ thẳng đứng và lắc lư ma thuật nhẹ ±8°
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

        // Mở khóa hoặc nâng cấp Kỹ năng Nội tại (khóa trần theo đúng MaxLevel cấu hình trên ScriptableObject)
        public void EquipOrUpgradePassive(string passiveId)
        {
            if (!GameDatabase.PassiveSkills.TryGetValue(passiveId, out PassiveSkillDefinition pDef)) return;
            int maxLv = Mathf.Max(1, pDef.MaxLevel);
            if (EquippedPassives.TryGetValue(passiveId, out int curLv))
            {
                EquippedPassives[passiveId] = Mathf.Min(maxLv, curLv + 1);
            }
            else
            {
                EquippedPassives[passiveId] = 1;
            }
        }

        // Hiển thị và phóng to 2 vòng tròn cổ ngữ đặt sẵn dưới chân Hero Prefab (+12% bán kính/cấp) khi có Hào Quang Thức Tỉnh
        private void UpdateAuraVisual()
        {
            if (_auraVisualObj == null)
            {
                Transform t = transform.Find("AwakenAuraRing");
                if (t != null)
                {
                    _auraVisualObj = t.gameObject;
                    if (_auraInnerObj == null) _auraInnerObj = t.Find("AuraInnerRune");
                }
            }

            int auraLv = GetWeaponLevel("awaken_aura");
            if (auraLv <= 0)
            {
                if (_auraVisualObj != null) _auraVisualObj.SetActive(false);
                return;
            }

            if (_auraVisualObj != null)
            {
                _auraVisualObj.SetActive(true);
                float radiusMult = 1.0f + (auraLv - 1) * 0.12f;
                _auraVisualObj.transform.localScale = Vector3.one * (1.65f * radiusMult);
            }
        }

        // Áp dụng hiệu ứng Bỏng lửa (3s) hoặc Chảy máu (3s) khi trúng đòn của Quái/Boss (bỏ qua nếu đang Lướt né)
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

        // Gây làm chậm tốc chạy 25% khi dính kỹ năng AoE của Boss (vd: Golem đập đất)
        public void ApplyBossSlow(float duration)
        {
            if (IsDead || GodMode || _dashActiveTimer > 0f || Time.time < _contactGraceUntil) return;
            _bossSlowTimer = Mathf.Max(_bossSlowTimer, duration);
            FloatingTextPopup.Spawn(transform.position + Vector3.up, "CHẬM CHÂN", new Color(0.5f, 0.85f, 1f), 0.13f);
        }

        // Thanh tẩy hoàn toàn mọi hiệu ứng bất lợi (kích hoạt khi ăn Cầu Sinh Lực redball hoặc item_egg)
        public void CleanseStatusEffects()
        {
            _bossSlowTimer = 0f;
            _playerBurnTimer = 0f;
            _playerBleedTimer = 0f;
            RefreshPlayerStatusVfx();
        }

        // Cơ chế khắc chế khi Lướt né (Dash): xóa ngay Làm chậm và cắt giảm 50% thời gian Bỏng/Chảy máu còn lại
        private void MitigateStatusEffectsOnDash()
        {
            _bossSlowTimer = 0f;
            _playerBurnTimer *= 0.5f;
            _playerBleedTimer *= 0.5f;
            if (_playerBurnTimer < 0.25f) _playerBurnTimer = 0f;
            if (_playerBleedTimer < 0.25f) _playerBleedTimer = 0f;
            RefreshPlayerStatusVfx();
        }

        // Nội tại Hồi Phục (hoi_phuc): Cứ tiêu diệt đủ 12 quái vật sẽ tự động hồi 4% (Lv.1) hoặc 8% (Lv.2) MaxHP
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
                    float pct = Mathf.Clamp(hoiPhucLv * 0.04f, 0.04f, 0.40f);
                    Heal(MaxHP * pct, true);
                }
            }
        }

        private void RefreshPlayerStatusVfx()
        {
            if (_statusVfxObj == null)
            {
                Transform t = transform.Find("PlayerStatusVFX");
                if (t != null)
                {
                    _statusVfxObj = t.gameObject;
                    _statusVfxAnim = t.GetComponent<SpriteAnimator>();
                }
            }

            bool active = _playerBurnTimer > 0f || _playerBleedTimer > 0f;
            if (!active)
            {
                if (_statusVfxObj != null) _statusVfxObj.SetActive(false);
                return;
            }

            if (_statusVfxObj != null)
            {
                _statusVfxObj.SetActive(true);
                if (_statusVfxAnim == null) _statusVfxAnim = _statusVfxObj.GetComponent<SpriteAnimator>();
                if (_statusVfxAnim != null)
                {
                    string folder = _playerBurnTimer >= _playerBleedTimer ? "burn" : "bleeding";
                    _statusVfxAnim.Initialize(folder, 64f, 12f, false, true, "attack");
                }
            }
        }

        // Vòng lặp chính chạy mỗi khung hình: đếm ngược hồi chiêu, trừ máu DoT Bỏng/Chảy máu,
        // đổi chế độ ngắm [T], di chuyển 8 hướng WASD, Lướt né Space/Shift, kẹp biên bản đồ và tự động bắn
        private void Update()
        {
            // Tạm ngừng mọi xử lý nếu nhân vật đã tử trận hoặc game đang Pause / đang mở bảng chọn thẻ Level-Up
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

            // Xử lý rút máu theo giây (DoT) khi bị Bỏng lửa / Chảy máu: mỗi giây rút 4% MaxHP, có thể rút cạn máu tới 0 HP gây tử trận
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

            // Phím [T]: Xoay vòng 3 chế độ ngắm bắn (Con trỏ Chuột 360° -> Tự khóa quái gần nhất -> Theo hướng đi)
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

            // Bước 1: Đọc vector di chuyển 8 hướng (W/A/S/D hoặc 4 phím Mũi tên) và chuẩn hóa độ dài về 1 (normalized)
            // để đi chéo không bị nhanh hơn đi thẳng
            Vector2 moveInput = InputHelper.GetMoveVector();
            if (moveInput.sqrMagnitude > 0.01f)
            {
                LastMoveDirection = moveInput.normalized;
            }

            // Bước 2: Kích hoạt Lướt né (Dash — Space / Left Shift) khi hồi chiêu 1.85s đã nạp xong
            if (InputHelper.IsDashPressedThisFrame() && _dashCooldownTimer <= 0f)
            {
                _dashActiveTimer = 0.25f;             // Bất tử va chạm & tăng tốc x2.35 trong 0.25 giây
                _dashCooldownTimer = DashCooldownMax; // Đặt hồi chiêu 1.85 giây
                _dashDirection = LastMoveDirection;   // Khóa hướng lướt cố định
                MitigateStatusEffectsOnDash();        // Xóa Làm chậm & giảm 50% Bỏng/Chảy máu
                if (_animator != null) _animator.PlayOneShot("dash", "run");
                if (AudioManager.Instance != null) AudioManager.Instance.PlaySfx("sfx_dash", 0.65f);
                FloatingTextPopup.Spawn(transform.position, "LƯỚT NÉ!", new Color(0.55f, 0.95f, 1f), 0.12f);
            }

            // Bước 3: Tính tọa độ mới, kẹp biên đấu trường 48x32, đẩy trượt khỏi cây/đá (bán kính 0.40m) và tính Y-Sorting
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

            // Bước 4: Xoay súng cầm tay & súng phụ quanh vai bám theo góc ngắm
            UpdateMountedWeaponsAimAndSorting(dt);

            // Bước 5: Xoay ngược chiều 2 vòng cổ ngữ dưới chân của Hào Quang Thức Tỉnh
            if (_auraVisualObj != null && _auraVisualObj.activeSelf)
            {
                _auraVisualObj.transform.Rotate(0f, 0f, 90f * dt);
                if (_auraInnerObj != null) _auraInnerObj.Rotate(0f, 0f, -150f * dt);
            }

            // Bước 6: Thực thi chu kỳ đếm hồi chiêu & tự động khai hỏa cho toàn bộ Vũ khí đang đeo
            UpdateAutoAttackWeapons(dt);
        }

        // Đếm ngược hồi chiêu đồng thời cho mọi vũ khí đang đeo (tốc độ trừ tăng theo atkSpeedMult), về <= 0 thì gọi FireWeapon()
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

        // Xác định hướng bắn theo chế độ ngắm: theo hướng đi, theo con trỏ chuột 360 độ, hoặc tự khóa quái ưu tiên Boss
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

                // Điểm score càng nhỏ càng được ưu tiên khóa mục tiêu:
                // - Nếu là Mini Boss / Final Boss trong 85% tầm bắn -> giảm 30% score (x0.7) để ưu tiên dồn sát thương Boss
                // - Nếu là vũ khí cận chiến và quái đứng phía trước hướng đi -> giảm 35% score (x0.65) để mở đường chạy
                float score = dist;
                if (e.Definition.Category != MonsterCategory.Regular && dist <= maxRange * 0.85f)
                {
                    score *= 0.7f; // Ưu tiên khóa Boss trong tầm
                }
                if (isMeleeCleave && Vector2.Dot(toE / dist, moveDir) > 0.25f)
                {
                    score *= 0.65f; // Ưu tiên quái đứng phía trước mặt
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

        // Tính tổng sát thương theo công thức GDD và thực thi đòn tấn công riêng cho từng loại trong 9 Vũ khí
        private void FireWeapon(WeaponDefinition wDef, int wLv, int cuongLucLv)
        {
            // Công thức GDD Mục 3.1:
            // Damage = (BaseDamage + ATK_Tướng * 0.80) * (1 + 0.14 * (Cấp_VK - 1)) * Hệ_Số_Cường_Lực (1.0 / 1.12 / 1.24)
            float totalDmg = GameDatabase.CalculateWeaponDamage(wDef.BaseDamage, BaseAttackStat, wLv, cuongLucLv);

            Vector2 origin = transform.position;
            Vector2 moveDir = LastMoveDirection.sqrMagnitude > 0.01f ? LastMoveDirection.normalized : Vector2.right;

            switch (wDef.Id)
            {
                case "weapon_00": // 1. Kiếm Ánh Sáng (VK chính Mercy): Chém quét bán nguyệt 100% DMG + bắn kiếm khí vàng (tăng tia & xuyên theo từng cấp 1..5)
                {
                    float range = 2.45f * (1f + (wLv - 1) * wDef.RangeOrRadiusBonusPerLevel);
                    Vector2 slashDir = GetSmartTargetDirection(range + 2.5f, true);
                    Vector2 muzzlePos = TriggerWeaponFireVisual("weapon_00", slashDir, new Color(1f, 0.92f, 0.45f, 1f));
                    CombatAoEEffect.SpawnSlashArc(origin, slashDir, range, totalDmg, false, 1.8f + wLv * 0.2f, "weapon_00");
                    int beamCount = wLv >= 5 ? 3 : (wLv >= 3 ? 2 : 1);
                    int beamPierce = 1 + wLv / 2;
                    float beamScale = 1.05f + (wLv - 1) * 0.07f;
                    float baseAng = Mathf.Atan2(slashDir.y, slashDir.x) * Mathf.Rad2Deg;
                    for (int k = 0; k < beamCount; k++)
                    {
                        float offset = (k - (beamCount - 1) * 0.5f) * 11f;
                        float rad = (baseAng + offset) * Mathf.Deg2Rad;
                        Vector2 bDir = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad));
                        CombatProjectile.SpawnPlayerLinearProjectile(muzzlePos, bDir, 13.0f + wLv * 0.4f, totalDmg * 0.35f, "Sprites/fx_bullet_gold", beamPierce, 0f, 0f, beamScale, "", false, "weapon_00");
                    }
                    if (_animator != null) _animator.PlayOneShot("attack", "idle");
                    if (AudioManager.Instance != null) AudioManager.Instance.PlaySfx("sfx_slash", 0.55f);
                    break;
                }
                case "weapon_04": // 2. Trượng Nguyên Tố (VK chính Inirius): Tăng đều cầu lửa & sức xuyên qua cả 5 cấp (Lv.1..5) kèm Bỏng lửa (Burn)
                {
                    int count = wLv >= 5 ? 4 : (wLv >= 4 ? 3 : (wLv >= 2 ? 2 : 1));
                    int pierce = wLv >= 3 ? 3 : 2;
                    float fireScale = 1.10f + (wLv - 1) * 0.06f;
                    Vector2 aimDir = GetSmartTargetDirection(9.5f, false);
                    Vector2 muzzlePos = TriggerWeaponFireVisual("weapon_04", aimDir, new Color(1f, 0.65f, 0.2f, 1f));
                    float baseAng = Mathf.Atan2(aimDir.y, aimDir.x) * Mathf.Rad2Deg;
                    for (int k = 0; k < count; k++)
                    {
                        float offset = (k - (count - 1) * 0.5f) * 11f;
                        float rad = (baseAng + offset) * Mathf.Deg2Rad;
                        Vector2 fireDir = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad));
                        CombatProjectile.SpawnPlayerLinearProjectile(muzzlePos, fireDir, 10.2f + wLv * 0.35f, totalDmg, "Sprites/fx_proj_fire", pierce, 0f, 0f, fireScale, "", true, "weapon_04");
                    }
                    if (_animator != null) _animator.PlayOneShot("attack", "idle");
                    if (AudioManager.Instance != null) AudioManager.Instance.PlaySfx("sfx_fireball", 0.55f);
                    break;
                }
                case "weapon_06_1": // 3. Sách Phép Cổ Đại (VK chính Eni): Tăng đều số tia băng, kích thước & làm chậm tới 50% qua từng cấp 1..5
                {
                    float slowPct = Mathf.Min(0.50f, wDef.SlowPercentBase + (wLv - 1) * wDef.SlowPercentPerLevel);
                    int rays = wLv >= 5 ? 4 : (wLv >= 4 ? 3 : (wLv >= 2 ? 2 : 1));
                    int pierce = 3 + (wLv >= 3 ? 1 : 0);
                    float iceScale = 1.10f + (wLv - 1) * 0.06f;
                    Vector2 aimDir = GetSmartTargetDirection(9.5f, false);
                    Vector2 muzzlePos = TriggerWeaponFireVisual("weapon_06_1", aimDir, new Color(0.55f, 0.95f, 1f, 1f));
                    float baseAng = Mathf.Atan2(aimDir.y, aimDir.x) * Mathf.Rad2Deg;
                    for (int k = 0; k < rays; k++)
                    {
                        float offset = (k - (rays - 1) * 0.5f) * 12f;
                        float rad = (baseAng + offset) * Mathf.Deg2Rad;
                        Vector2 iceDir = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad));
                        CombatProjectile.SpawnPlayerLinearProjectile(muzzlePos, iceDir, 10.8f + wLv * 0.3f, totalDmg, "Sprites/fx_proj_ice", pierce, slowPct, 0f, iceScale, "", false, "weapon_06_1");
                    }
                    if (_animator != null) _animator.PlayOneShot("attack", "idle");
                    if (AudioManager.Instance != null) AudioManager.Instance.PlaySfx("sfx_ice", 0.55f);
                    break;
                }
                case "weapon_02_1": // 4. Súng Tiểu Liên / Rìu Chiến (VK phụ Vật lý): Mỗi cấp cộng thêm +1 rìu xoay xuyên phá (1 -> 5 rìu)
                {
                    int bulletCount = Mathf.Clamp(wLv, 1, 5);
                    Vector2 aimDir = GetSmartTargetDirection(9.0f, false);
                    Vector2 muzzlePos = TriggerWeaponFireVisual("weapon_02_1", aimDir, new Color(0.45f, 0.9f, 1f, 1f));
                    for (int k = 0; k < bulletCount; k++)
                    {
                        CombatProjectile.SpawnSpinningAxe(muzzlePos, aimDir, k, bulletCount, totalDmg, "weapon_02_1");
                    }
                    if (AudioManager.Instance != null) AudioManager.Instance.PlaySfx("sfx_slash", 0.45f);
                    break;
                }
                case "weapon_05_4": // 5. Súng Laser / Phi Tiêu (VK phụ Vật lý): Mỗi cấp cộng thêm +1 tia phi tiêu tốc độ cao (1 -> 5 tia)
                {
                    int laserCount = Mathf.Clamp(wLv, 1, 5);
                    int pierce = wLv >= 4 ? 3 : 2;
                    Vector2 aimDir = GetSmartTargetDirection(10.5f, false);
                    Vector2 muzzlePos = TriggerWeaponFireVisual("weapon_05_4", aimDir, new Color(0.55f, 1f, 0.45f, 1f));
                    float baseAng = Mathf.Atan2(aimDir.y, aimDir.x) * Mathf.Rad2Deg;
                    for (int k = 0; k < laserCount; k++)
                    {
                        float offset = (k - (laserCount - 1) * 0.5f) * 8f;
                        float rad = (baseAng + offset) * Mathf.Deg2Rad;
                        Vector2 sDir = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad));
                        CombatProjectile.SpawnPlayerLinearProjectile(muzzlePos, sDir, 14.5f, totalDmg, "Sprites/fx_bullet_laser", pierce, 0f, 0f, 1.15f, "", false, "weapon_05_4");
                    }
                    if (AudioManager.Instance != null) AudioManager.Instance.PlaySfx("sfx_slash", 0.35f);
                    break;
                }
                case "weapon_08": // 6. Đại Đao / Đại Pháo Phán Quyết (VK phụ Vật lý): Sóng xung kích đẩy lùi + 1..3 đạn pháo nổ theo cấp
                {
                    float range = 3.1f * (1f + (wLv - 1) * 0.08f);
                    Vector2 cleaveDir = GetSmartTargetDirection(range + 2.5f, true);
                    Vector2 muzzlePos = TriggerWeaponFireVisual("weapon_08", cleaveDir, new Color(1f, 0.65f, 0.2f, 1f));
                    CombatAoEEffect.SpawnSlashArc(origin, cleaveDir, range, totalDmg, true, 5.2f + wLv * 0.25f, "weapon_08");
                    int shells = wLv >= 5 ? 3 : (wLv >= 3 ? 2 : 1);
                    float baseAng = Mathf.Atan2(cleaveDir.y, cleaveDir.x) * Mathf.Rad2Deg;
                    for (int k = 0; k < shells; k++)
                    {
                        float offset = (k - (shells - 1) * 0.5f) * 12f;
                        float rad = (baseAng + offset) * Mathf.Deg2Rad;
                        Vector2 shDir = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad));
                        CombatProjectile.SpawnPlayerLinearProjectile(muzzlePos, shDir, 11.5f, totalDmg * 0.40f, "Sprites/fx_cannon_shell", 3 + wLv / 2, 0f, 0f, 1.18f + (wLv - 1) * 0.05f, "", true, "weapon_08");
                    }
                    if (AudioManager.Instance != null) AudioManager.Instance.PlaySfx("sfx_slash", 0.75f);
                    break;
                }
                case "hurricane": // 7. Cuồng Phong (VK phụ Phép): Lốc xoáy 2 tầng tăng 15% bán kính/cấp, từ Lv.4 tách đôi 2 cơn lốc
                {
                    float radScale = 1.0f + (wLv - 1) * wDef.RangeOrRadiusBonusPerLevel;
                    Vector2 vortexDir = GetSmartTargetDirection(8.5f, false);
                    int vortexCount = wLv >= 4 ? 2 : 1;
                    float baseAng = Mathf.Atan2(vortexDir.y, vortexDir.x) * Mathf.Rad2Deg;
                    for (int k = 0; k < vortexCount; k++)
                    {
                        float offset = (k - (vortexCount - 1) * 0.5f) * 20f;
                        float rad = (baseAng + offset) * Mathf.Deg2Rad;
                        Vector2 vDir = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad));
                        CombatProjectile.SpawnHurricaneVortex(origin + vDir * 0.6f, vDir, totalDmg, radScale, "hurricane");
                    }
                    if (AudioManager.Instance != null) AudioManager.Instance.PlaySfx("sfx_wind", 0.55f);
                    break;
                }
                case "thunderbolt": // 8. Thiên Lôi (VK phụ Phép): Mỗi cấp giáng thêm +1 cột sét AoE (từ 1 -> 5 cột sét ở Lv.1..5)
                {
                    int strikes = Mathf.Clamp(wLv, 1, 5);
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
                case "awaken_aura": // 9. Hào Quang Thức Tỉnh (VK phụ Phép): Đốt mọi kẻ địch áp sát quanh chân mỗi 0.60s (+12% bán kính/cấp)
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

        // Xử lý nhân vật nhận sát thương: bỏ qua nếu đang Lướt hoặc còn 0.35s miễn nhiễm,
        // trừ máu theo công thức sàn xuyên giáp 30%, rung Camera, nháy đỏ và gọi thua cuộc nếu HP <= 0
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

        // Co giãn thanh máu dưới chân: dịch tâm sang trái (-1.06 * (1 - ratio) * 0.5) để thanh máu rút chuẩn từ phải sang trái
        private void UpdateWorldHpBar()
        {
            if (_worldHpFill == null) return;
            float ratio = Mathf.Clamp01(CurrentHP / Mathf.Max(1f, MaxHP));
            _worldHpFill.localScale = new Vector3(1.06f * ratio, 0.09f, 1f);
            _worldHpFill.localPosition = new Vector3(-1.06f * (1f - ratio) * 0.5f, 0f, 0f);
        }

        // Cập nhật thanh tiến trình nạp hồi chiêu Lướt (1.85s) dưới chân; khi nạp đầy thì sáng lên 1.2s rồi tự ẩn cho gọn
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

        // Xử lý tác dụng khi chạm vào 4 loại vật phẩm rơi: Hạt EXP, Cầu máu RedBall, Trứng ItemEgg, Rương Vũ Khí ItemBox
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
                    // Rương Vũ Khí: Chỉ chọn trong các Vũ khí đang đeo CHƯA đạt cấp tối đa (Lv.5) để tránh lãng phí lượt cộng cấp
                    if (AudioManager.Instance != null) AudioManager.Instance.PlaySfx("sfx_chest", 0.9f);
                    int bonusGold = Mathf.Max(150, drop.GoldValue);
                    List<string> upgradableWeapons = new List<string>();
                    for (int i = 0; i < WeaponOrder.Count; i++)
                    {
                        string candidateId = WeaponOrder[i];
                        if (GetWeaponLevel(candidateId) < MaxWeaponLevel)
                        {
                            upgradableWeapons.Add(candidateId);
                        }
                    }

                    if (upgradableWeapons.Count > 0)
                    {
                        string wId = upgradableWeapons[UnityEngine.Random.Range(0, upgradableWeapons.Count)];
                        int prevLv = GetWeaponLevel(wId);
                        EquipOrUpgradeWeapon(wId);
                        int newLv = GetWeaponLevel(wId);
                        string wName = GameDatabase.Weapons.TryGetValue(wId, out WeaponDefinition wDef) ? wDef.DisplayName : wId;
                        if (GrindAndGloryManager.Instance != null)
                        {
                            GrindAndGloryManager.Instance.AddGold(bonusGold);
                            GrindAndGloryManager.Instance.ShowBannerMessage($"MỞ RƯƠNG VŨ KHÍ! {wName}: Lv.{prevLv} → Lv.{newLv} & +{bonusGold} Gold!");
                        }
                        FloatingTextPopup.Spawn(transform.position, $"{wName} Lv.{newLv}!", new Color(1f, 0.85f, 0.2f), 0.16f);
                    }
                    else
                    {
                        Heal(MaxHP * 0.35f, true);
                        if (GrindAndGloryManager.Instance != null)
                        {
                            GrindAndGloryManager.Instance.AddGold(bonusGold + 100);
                            GrindAndGloryManager.Instance.ShowBannerMessage($"MỞ RƯƠNG KHO BÁU! Toàn bộ Vũ khí đang đeo đã đạt Lv.5 — Hồi 35% HP & +{bonusGold + 100} Gold!");
                        }
                        FloatingTextPopup.Spawn(transform.position, $"+{bonusGold + 100} GOLD!", new Color(1f, 0.85f, 0.2f), 0.16f);
                    }
                    break;
            }
        }

        // Cộng EXP tích lũy và dùng vòng lặp while kiểm tra lên cấp (đảm bảo nhận EXP lớn từ Boss vẫn lên đủ nhiều cấp)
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

        // Sinh danh sách đúng 3 lá bài nâng cấp (lọc bỏ đồ đã đạt cấp tối đa, khóa tối đa 6 ô Vũ khí khớp HUD & hiển thị rõ Lv.X -> Lv.Y)
        public List<UpgradeOption> GenerateUpgradeChoices()
        {
            List<UpgradeOption> pool = new List<UpgradeOption>();

            // 1. Gom danh sách ứng viên Vũ khí chưa đạt trần Lv.5 (và chỉ mở vũ khí mới nếu chưa đầy 6 ô HUD)
            foreach (var kv in GameDatabase.Weapons)
            {
                WeaponDefinition w = kv.Value;
                bool isOtherHeroMain = (w.Category == WeaponType.MainPhysical || w.Category == WeaponType.MainMagic) && w.Id != HeroDef.StartingWeaponId;
                if (isOtherHeroMain) continue;

                int curLv = GetWeaponLevel(w.Id);
                if (curLv >= MaxWeaponLevel) continue;
                if (curLv == 0 && WeaponOrder.Count >= MaxWeaponSlots) continue;

                int nextLv = curLv + 1;
                float nextDmg = GameDatabase.CalculateWeaponDamage(w.BaseDamage, BaseAttackStat, nextLv, GetPassiveLevel("cuong_luc"));
                string lvTag = curLv == 0
                    ? "Mới - Lv.1"
                    : (nextLv >= MaxWeaponLevel ? $"Lv.{curLv} → Lv.{nextLv} MAX" : $"Lv.{curLv} → Lv.{nextLv}");

                pool.Add(new UpgradeOption
                {
                    IsWeapon = true,
                    ItemId = w.Id,
                    TargetLevel = nextLv,
                    Title = $"{w.DisplayName} ({lvTag})",
                    Subtitle = curLv == 0 ? "Mở khóa Vũ khí Phụ Mới" : (w.Id == HeroDef.StartingWeaponId ? $"Nâng cấp Vũ khí Chính (Tối đa Lv.{MaxWeaponLevel})" : $"Nâng cấp Vũ khí Phụ (Tối đa Lv.{MaxWeaponLevel})"),
                    Description = $"{w.Description}\n<color=#FFE066>{w.LevelUpNote}</color>\n<color=#7FFFD4>Sát thương cấp {nextLv}: {nextDmg:0.#}</color>",
                    IconPath = w.IconSprite,
                    CardStyleIndex = w.Id == HeroDef.StartingWeaponId ? 0 : 1
                });
            }

            // 2. Gom danh sách ứng viên Kỹ năng Nội tại chưa đạt trần MaxLevel trên ScriptableObject (mặc định Lv.2)
            foreach (var kv in GameDatabase.PassiveSkills)
            {
                PassiveSkillDefinition p = kv.Value;
                int maxPassiveLv = Mathf.Max(1, p.MaxLevel);
                int curLv = GetPassiveLevel(p.Id);
                if (curLv >= maxPassiveLv) continue;

                int nextLv = curLv + 1;
                string lvTag = curLv == 0
                    ? "Mới - Lv.1"
                    : (nextLv >= maxPassiveLv ? $"Lv.{curLv} → Lv.{nextLv} MAX" : $"Lv.{curLv} → Lv.{nextLv}");
                string desc = nextLv == 1 ? p.DescriptionLv1 : p.DescriptionLv2;

                pool.Add(new UpgradeOption
                {
                    IsWeapon = false,
                    ItemId = p.Id,
                    TargetLevel = nextLv,
                    Title = $"{p.DisplayName} ({lvTag})",
                    Subtitle = $"Kỹ năng Nội tại (Tối đa Lv.{maxPassiveLv})",
                    Description = desc,
                    IconPath = p.IconSprite,
                    CardStyleIndex = 2
                });
            }

            // 3. Chỉ gợi ý nhẹ tối đa 1 thẻ đặc trưng đúng tại các mốc tròn (Lv.2, 3, 5, 10, 15), tránh khóa cứng thẻ qua nhiều cấp
            string milestoneId = GetExactMilestoneSuggestion(HeroDef.Id, CurrentLevel);
            List<UpgradeOption> result = new List<UpgradeOption>();

            if (!string.IsNullOrEmpty(milestoneId))
            {
                UpgradeOption match = pool.Find(o => o.ItemId == milestoneId);
                if (match != null)
                {
                    result.Add(match);
                }
            }

            // 4. Bốc ngẫu nhiên công bằng các ô thẻ bài còn lại từ toàn bộ pool
            while (result.Count < 3 && pool.Count > result.Count)
            {
                UpgradeOption candidate = pool[UnityEngine.Random.Range(0, pool.Count)];
                if (!result.Contains(candidate))
                {
                    result.Add(candidate);
                }
            }

            // 5. Xáo trộn vị trí 3 thẻ bài để không bị đóng đinh 1 món ở cố định ô số 1
            for (int i = result.Count - 1; i > 0; i--)
            {
                int swapIdx = UnityEngine.Random.Range(0, i + 1);
                UpgradeOption tmp = result[i];
                result[i] = result[swapIdx];
                result[swapIdx] = tmp;
            }

            // 6. Thẻ dự phòng an toàn khi người chơi đã nâng tối đa toàn bộ Vũ khí (Lv.5) và Nội tại (MaxLevel)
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

        // Gợi ý đúng 1 món đặc trưng tại các mốc cấp độ tròn của từng Anh hùng (không ép cứng ở các cấp trung gian)
        private static string GetExactMilestoneSuggestion(HeroId id, int level)
        {
            if (id == HeroId.Mercy)
            {
                switch (level)
                {
                    case 2: return "weapon_02_1";
                    case 3: return "cuong_luc";
                    case 5: return "weapon_00";
                    case 10: return "awaken_aura";
                    case 15: return "hoi_phuc";
                }
            }
            else if (id == HeroId.Inirius)
            {
                switch (level)
                {
                    case 2: return "thunderbolt";
                    case 3: return "cuong_luc";
                    case 5: return "weapon_04";
                    case 10: return "hurricane";
                    case 15: return "awaken_aura";
                }
            }
            else
            {
                switch (level)
                {
                    case 2: return "weapon_05_4";
                    case 3: return "tu_truong";
                    case 5: return "weapon_06_1";
                    case 10: return "hurricane";
                    case 15: return "than_toc";
                }
            }
            return null;
        }

        // Thực thi lá bài nâng cấp mà người chơi vừa click chọn (hoặc nhấn phím tắt 1, 2, 3)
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
