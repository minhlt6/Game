using System.Collections.Generic;
using UnityEngine;

namespace GrindAndGlory
{
    public class EnemyController : MonoBehaviour
    {
        public static readonly List<EnemyController> ActiveEnemies = new List<EnemyController>();

        [Header("Cấu hình Kéo thả Quái vật / Boss (Inspector / Prefab)")]
        [SerializeField] private MonsterDataAsset _monsterDataAsset;
        [SerializeField] private string _presetMonsterId = "slime";
        [SerializeField] private float _presetDifficultyScale = 1.0f;

        public MonsterDefinition Definition;
        public float CurrentHP;
        public float MaxHP;
        public float AttackScale { get; private set; } = 1.0f;
        public float ArmorScale { get; private set; } = 1.0f;
        public float EffectiveStrength => Definition != null ? Definition.Strength * AttackScale : 10f;
        public float EffectiveEndurance => Definition != null ? Definition.Endurance * ArmorScale : 0f;
        public bool IsDead;

        [SerializeField] private SpriteRenderer _spriteRenderer;
        [SerializeField] private SpriteAnimator _animator;
        [SerializeField] private Transform _hpBarFill;
        [SerializeField] private GameObject _hpBarRoot;
        private GameObject _burnVfxObj;
        private GameObject _freezeVfxObj;
        private bool _initializedByCode;

        private float _contactCooldown;
        private float _specialAttackTimer;
        private float _slowTimer;
        private float _slowRatio;
        private float _burnTimer;
        private float _burnTickTimer;
        private float _burnDps;
        private float _flashTimer;
        private Vector2 _knockbackVel;

        private float _chargeDurationTimer;
        private Vector2 _chargeDir;
        private bool _isEnraged;
        private float _bossRecovery;
        private float _bossWindup;
        private Vector2 _bossTarget;
        private int _bossCastIndex;
        private int _bossPatternStep;
        private string _lastHitWeaponId;
        private float _lastHitTime = -10f;

        public void SetInspectorMonsterConfig(MonsterDataAsset asset, string monsterId, SpriteRenderer sr, SpriteAnimator anim, GameObject hpRoot, Transform hpFill)
        {
            _monsterDataAsset = asset;
            _presetMonsterId = monsterId;
            _spriteRenderer = sr;
            _animator = anim;
            _hpBarRoot = hpRoot;
            _hpBarFill = hpFill;
        }

        private void Start()
        {
            if (!_initializedByCode && Application.isPlaying)
            {
                string id = (_monsterDataAsset != null && _monsterDataAsset.Data != null && !string.IsNullOrEmpty(_monsterDataAsset.Data.Id))
                    ? _monsterDataAsset.Data.Id
                    : _presetMonsterId;
                if (!GameDatabase.Monsters.TryGetValue(id, out MonsterDefinition def))
                {
                    def = (_monsterDataAsset != null && _monsterDataAsset.Data != null) ? _monsterDataAsset.Data : GameDatabase.Monsters["slime"];
                }

                int playerLv = PlayerController.Instance != null ? PlayerController.Instance.CurrentLevel : 1;
                GrindAndGloryManager.GetMonsterLevelScaling(playerLv, out float lvHp, out float lvAtk, out float lvArmor);
                InitializeEnemyRuntime(def, Mathf.Max(0.1f, _presetDifficultyScale * lvHp), lvAtk, lvArmor);
            }
        }

