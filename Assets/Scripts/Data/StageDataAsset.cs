using UnityEngine;

namespace GrindAndGlory
{
    [CreateAssetMenu(fileName = "StageData", menuName = "Grind and Glory/5. Stage Data (Màn Chơi)")]
    public class StageDataAsset : ScriptableObject
    {
        [Header("Bản đồ Prefab, Ảnh xem trước & Nhạc nền")]
        public Sprite PreviewSpriteAsset;
        public GameObject StageMapPrefab;
        public AudioClip BgmClip;

        [Header("Thông số Màn chơi & Mốc gọi Boss")]
        public StageDefinition Data = new StageDefinition();
    }
}
