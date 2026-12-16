using System.Collections.Generic;
using UnityEngine;

namespace GrindAndGlory
{
    [CreateAssetMenu(fileName = "MasterGameDatabase", menuName = "Grind and Glory/0. Master Game Database")]
    public class GameDatabaseAsset : ScriptableObject
    {
        [Header("1. Danh sách 3 Anh hùng (ScriptableObject)")]
        public List<HeroDataAsset> Heroes = new List<HeroDataAsset>();

        [Header("2. Danh sách 9 Vũ khí (ScriptableObject)")]
        public List<WeaponDataAsset> Weapons = new List<WeaponDataAsset>();

        [Header("3. Danh sách 5 Kỹ năng Nội tại (ScriptableObject)")]
        public List<PassiveSkillDataAsset> PassiveSkills = new List<PassiveSkillDataAsset>();

        [Header("4. Danh sách 13 Quái thường & Boss (ScriptableObject)")]
        public List<MonsterDataAsset> Monsters = new List<MonsterDataAsset>();

        [Header("5. Danh sách 3 Màn chơi (ScriptableObject)")]
        public List<StageDataAsset> Stages = new List<StageDataAsset>();

        [Header("6. Prefab Vật phẩm rơi (Kéo thả trên Inspector)")]
        public GameObject EnergyCapsulePrefab;
        public GameObject RedBallPrefab;
        public GameObject ItemEggPrefab;
        public GameObject ItemBoxPrefab;

        [Header("7. Prefab Giao diện uGUI Kéo Thả (Canvas, Ô Trang bị, Chỉ báo, EventSystem)")]
        public GameObject MenuUICanvasPrefab;
        public GameObject GameplayUICanvasPrefab;
        public GameObject GameOverUICanvasPrefab;
        public GameObject MasterUICanvasPrefab;
        public GameObject EventSystemPrefab;
        public GameObject WeaponSlotUIPrefab;
        public GameObject PassiveSlotUIPrefab;
        public GameObject OffscreenIndicatorUIPrefab;

        [Header("8. Prefab HUD Thế giới & Hiệu ứng Chiến đấu (VFX / Đạn đạo / Tâm ngắm)")]
        public GameObject FloatingTextPopupPrefab;
        public GameObject MouseCrosshairPrefab;
        public GameObject MountedWeaponsRootPrefab;
        public GameObject BossSkillZonePrefab;
        public GameObject CombatProjectilePrefab;
        public GameObject CombatAoEEffectPrefab;
        public GameObject DashEchoPrefab;
    }
}