        public void InitializeEnemyRuntime(MonsterDefinition def, float difficultyScale = 1.0f, float attackScale = 1.0f, float armorScale = 1.0f)
        {
            _initializedByCode = true;
            Definition = def;
            AttackScale = Mathf.Max(0.35f, attackScale);
            ArmorScale = Mathf.Max(0.10f, armorScale);
            if (_spriteRenderer == null) _spriteRenderer = GetComponent<SpriteRenderer>();
            if (_spriteRenderer == null) _spriteRenderer = gameObject.AddComponent<SpriteRenderer>();
            _spriteRenderer.sortingOrder = MapEnvironmentBuilder.GetEntitySortingOrder(transform.position.y);

            if (_animator == null) _animator = GetComponent<SpriteAnimator>();
            if (_animator == null) _animator = gameObject.AddComponent<SpriteAnimator>();

            bool useSecondary = !string.IsNullOrEmpty(def.SecondaryAnimFolder) && UnityEngine.Random.value > 0.5f;
            string animFolder = useSecondary ? def.SecondaryAnimFolder : def.PrimaryAnimFolder;

            float ppu = def.Category == MonsterCategory.FinalBoss ? 48f :
                        (def.Category == MonsterCategory.MiniBoss ? 56f : 64f);
            _animator.Initialize(animFolder, ppu, 9f, false);

            MaxHP = def.MaxHP * difficultyScale;
            CurrentHP = MaxHP;
            _specialAttackTimer = def.Category == MonsterCategory.Regular ? UnityEngine.Random.Range(1.8f, 3.5f) : 1.0f;

            CreateWorldHealthBar(def.Category != MonsterCategory.Regular);
            if (!ActiveEnemies.Contains(this)) ActiveEnemies.Add(this);
        }

        public static EnemyController SpawnMonster(string monsterId, Vector2 position, float difficultyScale = 1.0f, float attackScale = 1.0f, float armorScale = 1.0f)
        {
            if (!GameDatabase.Monsters.TryGetValue(monsterId, out MonsterDefinition def))
            {
                def = GameDatabase.Monsters["slime"];
            }

            GameObject prefab = GameDatabase.GetMonsterPrefab(def.Id);
            GameObject go;
            EnemyController enemy;

            if (prefab != null)
            {
                go = Instantiate(prefab, new Vector3(position.x, position.y, 0f), Quaternion.identity);
                go.name = $"Enemy_{def.Id}";
                enemy = go.GetComponent<EnemyController>();
                if (enemy == null) enemy = go.AddComponent<EnemyController>();
            }
            else
            {
                go = new GameObject($"Enemy_{def.Id}");
                go.transform.position = new Vector3(position.x, position.y, 0f);
                enemy = go.AddComponent<EnemyController>();
            }

            enemy.InitializeEnemyRuntime(def, difficultyScale, attackScale, armorScale);
            return enemy;
        }

        private void CreateWorldHealthBar(bool isBoss)
        {
            if (_hpBarRoot == null)
            {
                Transform existing = transform.Find("HPBar");
                if (existing != null) _hpBarRoot = existing.gameObject;
            }
            if (_hpBarRoot != null)
            {
                if (_hpBarFill == null) _hpBarFill = _hpBarRoot.transform.Find("Fill");
                if (_hpBarFill != null) return;
            }

            _hpBarRoot = new GameObject("HPBar");
            _hpBarRoot.transform.SetParent(transform, false);
            float yOffset = isBoss ? -0.35f : -0.22f;
            float width = isBoss ? 1.8f : 0.85f;
            float height = isBoss ? 0.16f : 0.10f;
            _hpBarRoot.transform.localPosition = new Vector3(0f, yOffset, 0f);

            Sprite white = ResourceCache.GetWhiteSprite();

            GameObject bg = new GameObject("BG");
            bg.transform.SetParent(_hpBarRoot.transform, false);
            bg.transform.localScale = new Vector3(width, height, 1f);
            SpriteRenderer bgsr = bg.AddComponent<SpriteRenderer>();
            bgsr.sprite = white;
            bgsr.color = new Color(0.1f, 0.1f, 0.12f, 0.85f);
            bgsr.sortingOrder = 2000;

            GameObject fill = new GameObject("Fill");
            fill.transform.SetParent(_hpBarRoot.transform, false);
            fill.transform.localPosition = Vector3.zero;
            fill.transform.localScale = new Vector3(width, height * 0.8f, 1f);
            SpriteRenderer fsr = fill.AddComponent<SpriteRenderer>();
            fsr.sprite = white;
            fsr.color = isBoss ? new Color(0.95f, 0.2f, 0.25f, 1f) : new Color(0.9f, 0.3f, 0.2f, 0.95f);
            fsr.sortingOrder = 2001;

            _hpBarFill = fill.transform;
        }

        private void OnDestroy()
        {
            ActiveEnemies.Remove(this);
        }

