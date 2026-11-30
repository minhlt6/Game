using UnityEngine;

namespace GrindAndGlory
{
    [CreateAssetMenu(fileName = "HeroData", menuName = "Grind and Glory/1. Hero Data (Anh Hùng)")]
    public class HeroDataAsset : ScriptableObject
    {
        [Header("Hiển thị & Prefab Kéo Thả")]
        public Sprite PortraitSpriteAsset;
        public GameObject HeroPrefab;

        [Header("Thông số Chỉ số & Tăng trưởng")]
        public HeroDefinition Data = new HeroDefinition();
    }
}
