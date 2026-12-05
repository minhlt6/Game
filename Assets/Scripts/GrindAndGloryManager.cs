using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace GrindAndGlory
{
    public enum GameFlowState
    {
        MainMenu = 0,
        PreGameSetup = 1,
        MerchantShop = 2,
        Playing = 3,
        LevelUpSelection = 4,
        Paused = 5,
        Victory = 6,
        Defeat = 7
    }

    public class GrindAndGloryManager : MonoBehaviour
    {
        public static GrindAndGloryManager Instance { get; private set; }
        public static bool DisableAutoBootstrapForTests = false;

        public const string MainMenuSceneName = "MainMenuScene";
        public const string Stage1SceneName = "Stage1_ForestScene";
        public const string Stage2SceneName = "Stage2_CastleScene";
        public const string Stage3SceneName = "Stage3_HellGateScene";
        public const string GameOverSceneName = "GameOverScene";

        public struct DefeatRunSnapshot
        {
            public bool HasSnapshot;
            public HeroId Hero;
            public int StageNumber;
            public string StageTitle;
            public int LevelReached;
            public int Kills;
            public int FinalBossKillsRequired;
            public int SessionGold;
            public float ElapsedSeconds;
            public float TotalDamageDealt;
            public int TotalCritHits;
            public string MvpWeaponSummary;
        }

        public static DefeatRunSnapshot LastDefeatSnapshot;

        public static string GetStageSceneName(int stageNumber)
        {
            switch (Mathf.Clamp(stageNumber, 1, 3))
            {
                case 2: return Stage2SceneName;
                case 3: return Stage3SceneName;
                default: return Stage1SceneName;
            }
        }

        public static bool TryGetStageNumberFromSceneName(string sceneName, out int stageNumber)
        {
            if (string.Equals(sceneName, Stage1SceneName, System.StringComparison.OrdinalIgnoreCase))
            {
                stageNumber = 1;
                return true;
            }
            if (string.Equals(sceneName, Stage2SceneName, System.StringComparison.OrdinalIgnoreCase))
            {
                stageNumber = 2;
                return true;
            }
            if (string.Equals(sceneName, Stage3SceneName, System.StringComparison.OrdinalIgnoreCase))
            {
                stageNumber = 3;
                return true;
            }
            stageNumber = 1;
            return false;
        }

        public static bool IsMainMenuScene(string sceneName)
        {
            return string.Equals(sceneName, MainMenuSceneName, System.StringComparison.OrdinalIgnoreCase);
        }

        public static bool IsGameOverScene(string sceneName)
        {
            return string.Equals(sceneName, GameOverSceneName, System.StringComparison.OrdinalIgnoreCase);
        }

        public static bool IsUiOnlyScene(string sceneName)
        {
            return IsMainMenuScene(sceneName) || IsGameOverScene(sceneName);
        }

        private static bool _hasPendingSceneBattleLaunch = false;
        private static HeroId _pendingSceneHero = HeroId.Mercy;
        private static int _pendingSceneStage = 1;
        private static bool _pendingOpenMerchantInMenu = false;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticRuntimeState()
        {
            Instance = null;
            DisableAutoBootstrapForTests = false;
            _hasPendingSceneBattleLaunch = false;
            _pendingOpenMerchantInMenu = false;
            LastDefeatSnapshot = default;
            EnemyController.ActiveEnemies.Clear();
            DropItemController.ActiveDrops.Clear();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoBootstrap()
        {
            if (DisableAutoBootstrapForTests) return;
            if (FindAnyObjectByType<GrindAndGloryManager>() == null)
            {
                GameObject root = new GameObject("GrindAndGlory_GameSystem");
                root.AddComponent<GrindAndGloryManager>();
            }
        }

        [Header("1. Cơ sở Dữ liệu Kéo thả (Master ScriptableObject)")]
        [SerializeField] private GameDatabaseAsset _databaseAsset;

        [Header("2. Thiết lập Mặc định trên Inspector (Khi bấm Play trực tiếp từ Scene)")]
        [SerializeField] private GameFlowState _state = GameFlowState.MainMenu;
        [SerializeField] private HeroId _selectedHero = HeroId.Mercy;
        [Range(1, 3)]
        [SerializeField] private int _selectedStageNumber = 1;

        [Header("3. Các Phân hệ Kết nối trên Scene (Tự động hoặc Kéo thả)")]
        [SerializeField] private Camera _mainCamera;
        [SerializeField] private AudioManager _audioManager;
        [SerializeField] private MapEnvironmentBuilder _mapBuilder;
        [SerializeField] private GrindAndGloryUI _ui;

        public Camera MainCamera => _mainCamera;

        public GameFlowState State
        {
            get => _state;
            private set => _state = value;
        }
        public bool IsGameplayActive => State == GameFlowState.Playing;

        public HeroId SelectedHero
        {
            get => _selectedHero;
            set => _selectedHero = value;
        }

        public int SelectedStageNumber
        {
            get => _selectedStageNumber;
            set => _selectedStageNumber = Mathf.Clamp(value, 1, 3);
        }

        public StageDefinition CurrentStage { get; private set; }

        public int CurrentKills { get; private set; }
        public int SessionGold { get; private set; }
        public int TotalSavedGold { get; private set; }
        public float StageElapsedTime { get; private set; }

        public bool MiniBossSpawned { get; private set; }
        public bool MiniBossDefeated { get; private set; }
        public bool FinalBossSpawned { get; private set; }
        public bool FinalBossDefeated { get; private set; }
        public EnemyController ActiveBoss { get; private set; }

        // Thống kê chiến đấu cuối trận (Victory / Defeat Combat Summary)
        public float TotalDamageDealt { get; private set; }
        public int TotalCritHits { get; private set; }
        public readonly Dictionary<string, float> WeaponDamageBreakdown = new Dictionary<string, float>();

        // Camera Shake state (giữ camera bám mượt mà không bị trôi tọa độ)
        private Vector3 _cameraLogicalPos = new Vector3(0f, 0f, -10f);
        private float _shakeTimer;
        private float _shakeDuration;
        private float _shakeIntensity;

        private float _spawnTimer;
        private int _pendingLevelUps;
        private List<UpgradeOption> _currentUpgradeChoices = new List<UpgradeOption>();

        public void TriggerCameraShake(float intensity, float duration = 0.18f)
        {
            if (!Application.isPlaying) return;
            if (intensity >= _shakeIntensity || _shakeTimer <= 0f)
            {
                _shakeIntensity = Mathf.Clamp(intensity, 0.04f, 0.45f);
                _shakeDuration = Mathf.Max(0.06f, duration);
                _shakeTimer = _shakeDuration;
            }
        }

        public void RecordDamageDealt(string weaponId, float damage, bool isCrit)
        {
            if (damage <= 0f) return;
            TotalDamageDealt += damage;
            if (isCrit) TotalCritHits++;
            string key = string.IsNullOrEmpty(weaponId) ? "other" : weaponId;
            if (WeaponDamageBreakdown.TryGetValue(key, out float prev))
                WeaponDamageBreakdown[key] = prev + damage;
            else
                WeaponDamageBreakdown[key] = damage;
        }

        public string GetMvpWeaponSummary()
        {
            string bestId = null;
            float bestDmg = 0f;
            foreach (var kv in WeaponDamageBreakdown)
            {
                if (kv.Value > bestDmg)
                {
                    bestDmg = kv.Value;
                    bestId = kv.Key;
                }
            }
            if (string.IsNullOrEmpty(bestId) || bestDmg <= 0f) return "Chưa có dữ liệu";

            string displayName = bestId == "burn" ? "Hiệu ứng Bỏng lửa"
                : (GameDatabase.Weapons.TryGetValue(bestId, out WeaponDefinition w) ? w.DisplayName : bestId);
            float share = TotalDamageDealt > 0.1f ? (bestDmg / TotalDamageDealt) * 100f : 100f;
            return $"{displayName} ({Mathf.RoundToInt(bestDmg):N0} DMG — {share:0.#}%)";
        }

        public void SetInspectorReferences(GameDatabaseAsset dbAsset, Camera cam, AudioManager audio, MapEnvironmentBuilder map, GrindAndGloryUI ui, GameFlowState initialState, HeroId hero, int stage)
        {
            _databaseAsset = dbAsset;
            _mainCamera = cam;
            _audioManager = audio;
            _mapBuilder = map;
            _ui = ui;
            _state = initialState;
            _selectedHero = hero;
            _selectedStageNumber = Mathf.Clamp(stage, 1, 3);
        }

        private void Awake()
        {
            if (Application.isPlaying)
            {
                if (Instance != null && Instance != this && Instance.gameObject.scene == gameObject.scene)
                {
                    Destroy(gameObject);
                    return;
                }
            }
            Instance = this;

            // Đồng bộ dữ liệu từ ScriptableObject (nếu người dùng có chỉnh sửa thông số trên Inspector)
            GameDatabase.SyncFromDatabaseAsset(_databaseAsset);

            TotalSavedGold = SaveSystem.Data.TotalGold;
            CurrentStage = GameDatabase.GetStage(SelectedStageNumber);

            if (Application.isPlaying)
            {
                EnsureCoreComponents();
            }
        }

        /// <summary>
        /// Dùng cho các nút bấm tiện ích trên Inspector: chuyển đổi Panel UI hoặc Bản đồ hiển thị trên Scene
        /// mà KHÔNG xóa mất bố cục Canvas hay vật cản người dùng đã chỉnh sửa!
        /// </summary>
        public void BuildEditorSceneVisuals(GameFlowState previewState, int stageNum = 1, bool forceReloadMapPrefab = false)
        {
            GameDatabase.SyncFromDatabaseAsset(_databaseAsset);
            string activeScene = SceneManager.GetActiveScene().name;
            bool isUiOnly = IsUiOnlyScene(activeScene);

            bool stageChanged = SelectedStageNumber != Mathf.Clamp(stageNum, 1, 3);
            SelectedStageNumber = Mathf.Clamp(stageNum, 1, 3);
            CurrentStage = GameDatabase.GetStage(SelectedStageNumber);
            State = previewState;

            EnsureCoreComponents(createMapBuilderIfMissing: !isUiOnly);
            if (!isUiOnly && _mapBuilder != null)
            {
                _mapBuilder.BuildStageMap(SelectedStageNumber, forceReloadMapPrefab || stageChanged);
            }
            if (_ui != null)
            {
                _ui.SetEditorActivePanel(previewState);
            }
        }

        private void Start()
        {
            if (!Application.isPlaying) return;
            if (DisableAutoBootstrapForTests) return;

            string activeSceneName = SceneManager.GetActiveScene().name;
            if (_hasPendingSceneBattleLaunch)
            {
                HeroId h = _pendingSceneHero;
                int s = TryGetStageNumberFromSceneName(activeSceneName, out int sceneStage) ? sceneStage : _pendingSceneStage;
                _hasPendingSceneBattleLaunch = false;
                StartStageBattleInternal(h, s, preserveScenePlacedEntities: false);
            }
            else if (IsGameOverScene(activeSceneName))
            {
                OpenGameOverInternal();
            }
            else if (TryGetStageNumberFromSceneName(activeSceneName, out int directStageNumber))
            {
                // Khi mở thẳng Stage1/Stage2/Stage3 Scene và bấm Play:
                // tự nhận đúng màn chơi của Scene đó & giữ nguyên 100% Bản đồ/Vật cản/Quái đã kéo thả!
                PlayerController scenePlayer = FindAnyObjectByType<PlayerController>();
                HeroId heroToRun = scenePlayer != null ? scenePlayer.PresetHeroId : SelectedHero;
                StartStageBattleInternal(heroToRun, directStageNumber, preserveScenePlacedEntities: true);
            }
            else
            {
                SelectedHero = (HeroId)SaveSystem.Data.LastHero;
                SelectedStageNumber = Mathf.Clamp(SaveSystem.Data.LastStage, 1, 3);
                OpenMainMenuInternal();
            }
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void EnsureCoreComponents(bool createMapBuilderIfMissing = true)
        {
            if (_mainCamera == null) _mainCamera = Camera.main;
            if (_mainCamera == null)
            {
                GameObject camObj = new GameObject("Main Camera");
                camObj.tag = "MainCamera";
                _mainCamera = camObj.AddComponent<Camera>();
                camObj.AddComponent<AudioListener>();
                _mainCamera.orthographic = true;
                _mainCamera.orthographicSize = 8.2f;
                _mainCamera.backgroundColor = new Color(0.03f, 0.04f, 0.08f, 1f);
                _mainCamera.transform.position = new Vector3(0f, 0f, -10f);
            }

            if (_audioManager == null) _audioManager = GetComponent<AudioManager>();
            if (_audioManager == null) _audioManager = gameObject.AddComponent<AudioManager>();

            if (_mapBuilder == null) _mapBuilder = GetComponent<MapEnvironmentBuilder>();
            if (_mapBuilder == null && createMapBuilderIfMissing && !IsUiOnlyScene(SceneManager.GetActiveScene().name))
            {
                _mapBuilder = gameObject.AddComponent<MapEnvironmentBuilder>();
            }

            if (_ui == null) _ui = GetComponent<GrindAndGloryUI>();
            if (_ui == null) _ui = FindAnyObjectByType<GrindAndGloryUI>();
            if (_ui == null) _ui = gameObject.AddComponent<GrindAndGloryUI>();

            _ui.InitializeUI(this, forceRebuildHierarchy: false);
        }

        public void OpenMainMenu()
        {
            Time.timeScale = 1f;
            _hasPendingSceneBattleLaunch = false;

            string activeSceneName = SceneManager.GetActiveScene().name;
            if (!DisableAutoBootstrapForTests &&
                !IsMainMenuScene(activeSceneName) &&
                Application.CanStreamedLevelBeLoaded(MainMenuSceneName))
            {
                CleanupActiveEntities(preserveScenePlayer: false, preserveSceneEnemiesAndDrops: false);
                Instance = null;
                AudioManager.ClearInstanceForSceneChange();
                SceneManager.LoadScene(MainMenuSceneName);
                return;
            }

            OpenMainMenuInternal();
        }

        private void OpenMainMenuInternal()
        {
            Time.timeScale = 1f;
            bool openShop = _pendingOpenMerchantInMenu;
            _pendingOpenMerchantInMenu = false;

            State = openShop ? GameFlowState.MerchantShop : GameFlowState.MainMenu;
            CleanupActiveEntities(preserveScenePlayer: false, preserveSceneEnemiesAndDrops: false);

            // MainMenuScene hoàn toàn sạch, KHÔNG dựng nền bản đồ màn chơi phía sau!
            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlayBgm("Audio/bgm_menu");
            }
            if (_ui != null)
            {
                _ui.RefreshStateUI();
            }
        }

        private void OpenGameOverInternal()
        {
            Time.timeScale = 1f;
            if (LastDefeatSnapshot.HasSnapshot)
            {
                SelectedHero = LastDefeatSnapshot.Hero;
                SelectedStageNumber = Mathf.Clamp(LastDefeatSnapshot.StageNumber, 1, 3);
                CurrentStage = GameDatabase.GetStage(SelectedStageNumber);
                CurrentKills = LastDefeatSnapshot.Kills;
                SessionGold = LastDefeatSnapshot.SessionGold;
                StageElapsedTime = LastDefeatSnapshot.ElapsedSeconds;
                TotalDamageDealt = LastDefeatSnapshot.TotalDamageDealt;
                TotalCritHits = LastDefeatSnapshot.TotalCritHits;
            }
            else
            {
                SelectedHero = (HeroId)SaveSystem.Data.LastHero;
                SelectedStageNumber = Mathf.Clamp(SaveSystem.Data.LastStage, 1, 3);
                CurrentStage = GameDatabase.GetStage(SelectedStageNumber);
            }

            State = GameFlowState.Defeat;
            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlaySfx("sfx_defeat", 1.0f);
            }
            if (_ui != null)
            {
                _ui.RefreshStateUI();
            }
        }

        public void OpenMerchantFromAnyScene()
        {
            if (AudioManager.Instance != null) AudioManager.Instance.PlaySfx("sfx_button");
            string activeScene = SceneManager.GetActiveScene().name;
            if (IsMainMenuScene(activeScene))
            {
                OpenMerchantShop();
                return;
            }

            _pendingOpenMerchantInMenu = true;
            OpenMainMenu();
        }

        public void OpenPreGameSetup()
        {
            if (AudioManager.Instance != null) AudioManager.Instance.PlaySfx("sfx_button");
            State = GameFlowState.PreGameSetup;
            if (_ui != null) _ui.RefreshStateUI();
        }

        public void OpenMerchantShop()
        {
            if (AudioManager.Instance != null) AudioManager.Instance.PlaySfx("sfx_button");
            State = GameFlowState.MerchantShop;
            if (_ui != null) _ui.RefreshStateUI();
        }

        public void ContinueSavedGame()
        {
            if (AudioManager.Instance != null) AudioManager.Instance.PlaySfx("sfx_button");
            SelectedHero = (HeroId)SaveSystem.Data.LastHero;
            SelectedStageNumber = Mathf.Clamp(SaveSystem.Data.LastStage, 1, 3);
            StartStageBattle(SelectedHero, SelectedStageNumber);
        }

        public void StartStageBattle(HeroId heroId, int stageNumber)
        {
            Time.timeScale = 1f;
            SelectedHero = heroId;
            SelectedStageNumber = Mathf.Clamp(stageNumber, 1, 3);

            SaveSystem.Data.LastHero = (int)SelectedHero;
            SaveSystem.Data.LastStage = SelectedStageNumber;
            SaveSystem.Save();

            string activeSceneName = SceneManager.GetActiveScene().name;
            string targetStageScene = GetStageSceneName(SelectedStageNumber);
            if (!DisableAutoBootstrapForTests &&
                !string.Equals(activeSceneName, targetStageScene, System.StringComparison.OrdinalIgnoreCase) &&
                Application.CanStreamedLevelBeLoaded(targetStageScene))
            {
                _hasPendingSceneBattleLaunch = true;
                _pendingSceneHero = SelectedHero;
                _pendingSceneStage = SelectedStageNumber;
                CleanupActiveEntities(preserveScenePlayer: false, preserveSceneEnemiesAndDrops: false);
                Instance = null;
                AudioManager.ClearInstanceForSceneChange();
                SceneManager.LoadScene(targetStageScene);
                return;
            }

            StartStageBattleInternal(SelectedHero, SelectedStageNumber, preserveScenePlacedEntities: false);
        }

        private void StartStageBattleInternal(HeroId heroId, int stageNumber, bool preserveScenePlacedEntities)
        {
            Time.timeScale = 1f;
            SelectedHero = heroId;
            SelectedStageNumber = Mathf.Clamp(stageNumber, 1, 3);

            PlayerPrefs.SetInt("GG_LastHero", (int)SelectedHero);
            PlayerPrefs.SetInt("GG_LastStage", SelectedStageNumber);
            PlayerPrefs.Save();

            CurrentStage = GameDatabase.GetStage(SelectedStageNumber);
            CurrentKills = 0;
            SessionGold = 0;
            StageElapsedTime = 0f;
            MiniBossSpawned = false;
            MiniBossDefeated = false;
            FinalBossSpawned = false;
            FinalBossDefeated = false;
            ActiveBoss = null;
            TotalDamageDealt = 0f;
            TotalCritHits = 0;
            WeaponDamageBreakdown.Clear();
            _shakeTimer = 0f;
            _pendingLevelUps = 0;
            _spawnTimer = 0.85f;

            // 1. Nạp Bản đồ (giữ nguyên chỉnh sửa kéo thả trên Scene nếu đúng màn chơi!)
            if (_mapBuilder != null)
            {
                _mapBuilder.BuildStageMap(SelectedStageNumber, forceReloadFromPrefab: false);
            }

            Vector2 spawnPos = _mapBuilder != null ? _mapBuilder.GetPlayerSpawnPosition() : Vector2.zero;

            // 2. Kiểm tra Nhân vật đã kéo thả sẵn trên Scene hoặc Instantiate mới từ Hero Prefab
            // Lưu ý: KHÔNG dùng FindAnyObjectByType sau Destroy() vì Destroy() chỉ chạy cuối frame!
            PlayerController existingPlayer = FindAnyObjectByType<PlayerController>();
            bool reuseScenePlayer = preserveScenePlacedEntities && existingPlayer != null && existingPlayer.PresetHeroId == SelectedHero;
            CleanupActiveEntities(
                preserveScenePlayer: reuseScenePlayer,
                preserveSceneEnemiesAndDrops: preserveScenePlacedEntities);

            PlayerController activePlayer;
            if (reuseScenePlayer && existingPlayer != null)
            {
                activePlayer = existingPlayer;
                activePlayer.InitializeHero(SelectedHero);
            }
            else
            {
                GameObject heroPrefab = GameDatabase.GetHeroPrefab(SelectedHero);
                GameObject playerObj;
                if (heroPrefab != null)
                {
                    playerObj = Instantiate(heroPrefab, new Vector3(spawnPos.x, spawnPos.y, 0f), Quaternion.identity);
                    playerObj.name = $"Player_{SelectedHero}";
                }
                else
                {
                    playerObj = new GameObject($"Player_{SelectedHero}");
                    playerObj.transform.position = new Vector3(spawnPos.x, spawnPos.y, 0f);
                }

                activePlayer = playerObj.GetComponent<PlayerController>();
                if (activePlayer == null) activePlayer = playerObj.AddComponent<PlayerController>();
                activePlayer.InitializeHero(SelectedHero);
            }

            // Căn giữa Camera ngay lập tức về vị trí Nhân vật mới sinh
            if (activePlayer != null)
            {
                Vector3 snapCam = new Vector3(activePlayer.transform.position.x, activePlayer.transform.position.y, -10f);
                _cameraLogicalPos = snapCam;
                if (_mainCamera != null) _mainCamera.transform.position = snapCam;
            }

            // 3. Sinh đợt quái mở màn nhẹ nhàng ở Level 1 (3 con quái bậc đầu, giảm sát thương & giáp)
            for (int i = 0; i < 3; i++)
            {
                SpawnRegularMonsterAroundPlayer();
            }

            // 4. Phát nhạc nền màn chơi & hiển thị HUD
            State = GameFlowState.Playing;
            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlayBgm(CurrentStage.BgmTrack);
            }
            if (_ui != null)
            {
                _ui.RefreshStateUI();
                _ui.TriggerControlsHintFade();
                _ui.ShowBanner($"{CurrentStage.Title}\nTiêu diệt {CurrentStage.MiniBossKillsRequired} quái gọi Mini Boss | {CurrentStage.FinalBossKillsRequired} quái gọi Final Boss!");
            }
        }

        private void CleanupActiveEntities(bool preserveScenePlayer, bool preserveSceneEnemiesAndDrops)
        {
            if (!preserveScenePlayer)
            {
                PlayerController[] allPlayers = FindObjectsByType<PlayerController>(FindObjectsInactive.Include);
                for (int i = 0; i < allPlayers.Length; i++)
                {
                    if (allPlayers[i] != null)
                    {
                        allPlayers[i].gameObject.SetActive(false);
                        Destroy(allPlayers[i].gameObject);
                    }
                }
                PlayerController.ClearInstance();
            }

            if (!preserveSceneEnemiesAndDrops)
            {
                for (int i = EnemyController.ActiveEnemies.Count - 1; i >= 0; i--)
                {
                    if (EnemyController.ActiveEnemies[i] != null)
                    {
                        Destroy(EnemyController.ActiveEnemies[i].gameObject);
                    }
                }
                EnemyController.ActiveEnemies.Clear();

                for (int i = DropItemController.ActiveDrops.Count - 1; i >= 0; i--)
                {
                    if (DropItemController.ActiveDrops[i] != null)
                    {
                        Destroy(DropItemController.ActiveDrops[i].gameObject);
                    }
                }
                DropItemController.ActiveDrops.Clear();
            }

            CombatProjectile.ReturnAllActiveToPool();
            FloatingTextPopup.ReturnAllActiveToPool();
        }

        private void Update()
        {
            if (!Application.isPlaying) return;

            if (InputHelper.IsQuickUnlockPressedThisFrame())
            {
                UnlockAllAndGrantDemoResources();
            }

            if (InputHelper.IsPausePressedThisFrame())
            {
                if (State == GameFlowState.Playing)
                {
                    TogglePauseMenu(true);
                    return;
                }
                else if (State == GameFlowState.Paused)
                {
                    TogglePauseMenu(false);
                    return;
                }
            }

            if (State == GameFlowState.LevelUpSelection)
            {
                int keyIdx = InputHelper.GetUpgradeCardKeyThisFrame();
                if (keyIdx >= 0 && keyIdx < _currentUpgradeChoices.Count)
                {
                    SelectUpgradeCard(keyIdx);
                    return;
                }
            }

            if (State != GameFlowState.Playing) return;

            float dt = Time.deltaTime;
            StageElapsedTime += dt;

            UpdateCameraFollow(dt);

            _spawnTimer -= dt;
            if (_spawnTimer <= 0f)
            {
                int playerLv = PlayerController.Instance != null ? Mathf.Max(1, PlayerController.Instance.CurrentLevel) : 1;
                bool recovering = PlayerController.Instance != null && PlayerController.Instance.CurrentHP < PlayerController.Instance.MaxHP * 0.3f;

                int maxRegular = GetMaxRegularEnemiesForLevel(playerLv, CurrentStage, SelectedStageNumber);
                if (recovering || (ActiveBoss != null && !ActiveBoss.IsDead))
                {
                    maxRegular = Mathf.Max(5, maxRegular / 2);
                }

                if (EnemyController.ActiveEnemies.Count < maxRegular)
                {
                    int batch = GetSpawnBatchForLevel(playerLv, recovering);
                    batch = Mathf.Min(batch, maxRegular - EnemyController.ActiveEnemies.Count);
                    for (int i = 0; i < batch; i++)
                    {
                        SpawnRegularMonsterAroundPlayer();
                    }
                }
                _spawnTimer = GetSpawnIntervalForLevel(playerLv, CurrentStage, SelectedStageNumber);
            }

            CheckBossMilestones();
        }

        private void UpdateCameraFollow(float dt)
        {
            if (_mainCamera == null || PlayerController.Instance == null) return;

            float scroll = Input.mouseScrollDelta.y;
            if (Mathf.Abs(scroll) > 0.01f)
            {
                _mainCamera.orthographicSize = Mathf.Clamp(_mainCamera.orthographicSize - scroll * 0.6f, 5.5f, 11.5f);
            }

            Vector3 target = PlayerController.Instance.transform.position;
            target.z = -10f;

            if (MapEnvironmentBuilder.Instance != null)
            {
                Rect b = MapEnvironmentBuilder.Instance.PlayableBounds;
                target.x = Mathf.Clamp(target.x, b.xMin + 6f, b.xMax - 6f);
                target.y = Mathf.Clamp(target.y, b.yMin + 4f, b.yMax - 4f);
            }

            _cameraLogicalPos = Vector3.Lerp(_cameraLogicalPos, target, dt * 8f);
            _cameraLogicalPos.z = -10f;

            Vector3 shakeOffset = Vector3.zero;
            if (_shakeTimer > 0f)
            {
                _shakeTimer -= dt;
                float decay = Mathf.Clamp01(_shakeTimer / Mathf.Max(0.01f, _shakeDuration));
                float mag = _shakeIntensity * decay;
                shakeOffset = new Vector3(
                    UnityEngine.Random.Range(-mag, mag),
                    UnityEngine.Random.Range(-mag, mag),
                    0f);
            }

            _mainCamera.transform.position = _cameraLogicalPos + shakeOffset;
        }

        /// <summary>
        /// Tính tiến độ nhịp sinh quái theo Level nhân vật (0.0 ở Lv.1 -> 1.0 ở cấp mục tiêu cuối màn: Lv.11 / Lv.13 / Lv.15).
        /// </summary>
        public static float GetLevelSpawnProgress(int playerLevel, int stageNumber)
        {
            int stg = Mathf.Clamp(stageNumber, 1, 3);
            int peakLevel = 9 + stg * 2; // Stage 1: Lv.11, Stage 2: Lv.13, Stage 3: Lv.15
            return Mathf.Clamp01((Mathf.Max(1, playerLevel) - 1f) / Mathf.Max(1f, peakLevel - 1f));
        }

        /// <summary>
        /// Khoảng cách thời gian giữa 2 đợt sinh quái tính theo Level của người chơi:
        /// Đầu trận (Lv.1-3) sinh giãn thưa (~1.55s..1.82s), càng lên cấp cao càng dồn dập về MinSpawnInterval (~0.48s..0.58s).
        /// </summary>
        public static float GetSpawnIntervalForLevel(int playerLevel, StageDefinition stage, int fallbackStageNumber = 1)
        {
            int stgNum = stage != null ? stage.StageNumber : fallbackStageNumber;
            float initInterval = (stage != null && stage.InitialSpawnInterval > 0.1f ? stage.InitialSpawnInterval : 1.35f) * 1.35f;
            float minInterval = stage != null && stage.MinSpawnInterval > 0.1f ? stage.MinSpawnInterval : 0.55f;
            float progress = Mathf.SmoothStep(0f, 1f, GetLevelSpawnProgress(playerLevel, stgNum));
            return Mathf.Max(minInterval, Mathf.Lerp(initInterval, minInterval, progress));
        }

        /// <summary>
        /// Giới hạn số quái thường tối đa trên sân theo Level nhân vật:
        /// Khởi điểm chỉ 6-8 con ở Lv.1 để tránh ngợp, tăng mượt theo cấp lên PeakMaxRegularEnemies (31-41 con).
        /// </summary>
        public static int GetMaxRegularEnemiesForLevel(int playerLevel, StageDefinition stage, int fallbackStageNumber = 1)
        {
            int stgNum = Mathf.Clamp(stage != null ? stage.StageNumber : fallbackStageNumber, 1, 3);
            int earlyMax = 5 + stgNum; // Lv.1: 6 (Stage 1), 7 (Stage 2), 8 (Stage 3)
            int peakMax = stage != null && stage.PeakMaxRegularEnemies > earlyMax
                ? stage.PeakMaxRegularEnemies
                : (26 + stgNum * 5);
            float progress = GetLevelSpawnProgress(playerLevel, stgNum);
            return Mathf.RoundToInt(Mathf.Lerp(earlyMax, peakMax, progress));
        }

        public static int GetSpawnBatchForLevel(int playerLevel, bool recovering)
        {
            if (recovering || playerLevel <= 3) return 1;
            if (playerLevel <= 7) return 2;
            if (playerLevel <= 12) return 3;
            return 4;
        }

        /// <summary>
        /// Hệ số Máu, Sát thương & Giáp của quái tính theo Level của nhân vật chơi:
        /// - Ở các Level đầu (Lv.1 - Lv.4): giảm rõ rệt Sát thương (-45% -> -10%), Giáp (-80% -> -15%) và Máu (-28% -> -4%).
        /// - Từ Level 5 trở đi: đạt 100% chuẩn và tăng dần theo cấp độ người chơi.
        /// </summary>
        public static void GetMonsterLevelScaling(int playerLevel, out float hpScale, out float atkScale, out float armorScale)
        {
            int lv = Mathf.Max(1, playerLevel);
            switch (lv)
            {
                case 1:
                    hpScale = 0.72f;
                    atkScale = 0.55f;
                    armorScale = 0.20f;
                    return;
                case 2:
                    hpScale = 0.82f;
                    atkScale = 0.68f;
                    armorScale = 0.45f;
                    return;
                case 3:
                    hpScale = 0.90f;
                    atkScale = 0.80f;
                    armorScale = 0.70f;
                    return;
                case 4:
                    hpScale = 0.96f;
                    atkScale = 0.90f;
                    armorScale = 0.85f;
                    return;
                default:
                    int over = Mathf.Min(lv - 5, 12);
                    hpScale = 1.00f + over * 0.045f;
                    atkScale = 1.00f + over * 0.030f;
                    armorScale = 1.00f + over * 0.035f;
                    return;
            }
        }

        private void SpawnRegularMonsterAroundPlayer()
        {
            if (PlayerController.Instance == null || CurrentStage == null) return;

            int playerLv = Mathf.Max(1, PlayerController.Instance.CurrentLevel);
            string[] pool = CurrentStage.RegularMonsterIds;
            int maxIdx = pool.Length - 1;
            if (playerLv <= 2) maxIdx = 0;
            else if (playerLv <= 4) maxIdx = Mathf.Min(1, pool.Length - 1);
            string monsterId = pool[UnityEngine.Random.Range(0, maxIdx + 1)];

            Vector2 playerPos = PlayerController.Instance.transform.position;
            float angle = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
            float dist = UnityEngine.Random.Range(9.0f, 12.8f);
            Vector2 spawnPos = playerPos + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * dist;

            if (MapEnvironmentBuilder.Instance != null)
            {
                spawnPos = MapEnvironmentBuilder.Instance.ClampAndResolveMovement(spawnPos, 0.45f);
            }

            GetMonsterLevelScaling(playerLv, out float hpScale, out float atkScale, out float armorScale);
            EnemyController.SpawnMonster(monsterId, spawnPos, hpScale, atkScale, armorScale);
        }

        private void CheckBossMilestones()
        {
            if (CurrentStage == null || PlayerController.Instance == null) return;

            if (!MiniBossSpawned && CurrentKills >= CurrentStage.MiniBossKillsRequired)
            {
                SpawnStageMiniBoss();
            }

            if (!FinalBossSpawned && CurrentKills >= CurrentStage.FinalBossKillsRequired)
            {
                SpawnStageFinalBoss();
            }
        }

        public void SpawnStageMiniBoss()
        {
            if (CurrentStage == null || PlayerController.Instance == null) return;
            MiniBossSpawned = true;

            Vector2 pPos = PlayerController.Instance.transform.position;
            Vector2 dir = PlayerController.Instance.LastMoveDirection.sqrMagnitude > 0.01f
                ? PlayerController.Instance.LastMoveDirection.normalized
                : Vector2.right;
            Vector2 spawnPos = pPos + dir * 6.0f;
            if (MapEnvironmentBuilder.Instance != null)
            {
                spawnPos = MapEnvironmentBuilder.Instance.ClampAndResolveMovement(spawnPos, 0.7f);
            }

            int pLv = Mathf.Max(1, PlayerController.Instance.CurrentLevel);
            GetMonsterLevelScaling(pLv, out _, out float guardAtkScale, out float lvlArmorScale);
            float hpScale = 1.15f + (pLv - 1) * 0.06f;
            float atkScale = pLv < 5 ? Mathf.Lerp(0.75f, 1.00f, (pLv - 1) / 4f) : (1.00f + (pLv - 1) * 0.015f);
            ActiveBoss = EnemyController.SpawnMonster(CurrentStage.MiniBossId, spawnPos, hpScale, atkScale, lvlArmorScale);

            string guardId = CurrentStage.RegularMonsterIds[CurrentStage.RegularMonsterIds.Length - 1];
            for (int i = 0; i < 3; i++)
            {
                Vector2 gOffset = UnityEngine.Random.insideUnitCircle.normalized * 2.4f;
                EnemyController.SpawnMonster(guardId, spawnPos + gOffset, 1.35f, guardAtkScale * 1.05f, lvlArmorScale);
            }
            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlaySfx("sfx_boss_spawn", 0.9f);
                AudioManager.Instance.PlayBgm("Audio/bgm_boss");
            }
            TriggerCameraShake(0.24f, 0.28f);
            ShowBannerMessage($"CẢNH BÁO MINI BOSS XUẤT HIỆN!\n{ActiveBoss.Definition.DisplayName} cùng Đội Cận Vệ đã chặn đường!");
        }

        public void SpawnStageFinalBoss()
        {
            if (CurrentStage == null || PlayerController.Instance == null) return;
            FinalBossSpawned = true;

            Vector2 pPos = PlayerController.Instance.transform.position;
            Vector2 dir = PlayerController.Instance.LastMoveDirection.sqrMagnitude > 0.01f
                ? PlayerController.Instance.LastMoveDirection.normalized
                : Vector2.right;
            Vector2 spawnPos = pPos + dir * 6.5f;
            if (MapEnvironmentBuilder.Instance != null)
            {
                spawnPos = MapEnvironmentBuilder.Instance.ClampAndResolveMovement(spawnPos, 0.85f);
            }

            int pLv = Mathf.Max(1, PlayerController.Instance.CurrentLevel);
            GetMonsterLevelScaling(pLv, out _, out float guardAtkScale, out float lvlArmorScale);
            float hpScale = 1.30f + (pLv - 1) * 0.07f;
            float atkScale = pLv < 5 ? Mathf.Lerp(0.80f, 1.05f, (pLv - 1) / 4f) : (1.05f + (pLv - 1) * 0.015f);
            ActiveBoss = EnemyController.SpawnMonster(CurrentStage.FinalBossId, spawnPos, hpScale, atkScale, lvlArmorScale);

            string guardId = CurrentStage.RegularMonsterIds[CurrentStage.RegularMonsterIds.Length - 1];
            for (int i = 0; i < 4; i++)
            {
                Vector2 gOffset = UnityEngine.Random.insideUnitCircle.normalized * 2.8f;
                EnemyController.SpawnMonster(guardId, spawnPos + gOffset, 1.55f, guardAtkScale * 1.12f, lvlArmorScale);
            }
            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlaySfx("sfx_boss_spawn", 1.0f);
                AudioManager.Instance.PlayBgm("Audio/bgm_boss");
            }
            TriggerCameraShake(0.34f, 0.36f);
            ShowBannerMessage($"TRÙM CUỐI MÀN XUẤT HIỆN!\n{ActiveBoss.Definition.DisplayName} đã giáng lâm với sức mạnh hủy diệt!");
        }

        public void OnMonsterKilled(EnemyController enemy)
        {
            if (enemy == null) return;
            CurrentKills++;
            if (PlayerController.Instance != null && !PlayerController.Instance.IsDead)
            {
                PlayerController.Instance.NotifyEnemyKilled();
            }

            if (enemy.Definition.Category == MonsterCategory.MiniBoss)
            {
                MiniBossDefeated = true;
                if (ActiveBoss == enemy) ActiveBoss = null;
                if (AudioManager.Instance != null && CurrentStage != null && !FinalBossSpawned)
                {
                    AudioManager.Instance.PlayBgm(CurrentStage.BgmTrack);
                }
                ShowBannerMessage($"ĐÃ HẠ GỤC MINI BOSS {enemy.Definition.DisplayName}!\nRương Vũ Khí (item_box) đã rơi ra trên bản đồ!");
            }
            else if (enemy.Definition.Category == MonsterCategory.FinalBoss)
            {
                FinalBossDefeated = true;
                if (ActiveBoss == enemy) ActiveBoss = null;

                if (PlayerController.Instance != null && !PlayerController.Instance.IsDead && PlayerController.Instance.CurrentHP > 0f)
                {
                    OnStageVictory();
                }
            }
        }

        public void AddGold(int amount)
        {
            if (amount <= 0) return;
            SessionGold += amount;
            TotalSavedGold += amount;
            SaveSystem.Data.TotalGold = TotalSavedGold;
            SaveSystem.Save();
        }

        public bool TrySpendGold(int cost)
        {
            if (TotalSavedGold < cost) return false;
            TotalSavedGold -= cost;
            SaveSystem.Data.TotalGold = TotalSavedGold;
            SaveSystem.Save();
            return true;
        }

        public void UnlockAllAndGrantDemoResources()
        {
            SaveSystem.Data.UnlockedStage = 3;
            AddGold(5000);

            if (PlayerController.Instance != null && !PlayerController.Instance.IsDead)
            {
                PlayerController.Instance.Heal(9999f, true);
                PlayerController.Instance.CleanseStatusEffects();
            }

            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlaySfx("sfx_levelup", 0.85f);
            }
            if (_ui != null)
            {
                _ui.RefreshStateUI();
                _ui.ShowBanner("[CHẾ ĐỘ DEMO / F1] Đã mở khóa toàn bộ 3 Màn chơi & nhận +5,000 Gold!");
            }
        }

        public void ResetAllSavedProgress()
        {
            SaveSystem.ResetAllProgress();
            TotalSavedGold = SaveSystem.Data.TotalGold;
            SelectedHero = HeroId.Mercy;
            SelectedStageNumber = 1;
            if (AudioManager.Instance != null) AudioManager.Instance.PlaySfx("sfx_button", 0.8f);
            if (_ui != null)
            {
                _ui.RefreshStateUI();
                _ui.ShowBanner("ĐÃ XÓA DỮ LIỆU LƯU (save_data.json)! Vàng đặt về 300G & Màn 1.");
            }
        }

        public void TriggerLevelUpSelection()
        {
            if (PlayerController.Instance == null || PlayerController.Instance.IsDead) return;

            if (State == GameFlowState.LevelUpSelection)
            {
                _pendingLevelUps++;
                return;
            }

            _currentUpgradeChoices = PlayerController.Instance.GenerateUpgradeChoices();
            State = GameFlowState.LevelUpSelection;
            Time.timeScale = 0f;
            if (_ui != null)
            {
                _ui.ShowLevelUpCards(_currentUpgradeChoices);
            }
        }

        public void SelectUpgradeCard(int index)
        {
            if (State != GameFlowState.LevelUpSelection) return;
            if (index < 0 || index >= _currentUpgradeChoices.Count) return;

            if (AudioManager.Instance != null) AudioManager.Instance.PlaySfx("sfx_button", 0.85f);
            UpgradeOption chosen = _currentUpgradeChoices[index];
            if (PlayerController.Instance != null)
            {
                PlayerController.Instance.ApplyUpgradeOption(chosen);
            }

            if (_pendingLevelUps > 0)
            {
                _pendingLevelUps--;
                _currentUpgradeChoices = PlayerController.Instance.GenerateUpgradeChoices();
                if (_ui != null) _ui.ShowLevelUpCards(_currentUpgradeChoices);
                return;
            }

            Time.timeScale = 1f;
            State = GameFlowState.Playing;
            if (_ui != null)
            {
                _ui.RefreshStateUI();
            }
        }

        public void TogglePauseMenu(bool pause)
        {
            if (AudioManager.Instance != null) AudioManager.Instance.PlaySfx("sfx_button");
            if (pause)
            {
                State = GameFlowState.Paused;
                Time.timeScale = 0f;
            }
            else
            {
                State = GameFlowState.Playing;
                Time.timeScale = 1f;
            }
            if (_ui != null) _ui.RefreshStateUI();
        }

        private void OnStageVictory()
        {
            SaveSystem.RecordStageClear(SelectedStageNumber, CurrentKills, StageElapsedTime);
            AddGold(CurrentStage != null ? CurrentStage.StageNumber * 200 : 200);

            State = GameFlowState.Victory;
            Time.timeScale = 0f;
            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlaySfx("sfx_win", 1.0f);
            }
            if (_ui != null)
            {
                _ui.RefreshStateUI();
            }
        }

        public void OnPlayerDefeated()
        {
            SaveSystem.Save();

            StageDefinition stg = CurrentStage ?? GameDatabase.GetStage(SelectedStageNumber);
            PlayerController p = PlayerController.Instance;
            LastDefeatSnapshot = new DefeatRunSnapshot
            {
                HasSnapshot = true,
                Hero = SelectedHero,
                StageNumber = SelectedStageNumber,
                StageTitle = stg != null ? stg.Title : $"Màn {SelectedStageNumber}",
                LevelReached = p != null ? p.CurrentLevel : 1,
                Kills = CurrentKills,
                FinalBossKillsRequired = stg != null ? stg.FinalBossKillsRequired : 250,
                SessionGold = SessionGold,
                ElapsedSeconds = StageElapsedTime,
                TotalDamageDealt = TotalDamageDealt,
                TotalCritHits = TotalCritHits,
                MvpWeaponSummary = GetMvpWeaponSummary()
            };

            string activeSceneName = SceneManager.GetActiveScene().name;
            if (!DisableAutoBootstrapForTests &&
                !IsGameOverScene(activeSceneName) &&
                Application.CanStreamedLevelBeLoaded(GameOverSceneName))
            {
                Time.timeScale = 1f;
                CleanupActiveEntities(preserveScenePlayer: false, preserveSceneEnemiesAndDrops: false);
                Instance = null;
                AudioManager.ClearInstanceForSceneChange();
                SceneManager.LoadScene(GameOverSceneName);
                return;
            }

            State = GameFlowState.Defeat;
            Time.timeScale = 0f;
            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlaySfx("sfx_defeat", 1.0f);
            }
            if (_ui != null)
            {
                _ui.RefreshStateUI();
            }
        }

        public void ShowBannerMessage(string msg)
        {
            if (_ui != null) _ui.ShowBanner(msg);
        }

        public void DebugAddKills(int count)
        {
            CurrentKills += count;
            CheckBossMilestones();
            if (_ui != null) _ui.RefreshStateUI();
        }
    }
}
