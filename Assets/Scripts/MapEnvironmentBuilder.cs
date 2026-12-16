using System.Collections.Generic;
using UnityEngine;

namespace GrindAndGlory
{
    public struct MapObstacle
    {
        public Vector2 Position;
        public float Radius;
        public GameObject VisualObject;
    }

    public class MapEnvironmentBuilder : MonoBehaviour
    {
        public static MapEnvironmentBuilder Instance { get; private set; }

        [Header("1. Giới hạn Vùng Di chuyển Đấu trường")]
        public Rect PlayableBounds = new Rect(-24f, -16f, 48f, 32f);

        [Header("2. Kéo thả Prefab Bản đồ 3 Màn chơi (Grid + Tilemap + Vật cản)")]
        [SerializeField] private GameObject[] _stageMapPrefabs = new GameObject[3];

        [Header("3. Tham chiếu Bản đồ Đang Hiển thị trên Scene")]
        [SerializeField] private GameObject _mapRoot;
        [SerializeField] private int _currentBuiltStageNumber = 0;
        [SerializeField] private Transform _playerSpawnPoint;

        public readonly List<MapObstacle> Obstacles = new List<MapObstacle>();

        public GameObject ActiveMapRoot => _mapRoot;
        public Transform PlayerSpawnPoint => _playerSpawnPoint;

        private void Awake()
        {
            Instance = this;
            if (_mapRoot != null)
            {
                RefreshObstaclesFromHierarchy(_mapRoot);
            }
        }

        private void OnEnable()
        {
            Instance = this;
        }

        public Vector2 GetPlayerSpawnPosition()
        {
            if (_playerSpawnPoint != null)
            {
                return _playerSpawnPoint.position;
            }
            if (_mapRoot != null)
            {
                Transform sp = FindSpawnPointInMap(_mapRoot);
                if (sp != null)
                {
                    _playerSpawnPoint = sp;
                    return sp.position;
                }
            }
            return Vector2.zero;
        }

        private static Transform FindSpawnPointInMap(GameObject root)
        {
            if (root == null) return null;
            Transform t = root.transform.Find("PlayerSpawnPoint");
            return t;
        }

        /// <summary>
        /// Tính sortingOrder chuẩn cho mọi thực thể (Nhân vật, Quái vật, Chướng ngại vật, Vật phẩm rơi)
        /// Đảm bảo luôn nằm trong dải [200..800], cao hơn hẳn mặt đất (-10000) và vòng Hào quang (-500).
        /// </summary>
        public static int GetEntitySortingOrder(float worldY, int offset = 0)
        {
            return 500 + Mathf.RoundToInt(-worldY * 12f) + offset;
        }

        public void BuildStageMap(int stageNumber, bool forceReloadFromPrefab = false)
        {
            Instance = this;
            stageNumber = Mathf.Clamp(stageNumber, 1, 3);

            // 1. Nếu trên Scene ĐÃ CÓ SẴN bản đồ của đúng màn này (người dùng đã kéo thả chỉnh cây cối / tô Tilemap),
            // giữ nguyên bản đồ trên Scene để bảo toàn 100% chỉnh sửa kéo thả!
            if (!forceReloadFromPrefab)
            {
                if (_mapRoot == null)
                {
                    GameObject existingInScene = GameObject.Find($"Stage_{stageNumber}_MapEnvironment");
                    if (existingInScene != null)
                    {
                        _mapRoot = existingInScene;
                        _currentBuiltStageNumber = stageNumber;
                    }
                }

                if (_mapRoot != null && (_currentBuiltStageNumber == stageNumber || _mapRoot.name.StartsWith($"Stage_{stageNumber}_")))
                {
                    _currentBuiltStageNumber = stageNumber;
                    _playerSpawnPoint = FindSpawnPointInMap(_mapRoot);
                    RefreshObstaclesFromHierarchy(_mapRoot);
                    return;
                }
            }

            // 2. Xóa bản đồ của màn cũ (nếu đang chuyển sang màn chơi khác)
            DestroyExistingStageMaps();
            Obstacles.Clear();

            // 3. Ưu tiên Instantiate từ Prefab Bản đồ (chứa Grid + Tilemap + SceneObstacle kéo thả)
            GameObject mapPrefab = null;
            if (_stageMapPrefabs != null && stageNumber - 1 < _stageMapPrefabs.Length)
            {
                mapPrefab = _stageMapPrefabs[stageNumber - 1];
            }
            if (mapPrefab == null)
            {
                mapPrefab = GameDatabase.GetStageMapPrefab(stageNumber);
            }

            if (mapPrefab != null)
            {
#if UNITY_EDITOR
                if (!Application.isPlaying)
                {
                    _mapRoot = (GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(mapPrefab);
                }
                else
                {
                    _mapRoot = Instantiate(mapPrefab);
                }
#else
                _mapRoot = Instantiate(mapPrefab);
#endif
                _mapRoot.name = $"Stage_{stageNumber}_MapEnvironment";
                _mapRoot.transform.position = Vector3.zero;
                _currentBuiltStageNumber = stageNumber;
                _playerSpawnPoint = FindSpawnPointInMap(_mapRoot);
                RefreshObstaclesFromHierarchy(_mapRoot);
            }
        }

        private void DestroyExistingStageMaps()
        {
            if (_mapRoot != null)
            {
                if (Application.isPlaying) Destroy(_mapRoot);
                else DestroyImmediate(_mapRoot);
                _mapRoot = null;
            }

            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                Transform child = transform.GetChild(i);
                if (child != null && child.name.StartsWith("Stage_"))
                {
                    if (Application.isPlaying) Destroy(child.gameObject);
                    else DestroyImmediate(child.gameObject);
                }
            }

            for (int s = 1; s <= 3; s++)
            {
                GameObject rootMap = GameObject.Find($"Stage_{s}_MapEnvironment");
                if (rootMap != null)
                {
                    if (Application.isPlaying) Destroy(rootMap);
                    else DestroyImmediate(rootMap);
                }
            }
        }

