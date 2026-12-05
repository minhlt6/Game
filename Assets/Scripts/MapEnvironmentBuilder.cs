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

        public void SetStageMapPrefabs(GameObject[] prefabs)
        {
            _stageMapPrefabs = prefabs;
        }

        public void BindSceneMapInstance(GameObject sceneMapRoot, int stageNumber, Transform spawnPoint = null)
        {
            _mapRoot = sceneMapRoot;
            _currentBuiltStageNumber = stageNumber;
            _playerSpawnPoint = spawnPoint != null ? spawnPoint : FindSpawnPointInMap(sceneMapRoot);
            RefreshObstaclesFromHierarchy(_mapRoot);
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
                return;
            }

            // 4. Dự phòng (Fallback): Sinh bản đồ bằng code nếu chưa có Prefab
            BuildProceduralFallbackMap(stageNumber);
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

        private void BuildProceduralFallbackMap(int stageNumber)
        {
            _mapRoot = new GameObject($"Stage_{stageNumber}_MapEnvironment");
            _currentBuiltStageNumber = stageNumber;

            GameObject spawnObj = new GameObject("PlayerSpawnPoint");
            spawnObj.transform.SetParent(_mapRoot.transform, false);
            spawnObj.transform.position = Vector3.zero;
            _playerSpawnPoint = spawnObj.transform;

            StageDefinition stage = GameDatabase.GetStage(stageNumber);
            Sprite mainGround = ResourceCache.GetSprite(stage.GroundSprite, 64f);
            Sprite pathGround = ResourceCache.GetSprite(stage.PathSprite, 64f);

            GameObject groundContainer = new GameObject("GroundTiles");
            groundContainer.transform.SetParent(_mapRoot.transform, false);

            for (int gx = -15; gx <= 15; gx++)
            {
                for (int gy = -11; gy <= 11; gy++)
                {
                    Vector3 pos = new Vector3(gx * 2f, gy * 2f, 0f);
                    bool isPath = (Mathf.Abs(gx) <= 1 || Mathf.Abs(gy) <= 1 || (gx * gx + gy * gy <= 9));
                    GameObject tile = new GameObject($"Tile_{gx}_{gy}");
                    tile.transform.SetParent(groundContainer.transform, false);
                    tile.transform.position = pos;

                    SpriteRenderer sr = tile.AddComponent<SpriteRenderer>();
                    sr.sprite = isPath ? pathGround : mainGround;
                    sr.color = stage.AmbientTint;
                    sr.sortingOrder = isPath ? -9995 : -10000;
                }
            }

            GameObject borderContainer = new GameObject("MapBoundaryWalls");
            borderContainer.transform.SetParent(_mapRoot.transform, false);

            string[] borderSprites = GetStagePropSprites(stageNumber, true);
            float minX = PlayableBounds.xMin - 1.2f;
            float maxX = PlayableBounds.xMax + 1.2f;
            float minY = PlayableBounds.yMin - 1.2f;
            float maxY = PlayableBounds.yMax + 1.2f;

            int idx = 0;
            for (float x = minX; x <= maxX; x += 2.0f)
            {
                CreateBoundaryProp(borderContainer.transform, new Vector2(x, maxY), borderSprites[idx++ % borderSprites.Length]);
                CreateBoundaryProp(borderContainer.transform, new Vector2(x, minY), borderSprites[idx++ % borderSprites.Length]);
            }
            for (float y = minY + 2.0f; y <= maxY - 2.0f; y += 2.0f)
            {
                CreateBoundaryProp(borderContainer.transform, new Vector2(minX, y), borderSprites[idx++ % borderSprites.Length]);
                CreateBoundaryProp(borderContainer.transform, new Vector2(maxX, y), borderSprites[idx++ % borderSprites.Length]);
            }

            GameObject obsContainer = new GameObject("NaturalObstacles");
            obsContainer.transform.SetParent(_mapRoot.transform, false);

            string[] propSprites = GetStagePropSprites(stageNumber, false);
            System.Random rng = new System.Random(stageNumber * 1337 + 42);
            Vector2[] candidatePositions = GetDefaultInteriorObstaclePositions();

            for (int i = 0; i < candidatePositions.Length; i++)
            {
                Vector2 pos = candidatePositions[i];
                string spPath = propSprites[rng.Next(propSprites.Length)];
                CreateInteriorObstacle(obsContainer.transform, pos, spPath, i);
            }
        }

        public static Vector2[] GetDefaultInteriorObstaclePositions()
        {
            return new Vector2[]
            {
                new Vector2(-9f, 5.5f), new Vector2(9f, 5.5f),
                new Vector2(-9f, -5.5f), new Vector2(9f, -5.5f),
                new Vector2(-16f, 9f), new Vector2(16f, 9f),
                new Vector2(-16f, -9f), new Vector2(16f, -9f),
                new Vector2(0f, 9.5f), new Vector2(0f, -9.5f),
                new Vector2(-14f, 0f), new Vector2(14f, 0f),
                new Vector2(-5.5f, 11.5f), new Vector2(5.5f, 11.5f),
                new Vector2(-5.5f, -11.5f), new Vector2(5.5f, -11.5f),
                new Vector2(-19.5f, 4.5f), new Vector2(19.5f, 4.5f),
                new Vector2(-19.5f, -4.5f), new Vector2(19.5f, -4.5f)
            };
        }

        public static string[] GetStagePropSprites(int stageNumber, bool forBorder)
        {
            if (stageNumber == 1)
            {
                return forBorder
                    ? new[] { "Maps/stage1_prop_00", "Maps/stage1_prop_01", "Maps/stage1_prop_02", "Maps/stage1_prop_03", "Maps/stage1_prop_04" }
                    : new[] { "Maps/stage1_prop_00", "Maps/stage1_prop_01", "Maps/stage1_prop_02", "Maps/stage1_prop_03", "Maps/obstacle_03", "Maps/obstacle_11", "Maps/obstacle_36", "Maps/obstacle_39" };
            }
            if (stageNumber == 2)
            {
                return forBorder
                    ? new[] { "Maps/stage2_prop_00", "Maps/stage2_prop_01", "Maps/stage2_prop_02", "Maps/obstacle_20", "Maps/obstacle_26" }
                    : new[] { "Maps/stage2_prop_02", "Maps/stage2_prop_03", "Maps/obstacle_01", "Maps/obstacle_08", "Maps/obstacle_21", "Maps/obstacle_25", "Maps/obstacle_26", "Maps/obstacle_31" };
            }
            return forBorder
                ? new[] { "Maps/obstacle_00", "Maps/obstacle_22", "Maps/obstacle_23", "Maps/obstacle_28", "Maps/obstacle_34" }
                : new[] { "Maps/obstacle_00", "Maps/obstacle_05", "Maps/obstacle_18", "Maps/obstacle_24", "Maps/obstacle_28", "Maps/obstacle_29", "Maps/obstacle_34" };
        }

        private void CreateBoundaryProp(Transform parent, Vector2 pos, string spritePath)
        {
            GameObject go = new GameObject($"Border_{pos.x:0}_{pos.y:0}");
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(pos.x, pos.y, 0f);

            Sprite sp = ResourceCache.GetSprite(spritePath, 64f, new Vector2(0.5f, 0.2f));
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sp;
            sr.sortingOrder = GetEntitySortingOrder(pos.y);

            SceneObstacle so = go.AddComponent<SceneObstacle>();
            so.IsBoundaryWall = true;
        }

        private void CreateInteriorObstacle(Transform parent, Vector2 pos, string spritePath, int index)
        {
            GameObject go = new GameObject($"Obstacle_{index:00}");
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(pos.x, pos.y, 0f);

            Sprite sp = ResourceCache.GetSprite(spritePath, 64f, new Vector2(0.5f, 0.2f));
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sp;
            sr.sortingOrder = GetEntitySortingOrder(pos.y);

            if (sp != null && sp.rect.height > 180f)
            {
                go.transform.localScale = Vector3.one * 0.7f;
            }

            float radius = 0.72f;
            CircleCollider2D col = go.AddComponent<CircleCollider2D>();
            col.radius = radius;

            SceneObstacle so = go.AddComponent<SceneObstacle>();
            so.IsBoundaryWall = false;
            so.CollisionRadius = radius;

            Obstacles.Add(new MapObstacle
            {
                Position = pos,
                Radius = radius,
                VisualObject = go
            });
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