        private void Update()
        {
            if (IsDead) return;
            if (GrindAndGloryManager.Instance == null || !GrindAndGloryManager.Instance.IsGameplayActive) return;

            PlayerController player = PlayerController.Instance;
            if (player == null || player.IsDead) return;

            float dt = Time.deltaTime;

            if (_contactCooldown > 0f) _contactCooldown -= dt;
            if (_slowTimer > 0f)
            {
                _slowTimer -= dt;
                if (_slowTimer <= 0f)
                {
                    _slowRatio = 0f;
                    if (_freezeVfxObj != null) _freezeVfxObj.SetActive(false);
                    UpdateTintColor();
                }
            }
            if (_burnTimer > 0f)
            {
                _burnTimer -= dt;
                _burnTickTimer -= dt;
                if (_burnTickTimer <= 0f)
                {
                    _burnTickTimer = 0.5f;
                    TakeWeaponDamage(Mathf.Max(2f, _burnDps * 0.5f), false, "burn", allowCrit: false);
                    if (IsDead) return;
                }
                if (_burnTimer <= 0f)
                {
                    if (_burnVfxObj != null) _burnVfxObj.SetActive(false);
                    UpdateTintColor();
                }
            }
            if (_flashTimer > 0f)
            {
                _flashTimer -= dt;
                if (_flashTimer <= 0f)
                {
                    UpdateTintColor();
                }
            }

            if (Definition.Category != MonsterCategory.Regular)
            {
                _specialAttackTimer -= dt;
                if (_bossWindup > 0f)
                {
                    _bossWindup -= dt;
                    if (_bossWindup <= 0f) ReleaseBossSkill();
                    return;
                }
                if (_bossRecovery > 0f)
                {
                    _bossRecovery -= dt;
                    if (_animator != null) _animator.Play("idle", true, false);
                    return;
                }
            }
            Vector2 myPos = transform.position;
            Vector2 pPos = player.transform.position;
            Vector2 toPlayer = pPos - myPos;
            float dist = toPlayer.magnitude;
            Vector2 dir = dist > 0.001f ? (toPlayer / dist) : Vector2.right;

            float speedMult = Mathf.Clamp(1.0f - _slowRatio, 0.25f, 1.0f);
            float baseSpeedFactor = Definition.Category == MonsterCategory.Regular ? 0.85f : (_isEnraged ? 1.32f : 1.05f);
            float moveSpeed = Definition.Speed * baseSpeedFactor * speedMult;
            if (Definition.Category != MonsterCategory.Regular)
            {
                moveSpeed = Mathf.Min(Definition.Speed * (_isEnraged ? 0.96f : 0.85f), player.BaseSpeedStat * (_isEnraged ? 0.94f : 0.85f)) * speedMult;
                if (dist < 0.95f) moveSpeed = 0f;
            }

            if (_chargeDurationTimer > 0f)
            {
                _chargeDurationTimer -= dt;
                dir = _chargeDir;
                moveSpeed *= Definition.Category == MonsterCategory.Regular ? 2.2f : 2.8f;
            }

            Vector2 desiredPos = myPos + dir * (moveSpeed * dt) + _knockbackVel * dt;
            _knockbackVel = Vector2.Lerp(_knockbackVel, Vector2.zero, dt * 10f);

            if (MapEnvironmentBuilder.Instance != null)
            {
                float radius = Definition.Category == MonsterCategory.Regular ? 0.35f : 0.55f;
                desiredPos = MapEnvironmentBuilder.Instance.ClampAndResolveMovement(desiredPos, radius);
            }

            transform.position = new Vector3(desiredPos.x, desiredPos.y, 0f);

            if (_spriteRenderer != null)
            {
                if (Mathf.Abs(dir.x) > 0.05f)
                {
                    _spriteRenderer.flipX = dir.x > 0f;
                }
                _spriteRenderer.sortingOrder = MapEnvironmentBuilder.GetEntitySortingOrder(desiredPos.y);
            }

            if (_animator != null && _chargeDurationTimer <= 0f)
            {
                _animator.Play("run", true, false);
            }

            float hitRange = Definition.Category == MonsterCategory.Regular ? 0.72f : 1.35f;
            if (dist <= hitRange && _contactCooldown <= 0f)
            {
                _contactCooldown = Definition.Category == MonsterCategory.Regular ? 0.75f : 0.55f;
                if (_animator != null) _animator.PlayOneShot("attack", "run");
                float contactStr = Definition.Category == MonsterCategory.Regular ? EffectiveStrength : EffectiveStrength * (_isEnraged ? 1.50f : 1.25f);
                player.TakeDamageFromMonster(contactStr, Definition.DisplayName, Definition.AppliesBurn, Definition.AppliesBleed);
            }

            if (Definition.Category == MonsterCategory.Regular) _specialAttackTimer -= dt;
            if (_specialAttackTimer <= 0f && dist <= 13.5f)
            {
                ExecuteSpecialPattern(player, dir, dist);
            }
        }