        /// <summary>
        /// Quét toàn bộ các SceneObstacle (Cây, Đá, Cột cổ) hiện có trong Bản đồ trên Scene
        /// để mọi thao tác kéo thả, nhân bản (Ctrl+D) hay xóa vật cản trên Scene View đều có hiệu lực ngay!
        /// </summary>
        public void RefreshObstaclesFromHierarchy(GameObject mapRoot)
        {
            Obstacles.Clear();
            if (mapRoot == null) return;

            SceneObstacle[] sceneObs = mapRoot.GetComponentsInChildren<SceneObstacle>(false);
            if (sceneObs != null && sceneObs.Length > 0)
            {
                for (int i = 0; i < sceneObs.Length; i++)
                {
                    SceneObstacle so = sceneObs[i];
                    if (so == null || so.IsBoundaryWall) continue;
                    so.SyncVisualAndCollider();
                    Obstacles.Add(new MapObstacle
                    {
                        Position = so.transform.position,
                        Radius = so.CollisionRadius,
                        VisualObject = so.gameObject
                    });
                }
                return;
            }

            // Fallback scan CircleCollider2D inside NaturalObstacles
            Transform obsContainer = mapRoot.transform.Find("NaturalObstacles");
            if (obsContainer != null)
            {
                CircleCollider2D[] cols = obsContainer.GetComponentsInChildren<CircleCollider2D>(false);
                for (int i = 0; i < cols.Length; i++)
                {
                    Obstacles.Add(new MapObstacle
                    {
                        Position = cols[i].transform.position,
                        Radius = cols[i].radius,
                        VisualObject = cols[i].gameObject
                    });
                }
            }
        }

        public Vector2 ClampAndResolveMovement(Vector2 desiredPos, float entityRadius = 0.42f)
        {
            float x = Mathf.Clamp(desiredPos.x, PlayableBounds.xMin + entityRadius, PlayableBounds.xMax - entityRadius);
            float y = Mathf.Clamp(desiredPos.y, PlayableBounds.yMin + entityRadius, PlayableBounds.yMax - entityRadius);
            Vector2 resolved = new Vector2(x, y);

            for (int i = 0; i < Obstacles.Count; i++)
            {
                MapObstacle obs = Obstacles[i];
                Vector2 pos = obs.VisualObject != null ? (Vector2)obs.VisualObject.transform.position : obs.Position;
                Vector2 diff = resolved - pos;
                float minDist = obs.Radius + entityRadius;
                float distSq = diff.sqrMagnitude;
                if (distSq < minDist * minDist)
                {
                    float dist = Mathf.Sqrt(distSq);
                    Vector2 normal = dist > 0.0001f ? (diff / dist) : Vector2.up;
                    resolved = pos + normal * minDist;
                }
            }

            resolved.x = Mathf.Clamp(resolved.x, PlayableBounds.xMin + entityRadius, PlayableBounds.xMax - entityRadius);
            resolved.y = Mathf.Clamp(resolved.y, PlayableBounds.yMin + entityRadius, PlayableBounds.yMax - entityRadius);
            return resolved;
        }
    }
}
