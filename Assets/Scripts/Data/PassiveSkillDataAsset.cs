using UnityEngine;

namespace GrindAndGlory
{
    [CreateAssetMenu(fileName = "PassiveSkillData", menuName = "Grind and Glory/3. Passive Skill Data (Nội Tại)")]
    public class PassiveSkillDataAsset : ScriptableObject
    {
        [Header("Icon Hiển thị")]
        public Sprite IconSpriteAsset;

        [Header("Thông số Kỹ năng Nội tại")]
        public PassiveSkillDefinition Data = new PassiveSkillDefinition();
    }
}
