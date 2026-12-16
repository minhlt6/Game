using System;
using System.Collections.Generic;
using UnityEngine;

namespace GrindAndGlory
{
    public enum HeroId
    {
        Mercy = 0,
        Inirius = 1,
        Eni = 2
    }

    public enum WeaponType
    {
        MainPhysical = 0,
        MainMagic = 1,
        SubPhysical = 2,
        SubMagic = 3
    }

    public enum MonsterCategory
    {
        Regular = 1,
        MiniBoss = 2,
        FinalBoss = 3
    }

    [Serializable]
    public class HeroDefinition
    {
        public HeroId Id;
        public string CodeName;
        public string AssetFolder;
        public string PortraitSprite;
        public string DisplayName;
        public string RoleTitle;
        public string LoreDescription;
        public string StartingWeaponId;

        public float BaseHP;
        public float HPPerLevel;

        public float BaseAttack;
        public float AttackPerLevel;
        public string AttackStatLabel;

        public float BaseEndurance;
        public float EndurancePerLevel;

        public float BaseSpeed;
        public float SpeedPerLevel;

        public string ProgressionSummary;
    }

    [Serializable]
    public class WeaponDefinition
    {
        public string Id;
        public string DisplayName;
        public WeaponType Category;
        public string IconSprite;
        public string EffectAnimFolder;
        public string Description;
        public string LevelUpNote;

        public float BaseDamage;
        public float BaseCooldown;
        public float DamageBonusPerLevel;
        public float RangeOrRadiusBonusPerLevel;
        public int ExtraProjectilesPerLevel;
        public float CooldownReductionPerLevel;
        public float SlowPercentBase;
        public float SlowPercentPerLevel;
        public bool IsContinuousAura;
    }

    [Serializable]
    public class PassiveSkillDefinition
    {
        public string Id;
        public string DisplayName;
        public string IconSprite;
        public string DescriptionLv1;
        public string DescriptionLv2;
        public int MaxLevel = 2;
    }

    [Serializable]
    public class MonsterDefinition
    {
        public string Id;
        public string DisplayName;
        public string PrimaryAnimFolder;
        public string SecondaryAnimFolder;
        public string PortraitSprite;
        public MonsterCategory Category;
        public int[] StagesAppearing;
        public float MaxHP;
        public float Strength;
        public float Endurance;
        public float Speed;
        public int ExpReward;
        public int GoldReward;
        public string AttackPatternDescription;
        public bool HasRangedAttack;
        public bool HasChargeAttack;
        public bool HasAoEAttack;
        public bool AppliesBurn;
        public bool AppliesBleed;
        public bool SummonsMinions;
        public int SpawnKillThreshold;
    }

    [Serializable]
    public class StageDefinition
    {
        public int StageNumber;
        public string ChapterCode;
        public string Title;
        public string Subtitle;
        public string LoreDescription;
        public string PreviewSprite;
        public string GroundSprite;
        public string PathSprite;
        public string BgmTrack;
        public int MiniBossKillsRequired;
        public int FinalBossKillsRequired;
        public string MiniBossId;
        public string FinalBossId;
        public string[] RegularMonsterIds;
        public Color AmbientTint;

        [Header("Cấu hình Nhịp sinh Quái (Chỉnh trực tiếp trên Inspector)")]
        public float InitialSpawnInterval = 1.35f;
        public float MinSpawnInterval = 0.55f;
        public int BaseMaxRegularEnemies = 12;
        public int PeakMaxRegularEnemies = 31;
        public float SpawnRampDurationSeconds = 180f;
    }

    /// <summary>
    /// Cơ sở dữ liệu trung tâm đồng bộ trực tiếp 100% từ MasterGameDatabase.asset & 33 tệp ScriptableObject (Assets/Data/*),
    /// kết hợp các công thức toán học cân bằng chiến đấu và tra cứu Prefab / Sprite / Audio kéo thả.
    /// </summary>
    public static class GameDatabase
    {
        private static readonly List<HeroDefinition> _heroes = new List<HeroDefinition>();
        private static readonly Dictionary<string, WeaponDefinition> _weapons = new Dictionary<string, WeaponDefinition>();
        private static readonly Dictionary<string, PassiveSkillDefinition> _passiveSkills = new Dictionary<string, PassiveSkillDefinition>();
        private static readonly Dictionary<string, MonsterDefinition> _monsters = new Dictionary<string, MonsterDefinition>();
        private static readonly List<StageDefinition> _stages = new List<StageDefinition>();

        private static GameDatabaseAsset _activeDatabaseAsset;
        private static bool _hasSyncedDefaultAsset;

