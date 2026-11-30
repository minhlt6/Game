using UnityEngine;

namespace GrindAndGlory
{
    [CreateAssetMenu(fileName = "MonsterData", menuName = "Grind and Glory/4. Monster or Boss Data (Quái & Boss)")]
    public class MonsterDataAsset : ScriptableObject
    {
        [Header("Hiển thị & Prefab Kéo Thả")]
        public Sprite PortraitSpriteAsset;
        public GameObject MonsterPrefab;

        [Header("Thông số Quái vật / Boss")]
        public MonsterDefinition Data = new MonsterDefinition();
    }
}