        private void ExecuteSpecialPattern(PlayerController player, Vector2 dirToPlayer, float dist)
        {
            if (Definition.Category != MonsterCategory.Regular)
            {
                _bossPatternStep++;
                float stagePace = Definition.Id == "boss_guardian_fire" || Definition.Id == "boss_herald_of_death" ? 0.35f
                    : Definition.Id == "boss_bone_gargoyle" || Definition.Id == "boss_grim_reaper" ? 0.2f : 0f;
                float cycle = Definition.Category == MonsterCategory.FinalBoss ? 2.2f : 2.6f;
                _specialAttackTimer = Mathf.Max(1.05f, cycle - stagePace - (_isEnraged ? 0.45f : 0f));

                // Luân phiên nhịp 1: Vòng Telegraph đại chiêu + Bắn đạn tỏa | Nhịp 2: Lao xung kích + Sóng chấn động + Triệu hồi
                if (_bossPatternStep % 2 == 1)
                {
                    _bossTarget = player.transform.position;
                    _bossWindup = _isEnraged ? 0.65f : 0.85f;
                    if (_animator != null) _animator.PlayOneShot("skill", "idle");
                    BossSkillZone.Spawn(this, _bossTarget, BossSkillRadius(), _bossWindup);
                    return;
                }
            }
            else
            {
                float baseCd = 4.0f;
                _specialAttackTimer = baseCd;
            }

            bool isBoss = Definition.Category != MonsterCategory.Regular;
            float bossDmg = EffectiveStrength * (_isEnraged ? 1.45f : 1.25f);

            if ((Definition.HasChargeAttack || isBoss) && dist > 1.6f && dist < 12.0f)
            {
                _chargeDir = dirToPlayer;
                _chargeDurationTimer = isBoss ? 0.55f : 0.45f;
                if (_animator != null) _animator.PlayOneShot("dash", "run");
                if (isBoss)
                {
                    FloatingTextPopup.Spawn(transform.position, _isEnraged ? "BẠO KÍCH CUỒNG NỘ!" : "XUNG KÍCH!", new Color(1f, 0.45f, 0.15f), 0.15f);
                }
            }

            if ((Definition.HasRangedAttack || isBoss) && dist < 12.5f)
            {
                if (_animator != null) _animator.PlayOneShot("attack", "run");
                int count = Definition.Category == MonsterCategory.FinalBoss ? (_isEnraged ? 8 : 5) :
                            (Definition.Category == MonsterCategory.MiniBoss ? (_isEnraged ? 5 : 3) : 1);
                float spreadStep = Definition.Category == MonsterCategory.FinalBoss && _isEnraged ? 45f : 18f;
                float baseAngle = Mathf.Atan2(dirToPlayer.y, dirToPlayer.x) * Mathf.Rad2Deg;
                for (int i = 0; i < count; i++)
                {
                    float offsetAngle = (i - (count - 1) * 0.5f) * spreadStep;
                    float rad = (baseAngle + offsetAngle) * Mathf.Deg2Rad;
                    Vector2 shootDir = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad));
                    CombatProjectile.SpawnEnemyProjectile(transform.position, shootDir, isBoss ? bossDmg : EffectiveStrength, Definition.AppliesBurn, Definition.AppliesBleed);
                }
            }

            if ((Definition.HasAoEAttack || isBoss) && dist < 5.2f)
            {
                if (_animator != null) _animator.PlayOneShot("skill", "run");
                float shockRadius = Definition.Category == MonsterCategory.FinalBoss ? (_isEnraged ? 4.0f : 3.4f) : 2.6f;
                CombatAoEEffect.SpawnBossShockwave(transform.position, shockRadius, bossDmg * 1.25f, Definition.AppliesBurn, Definition.AppliesBleed);
            }