        public static List<HeroDefinition> Heroes { get { EnsureSynced(); return _heroes; } }
        public static Dictionary<string, WeaponDefinition> Weapons { get { EnsureSynced(); return _weapons; } }
        public static Dictionary<string, PassiveSkillDefinition> PassiveSkills { get { EnsureSynced(); return _passiveSkills; } }
        public static Dictionary<string, MonsterDefinition> Monsters { get { EnsureSynced(); return _monsters; } }
        public static List<StageDefinition> Stages { get { EnsureSynced(); return _stages; } }

        public static GameDatabaseAsset ActiveDatabaseAsset
        {
            get
            {
                EnsureSynced();
                return _activeDatabaseAsset;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticCache()
        {
            _activeDatabaseAsset = null;
            _hasSyncedDefaultAsset = false;
        }

        private static void EnsureSynced()
        {
            if (!_hasSyncedDefaultAsset || _activeDatabaseAsset == null || _heroes.Count == 0)
            {
                SyncFromDatabaseAsset(null);
            }
        }

        /// <summary>
        /// Đồng bộ toàn bộ thông số từ MasterGameDatabase (ScriptableObject trên Inspector) vào bộ nhớ runtime.
        /// Khi chỉnh sửa bất kỳ file .asset nào trên Inspector, trò chơi sẽ nhận ngay thông số mới.
        /// </summary>
        public static void SyncFromDatabaseAsset(GameDatabaseAsset customAsset = null)
        {
            _hasSyncedDefaultAsset = true;
            GameDatabaseAsset db = customAsset != null
                ? customAsset
                : Resources.Load<GameDatabaseAsset>("Database/MasterGameDatabase");

            if (db == null) return;
            _activeDatabaseAsset = db;

            if (db.Heroes != null && db.Heroes.Count > 0)
            {
                _heroes.Clear();
                foreach (var h in db.Heroes)
                {
                    if (h != null && h.Data != null) _heroes.Add(h.Data);
                }
            }

            if (db.Weapons != null && db.Weapons.Count > 0)
            {
                _weapons.Clear();
                foreach (var w in db.Weapons)
                {
                    if (w != null && w.Data != null && !string.IsNullOrEmpty(w.Data.Id))
                    {
                        _weapons[w.Data.Id] = w.Data;
                    }
                }
            }

            if (db.PassiveSkills != null && db.PassiveSkills.Count > 0)
            {
                _passiveSkills.Clear();
                foreach (var p in db.PassiveSkills)
                {
                    if (p != null && p.Data != null && !string.IsNullOrEmpty(p.Data.Id))
                    {
                        _passiveSkills[p.Data.Id] = p.Data;
                    }
                }
            }

            if (db.Monsters != null && db.Monsters.Count > 0)
            {
                _monsters.Clear();
                foreach (var m in db.Monsters)
                {
                    if (m != null && m.Data != null && !string.IsNullOrEmpty(m.Data.Id))
                    {
                        _monsters[m.Data.Id] = m.Data;
                    }
                }
            }

            if (db.Stages != null && db.Stages.Count > 0)
            {
                _stages.Clear();
                foreach (var s in db.Stages)
                {
                    if (s != null && s.Data != null) _stages.Add(s.Data);
                }
            }
        }

        /// <summary>
        /// Công thức tính sát thương Vũ khí chính / Vũ khí phụ:
        /// Sát thương = (Base Vũ khí + ATK Nhân vật * 0.80) * (1 + 0.14 * (Cấp Vũ khí - 1)) * Hệ số Cường Lực (+12% / +24%)
        /// </summary>
        public static float CalculateWeaponDamage(float weaponBaseStat, float heroStrengthOrMagic, int weaponLevel, int cuongLucSkillLevel)
        {
            int effectiveLevel = Mathf.Max(1, weaponLevel);
            float cuongLucMultiplier = 1.0f + 0.12f * Mathf.Max(0, cuongLucSkillLevel);

            return (weaponBaseStat + heroStrengthOrMagic * 0.80f) * (1.0f + 0.14f * (effectiveLevel - 1)) * cuongLucMultiplier;
        }

        /// <summary>
        /// Công thức tính sát thương nhân vật nhận vào (có sàn xuyên giáp tối thiểu 30%):
        /// Sát thương nhận vào = Max(1, Max(MonsterStrength * 0.30, MonsterStrength - Endurance * 0.55))
        /// </summary>
        public static float CalculateDamageTaken(float monsterStrength, float heroEndurance)
        {
            float armorReduced = monsterStrength - (heroEndurance * 0.55f);
            float armorPenFloor = monsterStrength * 0.30f;
            return Mathf.Max(1.0f, Mathf.Max(armorPenFloor, armorReduced));
        }

        /// <summary>
        /// Các mốc EXP tích lũy cần có để nhân vật lên cấp:
        /// - Level 1 - 5: 45 EXP/cấp (45, 90, 135, 180, 225)
        /// - Level 5 - 10: 95 EXP/cấp (320, 415, 510, 605, 700)
        /// - Level 10 - 15: 160 EXP/cấp (860, 1020, 1180, 1340, 1500)
        /// - Level 15 - 30+: 250 EXP/cấp (1750 .. 5250)
        /// </summary>
        public static int GetCumulativeExpThreshold(int milestoneIndex)
        {
            if (milestoneIndex <= 0) return 0;
            if (milestoneIndex <= 5) return milestoneIndex * 45;
            if (milestoneIndex <= 10) return 225 + (milestoneIndex - 5) * 95;
            if (milestoneIndex <= 15) return 700 + (milestoneIndex - 10) * 160;
            return 1500 + (milestoneIndex - 15) * 250;
        }

        public static int GetIncrementalExpForLevel(int currentLevel)
        {
            int idx = Mathf.Max(1, currentLevel);
            return GetCumulativeExpThreshold(idx) - GetCumulativeExpThreshold(idx - 1);
        }

        public static HeroDefinition GetHero(HeroId id)
        {
            EnsureSynced();
            foreach (var h in _heroes)
            {
                if (h.Id == id) return h;
            }
            return _heroes.Count > 0 ? _heroes[0] : null;
        }

        public static StageDefinition GetStage(int stageNumber)
        {
            EnsureSynced();
            foreach (var s in _stages)
            {
                if (s.StageNumber == stageNumber) return s;
            }
            return _stages.Count > 0 ? _stages[0] : null;
        }

        // ==================== TRA CỨU PREFAB, SPRITE & AUDIO KÉO THẢ ====================
        public static GameObject GetHeroPrefab(HeroId id)
        {
            var db = ActiveDatabaseAsset;
            if (db != null && db.Heroes != null)
            {
                foreach (var h in db.Heroes)
                {
                    if (h != null && h.Data != null && h.Data.Id == id && h.HeroPrefab != null)
                        return h.HeroPrefab;
                }
            }
            return null;
        }

        public static GameObject GetMonsterPrefab(string monsterId)
        {
            var db = ActiveDatabaseAsset;
            if (db != null && db.Monsters != null)
            {
                foreach (var m in db.Monsters)
                {
                    if (m != null && m.Data != null && m.Data.Id == monsterId && m.MonsterPrefab != null)
                        return m.MonsterPrefab;
                }
            }
            return null;
        }

        public static GameObject GetStageMapPrefab(int stageNumber)
        {
            var db = ActiveDatabaseAsset;
            if (db != null && db.Stages != null)
            {
                foreach (var s in db.Stages)
                {
                    if (s != null && s.Data != null && s.Data.StageNumber == stageNumber && s.StageMapPrefab != null)
                        return s.StageMapPrefab;
                }
            }
            return null;
        }

        public static GameObject GetDropPrefab(DropItemType type)
        {
            var db = ActiveDatabaseAsset;
            if (db == null) return null;
            switch (type)
            {
                case DropItemType.EnergyCapsule: return db.EnergyCapsulePrefab;
                case DropItemType.RedBall: return db.RedBallPrefab;
                case DropItemType.ItemEgg: return db.ItemEggPrefab;
                case DropItemType.ItemBox: return db.ItemBoxPrefab;
                default: return null;
            }
        }

        public static Sprite GetHeroPortraitSprite(HeroId id)
        {
            var db = ActiveDatabaseAsset;
            if (db != null && db.Heroes != null)
            {
                foreach (var h in db.Heroes)
                {
                    if (h != null && h.Data != null && h.Data.Id == id && h.PortraitSpriteAsset != null)
                        return h.PortraitSpriteAsset;
                }
            }
            HeroDefinition def = GetHero(id);
            return def != null ? ResourceCache.GetSprite(def.PortraitSprite, 64f) : null;
        }

        public static Sprite GetWeaponIconSprite(string weaponId, float fallbackPpu = 64f)
        {
            if (string.IsNullOrEmpty(weaponId)) return null;
            var db = ActiveDatabaseAsset;
            if (db != null && db.Weapons != null)
            {
                foreach (var w in db.Weapons)
                {
                    if (w != null && w.Data != null && w.Data.Id == weaponId && w.IconSpriteAsset != null)
                        return w.IconSpriteAsset;
                }
            }
            return Weapons.TryGetValue(weaponId, out WeaponDefinition def)
                ? ResourceCache.GetSprite(def.IconSprite, fallbackPpu)
                : null;
        }

        public static Sprite GetPassiveIconSprite(string passiveId)
        {
            if (string.IsNullOrEmpty(passiveId)) return null;
            var db = ActiveDatabaseAsset;
            if (db != null && db.PassiveSkills != null)
            {
                foreach (var p in db.PassiveSkills)
                {
                    if (p != null && p.Data != null && p.Data.Id == passiveId && p.IconSpriteAsset != null)
                        return p.IconSpriteAsset;
                }
            }
            return PassiveSkills.TryGetValue(passiveId, out PassiveSkillDefinition def)
                ? ResourceCache.GetSprite(def.IconSprite, 64f)
                : null;
        }

        public static Sprite GetMonsterPortraitSprite(string monsterId)
        {
            if (string.IsNullOrEmpty(monsterId)) return null;
            var db = ActiveDatabaseAsset;
            if (db != null && db.Monsters != null)
            {
                foreach (var m in db.Monsters)
                {
                    if (m != null && m.Data != null && m.Data.Id == monsterId && m.PortraitSpriteAsset != null)
                        return m.PortraitSpriteAsset;
                }
            }
            return Monsters.TryGetValue(monsterId, out MonsterDefinition def)
                ? ResourceCache.GetSprite(def.PortraitSprite, 64f)
                : null;
        }

        public static Sprite GetStagePreviewSprite(int stageNumber)
        {
            var db = ActiveDatabaseAsset;
            if (db != null && db.Stages != null)
            {
                foreach (var s in db.Stages)
                {
                    if (s != null && s.Data != null && s.Data.StageNumber == stageNumber && s.PreviewSpriteAsset != null)
                        return s.PreviewSpriteAsset;
                }
            }
            StageDefinition def = GetStage(stageNumber);
            return def != null ? ResourceCache.GetSprite(def.PreviewSprite, 64f) : null;
        }

        public static AudioClip GetStageBgmClip(int stageNumber)
        {
            var db = ActiveDatabaseAsset;
            if (db != null && db.Stages != null)
            {
                foreach (var s in db.Stages)
                {
                    if (s != null && s.Data != null && s.Data.StageNumber == stageNumber && s.BgmClip != null)
                        return s.BgmClip;
                }
            }
            return null;
        }

        public static GameObject GetUICanvasPrefab(UISceneScope scope)
        {
            var db = ActiveDatabaseAsset;
            if (db == null) return null;
            switch (scope)
            {
                case UISceneScope.MenuOnly:
                    return db.MenuUICanvasPrefab != null ? db.MenuUICanvasPrefab : db.MasterUICanvasPrefab;
                case UISceneScope.GameplayOnly:
                    return db.GameplayUICanvasPrefab != null ? db.GameplayUICanvasPrefab : db.MasterUICanvasPrefab;
                case UISceneScope.GameOverOnly:
                    return db.GameOverUICanvasPrefab != null ? db.GameOverUICanvasPrefab : db.MasterUICanvasPrefab;
                default:
                    return db.MasterUICanvasPrefab;
            }
        }

        public static GameObject GetEventSystemPrefab() => ActiveDatabaseAsset != null ? ActiveDatabaseAsset.EventSystemPrefab : null;
        public static GameObject GetOffscreenIndicatorPrefab() => ActiveDatabaseAsset != null ? ActiveDatabaseAsset.OffscreenIndicatorUIPrefab : null;
        public static GameObject GetFloatingTextPopupPrefab() => ActiveDatabaseAsset != null ? ActiveDatabaseAsset.FloatingTextPopupPrefab : null;
        public static GameObject GetMouseCrosshairPrefab() => ActiveDatabaseAsset != null ? ActiveDatabaseAsset.MouseCrosshairPrefab : null;
        public static GameObject GetMountedWeaponsRootPrefab() => ActiveDatabaseAsset != null ? ActiveDatabaseAsset.MountedWeaponsRootPrefab : null;
        public static GameObject GetBossSkillZonePrefab() => ActiveDatabaseAsset != null ? ActiveDatabaseAsset.BossSkillZonePrefab : null;
        public static GameObject GetCombatProjectilePrefab() => ActiveDatabaseAsset != null ? ActiveDatabaseAsset.CombatProjectilePrefab : null;
        public static GameObject GetCombatAoEEffectPrefab() => ActiveDatabaseAsset != null ? ActiveDatabaseAsset.CombatAoEEffectPrefab : null;
        public static GameObject GetDashEchoPrefab() => ActiveDatabaseAsset != null ? ActiveDatabaseAsset.DashEchoPrefab : null;
    }
}
