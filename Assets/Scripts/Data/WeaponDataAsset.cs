using UnityEngine;

namespace GrindAndGlory
{
    [CreateAssetMenu(fileName = "WeaponData", menuName = "Grind and Glory/2. Weapon Data (Vũ Khí)")]
    public class WeaponDataAsset : ScriptableObject
    {
        [Header("Icon Hiển thị")]
        public Sprite IconSpriteAsset;

        [Header("Thông số Vũ khí & Cấp độ")]
        public WeaponDefinition Data = new WeaponDefinition();
    }
}