            if ((Definition.SummonsMinions || (Definition.Category == MonsterCategory.FinalBoss && _isEnraged)) && ActiveEnemies.Count < 32)
            {
                string minionId = Definition.StagesAppearing != null && Definition.StagesAppearing.Length > 0 && Definition.StagesAppearing[0] == 1 ? "goblin" :
                                  (Definition.StagesAppearing != null && Definition.StagesAppearing.Length > 0 && Definition.StagesAppearing[0] == 2 ? "vampire_bat" : "lava_slime");
                for (int i = 0; i < 2; i++)
                {
                    Vector2 offset = UnityEngine.Random.insideUnitCircle.normalized * 2.4f;
                    SpawnMonster(minionId, (Vector2)transform.position + offset, 1.15f, 1.10f);
                }
                FloatingTextPopup.Spawn(transform.position, "TRIỆU HỒI HỘ VỆ!", new Color(1f, 0.35f, 0.2f), 0.16f);
            }
        }

        private float BossSkillRadius()
        {
            return Definition.Id == "boss_golem" ? 2.6f : Definition.Id == "boss_herald_of_death" ? 2.3f : 1.8f;
        }

        private void ReleaseBossSkill()
        {
            _bossRecovery = _isEnraged ? 0.65f : 0.85f;
            _bossCastIndex++;
            bool fire = Definition.Id == "boss_guardian_fire" || Definition.Id == "boss_herald_of_death";
            bool bleed = Definition.Id == "boss_bone_gargoyle" || Definition.Id == "boss_grim_reaper";
            int count = Definition.Id == "boss_herald_of_death" ? 12 : bleed ? 7 : 5;
            if (_isEnraged) count += 2;
            float angle = Mathf.Atan2(_bossTarget.y - transform.position.y, _bossTarget.x - transform.position.x) * Mathf.Rad2Deg;
            bool radial = _bossCastIndex % 2 == 0 && Definition.Category == MonsterCategory.FinalBoss;
            for (int i = 0; i < count; i++)
            {
                float degrees = radial ? angle + i * 360f / count : angle + (i - (count - 1) * 0.5f) * 16f;
                Vector2 direction = new Vector2(Mathf.Cos(degrees * Mathf.Deg2Rad), Mathf.Sin(degrees * Mathf.Deg2Rad));
                CombatProjectile.SpawnEnemyProjectile(transform.position, direction, EffectiveStrength * 1.15f, fire, bleed);
            }
        }

        public void ApplySlow(float slowPercent, float duration)
        {
            if (IsDead) return;
            float effectiveSlow = (Definition != null && Definition.Category != MonsterCategory.Regular)
                ? slowPercent * 0.50f
                : slowPercent;
            _slowRatio = Mathf.Clamp(Mathf.Max(_slowRatio, effectiveSlow), 0f, 0.65f);
            _slowTimer = Mathf.Max(_slowTimer, duration);

            if (_freezeVfxObj == null)
            {
                _freezeVfxObj = new GameObject("FreezingVFX");
                _freezeVfxObj.transform.SetParent(transform, false);
                _freezeVfxObj.transform.localPosition = new Vector3(0f, 0.38f, 0f);
                _freezeVfxObj.transform.localScale = Vector3.one * 0.85f;
                SpriteRenderer sr = _freezeVfxObj.AddComponent<SpriteRenderer>();
                sr.sprite = ResourceCache.GetSprite("Sprites/fx_ice_burst", 48f);
                sr.color = new Color(0.65f, 0.95f, 1f, 0.9f);
                sr.sortingOrder = 2200;
            }
            _freezeVfxObj.SetActive(true);
            UpdateTintColor();
        }

        public void ApplyBurn(float dps, float duration)
        {
            if (IsDead) return;
            _burnDps = Mathf.Max(_burnDps, dps);
            _burnTimer = Mathf.Max(_burnTimer, duration);
            if (_burnTickTimer <= 0f) _burnTickTimer = 0.5f;

            if (_burnVfxObj == null)
            {
                _burnVfxObj = new GameObject("BurnVFX");
                _burnVfxObj.transform.SetParent(transform, false);
                _burnVfxObj.transform.localPosition = new Vector3(0f, 0.5f, 0f);
                _burnVfxObj.transform.localScale = Vector3.one * 0.75f;
                SpriteRenderer sr = _burnVfxObj.AddComponent<SpriteRenderer>();
                sr.sortingOrder = 2205;
                SpriteAnimator anim = _burnVfxObj.AddComponent<SpriteAnimator>();
                anim.Initialize("burn", 64f, 12f, false, true, "attack");
            }
            _burnVfxObj.SetActive(true);
            UpdateTintColor();
        }

        public void ApplyKnockback(Vector2 impulse)
        {
            float resist = Definition.Category == MonsterCategory.FinalBoss ? 0.25f :
                           (Definition.Category == MonsterCategory.MiniBoss ? 0.5f : 1.0f);
            _knockbackVel += impulse * resist;
        }

        /// <summary>
        /// Hệ số sát thương nhận vào theo Giáp của quái (EffectiveEndurance = Endurance * ArmorScale):
        /// - Ở các Level đầu (ArmorScale &lt; 1.0), giáp quái giảm mạnh và quái mềm hơn để người chơi dễ thở với vũ khí Lv.1.
        /// - Từ Level 5+ (ArmorScale &gt;= 1.0), chỉ số Endurance của quái phát huy tác dụng giảm sát thương rõ rệt.
        /// </summary>
        public float GetArmorDamageMultiplier()
        {
            if (Definition == null) return 1.0f;

            if (Definition.Category == MonsterCategory.Regular)
            {
                float endMitigation = 100f / (100f + EffectiveEndurance * 1.4f);
                if (ArmorScale < 1.0f)
                {
                    float earlySoftnessBonus = Mathf.Lerp(1.14f, 1.0f, Mathf.Clamp01(ArmorScale));
                    return endMitigation * earlySoftnessBonus;
                }
                return endMitigation;
            }

            float baseBossMult = Definition.Category == MonsterCategory.FinalBoss ? 0.45f : 0.55f;
            if (ArmorScale < 1.0f)
            {
                return Mathf.Lerp(0.75f, baseBossMult, Mathf.Clamp01(ArmorScale));
            }
            float extraArmor = Mathf.Max(0f, ArmorScale - 1.0f) * 0.12f;
            return Mathf.Max(0.38f, baseBossMult - extraArmor);
        }

        public void TakeWeaponDamage(float rawWeaponDamage, bool isCritOrHeavy = false, string sourceWeaponId = null, bool allowCrit = true)
        {
            if (IsDead) return;

            bool isCritical = allowCrit && Application.isPlaying && UnityEngine.Random.value < 0.10f;
            float critMult = isCritical ? 1.4f : 1.0f;

            float armorMult = GetArmorDamageMultiplier();

            float multiHitMult = 1.0f;
            if (Application.isPlaying && !string.IsNullOrEmpty(sourceWeaponId))
            {
                if (sourceWeaponId == _lastHitWeaponId && (Time.time - _lastHitTime) < 0.12f)
                {
                    multiHitMult = 0.55f;
                }
                else
                {
                    _lastHitWeaponId = sourceWeaponId;
                    _lastHitTime = Time.time;
                }
            }

            float finalDamage = Mathf.Max(1f, rawWeaponDamage * armorMult * critMult * multiHitMult);
            CurrentHP -= finalDamage;

            if (GrindAndGloryManager.Instance != null)
            {
                GrindAndGloryManager.Instance.RecordDamageDealt(sourceWeaponId, finalDamage, isCritical);
            }

            if (!_isEnraged && Definition.Category != MonsterCategory.Regular && CurrentHP > 0f && CurrentHP <= MaxHP * 0.5f)
            {
                _isEnraged = true;
                _specialAttackTimer = 0.2f;
                FloatingTextPopup.Spawn(transform.position + Vector3.up * 0.4f, "BOSS CUỒNG NỘ!", new Color(1f, 0.25f, 0.25f), 0.18f);
                if (GrindAndGloryManager.Instance != null)
                {
                    GrindAndGloryManager.Instance.TriggerCameraShake(0.24f, 0.24f);
                    GrindAndGloryManager.Instance.ShowBannerMessage($"CẢNH BÁO: {Definition.DisplayName} ĐÃ VÀO TRẠNG THÁI CUỒNG NỘ (<50% HP)!\nTốc độ di chuyển, sát thương và tần suất tung chiêu tăng mạnh!");
                }
            }

            Color popCol = isCritical
                ? new Color(1f, 0.90f, 0.15f)
                : (isCritOrHeavy ? new Color(1f, 0.78f, 0.35f) : Color.white);
            string popText = isCritical
                ? $"{Mathf.RoundToInt(finalDamage)}!"
                : Mathf.RoundToInt(finalDamage).ToString();
            float popSize = isCritical ? 0.19f : (isCritOrHeavy ? 0.16f : 0.13f);
            FloatingTextPopup.Spawn(transform.position, popText, popCol, popSize);

            if (_hpBarFill != null)
            {
                float ratio = Mathf.Clamp01(CurrentHP / Mathf.Max(1f, MaxHP));
                float baseW = Definition.Category == MonsterCategory.Regular ? 0.85f : 1.8f;
                _hpBarFill.localScale = new Vector3(baseW * ratio, _hpBarFill.localScale.y, 1f);
                _hpBarFill.localPosition = new Vector3(-baseW * (1f - ratio) * 0.5f, 0f, 0f);
            }

            _flashTimer = 0.09f;
            if (_spriteRenderer != null)
            {
                _spriteRenderer.color = new Color(1f, 0.45f, 0.45f, 1f);
            }

            if (CurrentHP <= 0f)
            {
                Die();
            }
            else if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlaySfx("sfx_hit", 0.45f);
            }
        }

        private void UpdateTintColor()
        {
            if (_spriteRenderer == null) return;
            if (_slowTimer > 0f)
            {
                _spriteRenderer.color = new Color(0.55f, 0.85f, 1f, 1f);
            }
            else if (_burnTimer > 0f)
            {
                _spriteRenderer.color = new Color(1f, 0.72f, 0.45f, 1f);
            }
            else
            {
                _spriteRenderer.color = Color.white;
            }
        }

        private static int CountActiveHealingDropsOnMap()
        {
            int count = 0;
            var list = DropItemController.ActiveDrops;
            for (int i = 0; i < list.Count; i++)
            {
                var d = list[i];
                if (d != null && (d.ItemType == DropItemType.RedBall || d.ItemType == DropItemType.ItemEgg))
                {
                    count++;
                }
            }
            return count;
        }

        private void Die()
        {
            if (IsDead) return;
            IsDead = true;
            ActiveEnemies.Remove(this);

            if (_hpBarRoot != null) Destroy(_hpBarRoot);
            if (_burnVfxObj != null) Destroy(_burnVfxObj);
            if (_freezeVfxObj != null) Destroy(_freezeVfxObj);
            if (_animator != null) _animator.Play("die", false, true);

            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlaySfx("sfx_kill", 0.65f);
            }

            Vector2 pos = transform.position;
            if (Definition.Category == MonsterCategory.Regular)
            {
                DropItemController.SpawnDrop(pos, DropItemType.EnergyCapsule, Definition.ExpReward, Definition.GoldReward);
                if (CountActiveHealingDropsOnMap() < 3)
                {
                    float roll = UnityEngine.Random.value;
                    if (roll < 0.022f)
                    {
                        DropItemController.SpawnDrop(pos, DropItemType.RedBall, 0, 0);
                    }
                    else if (roll < 0.028f)
                    {
                        DropItemController.SpawnDrop(pos, DropItemType.ItemEgg, 0, 0);
                    }
                }
            }
            else if (Definition.Category == MonsterCategory.MiniBoss)
            {
                DropItemController.SpawnDrop(pos, DropItemType.EnergyCapsule, Definition.ExpReward, Definition.GoldReward);
                DropItemController.SpawnDrop(pos + Vector2.right * 0.5f, DropItemType.ItemEgg, 0, 0);
                DropItemController.SpawnDrop(pos + Vector2.up * 0.4f, DropItemType.ItemBox, 0, Definition.GoldReward);
            }
            else if (Definition.Category == MonsterCategory.FinalBoss)
            {
                DropItemController.SpawnDrop(pos, DropItemType.EnergyCapsule, Definition.ExpReward, Definition.GoldReward);
            }

            if (GrindAndGloryManager.Instance != null)
            {
                GrindAndGloryManager.Instance.OnMonsterKilled(this);
            }

            Destroy(gameObject, 0.38f);
        }
    }
}
