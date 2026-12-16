using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

namespace GrindAndGlory
{
    public enum UISceneScope
    {
        All = 0,
        MenuOnly = 1,
        GameplayOnly = 2,
        GameOverOnly = 3
    }

    /// <summary>
    /// Bộ điều khiển giao diện uGUI thuần Kéo Thả 100% (Pure Drag-and-Drop UI Controller).
    /// - Gắn trực tiếp lên Prefab Giao diện (Canvas_MenuUI / Canvas_GameplayUI / Canvas_GameOverUI / Canvas_GrindAndGloryUI).
    /// - KHÔNG tạo bất kỳ GameObject hay bố cục UI nào bằng code C# lúc chạy.
    /// - Thanh máu / EXP dùng Image (Type = Filled, fillAmount) hoặc Slider để co giãn tự do bằng Rect Tool.
    /// - Các ô Vũ khí & Nội tại dùng Prefab EquipmentSlotUI đặt sẵn trên HUD (không Destroy / tạo lại).
    /// - Mọi nút bấm đều gắn sẵn sự kiện Persistent OnClick() hiển thị rõ ràng trên Inspector.
    /// </summary>
    public class GrindAndGloryUI : MonoBehaviour
    {
        private GrindAndGloryManager _manager;

        [Header("1. Master Canvas & 8 Màn hình (Kéo thả chỉnh sửa tự do trên Scene / Prefab)")]
        [SerializeField] private Canvas _canvas;
        [SerializeField] private GameObject _mainMenuPanel;
        [SerializeField] private GameObject _setupPanel;
        [SerializeField] private GameObject _merchantPanel;
        [SerializeField] private GameObject _hudPanel;
        [SerializeField] private GameObject _levelUpPanel;
        [SerializeField] private GameObject _pausePanel;
        [SerializeField] private GameObject _victoryPanel;
        [SerializeField] private GameObject _defeatPanel;

        [Header("2. Nút bấm & Showcase Menu Chính (MainMenuPanel)")]
        [SerializeField] private UnityEngine.UI.Button _btnNewGame;
        [SerializeField] private UnityEngine.UI.Button _btnContinue;
        [SerializeField] private UnityEngine.UI.Button _btnMerchant;
        [SerializeField] private UnityEngine.UI.Button _btnExit;
        [SerializeField] private UnityEngine.UI.Image[] _menuShowcasePortraits = new UnityEngine.UI.Image[3];
        [SerializeField] private UnityEngine.UI.Text[] _menuShowcaseNames = new UnityEngine.UI.Text[3];

        [Header("3. Thiết lập Trước trận (PreGameSetupPanel)")]
        [SerializeField] private bool _syncSetupCardsFromDatabase = true;
        [SerializeField] private Color _selectedHeroCardColor = new Color(0.22f, 0.36f, 0.56f, 1f);
        [SerializeField] private Color _selectedStageCardColor = new Color(0.38f, 0.26f, 0.52f, 1f);
        [SerializeField] private Color _unselectedCardColor = new Color(0.12f, 0.14f, 0.20f, 0.95f);
        [SerializeField] private UnityEngine.UI.Image[] _heroCardBorders = new UnityEngine.UI.Image[3];
        [SerializeField] private UnityEngine.UI.Button[] _heroCardButtons = new UnityEngine.UI.Button[3];
        [SerializeField] private UnityEngine.UI.Image[] _heroCardPortraits = new UnityEngine.UI.Image[3];
        [SerializeField] private UnityEngine.UI.Image[] _heroCardWeaponIcons = new UnityEngine.UI.Image[3];
        [SerializeField] private UnityEngine.UI.Text[] _heroCardWeaponLabels = new UnityEngine.UI.Text[3];
        [SerializeField] private UnityEngine.UI.Text[] _heroCardNameTexts = new UnityEngine.UI.Text[3];
        [SerializeField] private UnityEngine.UI.Text[] _heroCardStatsTexts = new UnityEngine.UI.Text[3];
        [SerializeField] private UnityEngine.UI.Image[] _stageCardBorders = new UnityEngine.UI.Image[3];
        [SerializeField] private UnityEngine.UI.Button[] _stageCardButtons = new UnityEngine.UI.Button[3];
        [SerializeField] private UnityEngine.UI.Image[] _stageCardPreviews = new UnityEngine.UI.Image[3];
        [SerializeField] private UnityEngine.UI.Image[] _stageCardBossIcons = new UnityEngine.UI.Image[3];
        [SerializeField] private UnityEngine.UI.Text[] _stageCardTitleTexts = new UnityEngine.UI.Text[3];
        [SerializeField] private UnityEngine.UI.Text[] _stageCardInfoTexts = new UnityEngine.UI.Text[3];
        [SerializeField] private UnityEngine.UI.Text _setupSummaryText;
        [SerializeField] private UnityEngine.UI.Button _btnBackMenu;
        [SerializeField] private UnityEngine.UI.Button _btnQuickDemoUnlock;
        [SerializeField] private UnityEngine.UI.Button _btnStartBattle;

        [Header("4. Cửa hàng Thương gia (MerchantShopPanel)")]
        [SerializeField] private UnityEngine.UI.Text _merchantGoldText;
        [SerializeField] private UnityEngine.UI.Text[] _shopLevelTexts = new UnityEngine.UI.Text[4];
        [SerializeField] private UnityEngine.UI.Button[] _shopBuyButtons = new UnityEngine.UI.Button[4];
        [SerializeField] private UnityEngine.UI.Button _btnShopGrantGold;
        [SerializeField] private UnityEngine.UI.Button _btnCloseShop;

        [Header("5. Giao diện Chiến đấu (GameplayHUDPanel)")]
        [SerializeField] private UnityEngine.UI.Image _hudHeroPortrait;
        [SerializeField] private UnityEngine.UI.Text _hudLevelText;
        [SerializeField] private UnityEngine.UI.Image _hudHpFill;
        [SerializeField] private UnityEngine.UI.Slider _hudHpSlider;
        [SerializeField] private UnityEngine.UI.Text _hudHpText;
        [SerializeField] private UnityEngine.UI.Image _hudExpFill;
        [SerializeField] private UnityEngine.UI.Slider _hudExpSlider;
        [SerializeField] private UnityEngine.UI.Text _hudExpText;
        [SerializeField] private UnityEngine.UI.Text _hudStatsText;
        [SerializeField] private UnityEngine.UI.Text _hudDashAndBuffText;
        [SerializeField] private UnityEngine.UI.Text _hudKillCounterText;
        [SerializeField] private UnityEngine.UI.Text _hudBossProgressText;
        [SerializeField] private UnityEngine.UI.Text _hudRadarTrackerText;
        [SerializeField] private UnityEngine.UI.Text _hudGoldAndTimeText;
        [SerializeField] private UnityEngine.UI.Button _btnHudPause;

        [Header("6. Thanh máu Boss, Chỉ báo Ngoài màn hình & Banner Sự kiện")]
        [SerializeField] private GameObject _hudBossBarObj;
        [SerializeField] private UnityEngine.UI.Text _hudBossNameText;
        [SerializeField] private UnityEngine.UI.Image _hudBossHpFill;
        [SerializeField] private UnityEngine.UI.Slider _hudBossHpSlider;
        [SerializeField] private UnityEngine.UI.Text _hudBossHpValueText;
        [SerializeField] private GameObject _bannerObj;
        [SerializeField] private UnityEngine.UI.Text _bannerText;
        private float _bannerTimer;
        [SerializeField] private GameObject _controlsHintObj;
        [SerializeField] private CanvasGroup _controlsHintGroup;
        private float _controlsHintTimer;
        [SerializeField] private OffscreenIndicatorHUD _offscreenIndicators;

        [Header("7. Ô Trang bị Vũ khí & Kỹ năng Nội tại Kéo Thả (Nested Slot Prefabs)")]
        [SerializeField] private Transform _weaponSlotsContainer;
        [SerializeField] private Transform _passiveSlotsContainer;
        [SerializeField] private EquipmentSlotUI[] _weaponSlots = new EquipmentSlotUI[6];
        [SerializeField] private EquipmentSlotUI[] _passiveSlots = new EquipmentSlotUI[5];
        private int _lastEquipmentHash = -1;

        [Header("8. Bảng Chọn 3 Thẻ Nâng Cấp (LevelUpSelectionPanel)")]
        [SerializeField] private UnityEngine.UI.Text _levelUpHeaderText;
        [SerializeField] private Color[] _upgradeRibbonColors = new Color[]
        {
            new Color(0.98f, 0.22f, 0.45f, 1f),
            new Color(0.05f, 0.68f, 0.98f, 1f),
            new Color(0.38f, 0.44f, 0.62f, 1f)
        };
        [SerializeField] private UnityEngine.UI.Button[] _upgradeCardButtons = new UnityEngine.UI.Button[3];
        [SerializeField] private UnityEngine.UI.Image[] _upgradeCardHeaderBars = new UnityEngine.UI.Image[3];
        [SerializeField] private UnityEngine.UI.Image[] _upgradeCardIcons = new UnityEngine.UI.Image[3];
        [SerializeField] private UnityEngine.UI.Text[] _upgradeCardTitles = new UnityEngine.UI.Text[3];
        [SerializeField] private UnityEngine.UI.Text[] _upgradeCardSubtitles = new UnityEngine.UI.Text[3];
        [SerializeField] private UnityEngine.UI.Text[] _upgradeCardDescs = new UnityEngine.UI.Text[3];

        [Header("9. Bảng Tạm dừng & Cài đặt (PauseSettingsPanel)")]
        [SerializeField] private UnityEngine.UI.Button _btnBgmToggle;
        [SerializeField] private UnityEngine.UI.Button _btnSfxToggle;
        [SerializeField] private UnityEngine.UI.Button _btnTestLvUp;
        [SerializeField] private UnityEngine.UI.Button _btnTestAddKills;
        [SerializeField] private UnityEngine.UI.Button _btnTestMiniBoss;
        [SerializeField] private UnityEngine.UI.Button _btnTestFinalBoss;
        [SerializeField] private UnityEngine.UI.Button _btnTestGodMode;
        [SerializeField] private UnityEngine.UI.Text _pauseGodModeBtnText;
        [SerializeField] private UnityEngine.UI.Button _btnResume;
        [SerializeField] private UnityEngine.UI.Button _btnRetryStage;
        [SerializeField] private UnityEngine.UI.Button _btnPauseToMenu;
        [SerializeField] private UnityEngine.UI.Button _btnResetSave;
        [SerializeField] private UnityEngine.UI.Text _resetSaveBtnText;
        private float _resetSaveConfirmTimer;

        [Header("10. Màn hình Chiến thắng & Thất bại (Victory / Defeat)")]
        [SerializeField] private UnityEngine.UI.Text _victoryTitleText;
        [SerializeField] private UnityEngine.UI.Text _victoryDetailText;
        [SerializeField] private GameObject _victoryNextStageBtnObj;
        [SerializeField] private UnityEngine.UI.Button _btnNextStage;
        [SerializeField] private UnityEngine.UI.Button _btnWinMainMenu;
        [SerializeField] private UnityEngine.UI.Image _defeatHeroPortrait;
        [SerializeField] private UnityEngine.UI.Text _defeatHeroBadgeText;
        [SerializeField] private UnityEngine.UI.Text _defeatDetailText;
        [SerializeField] private UnityEngine.UI.Button _btnRetry;
        [SerializeField] private UnityEngine.UI.Button _btnDefeatShop;
        [SerializeField] private UnityEngine.UI.Button _btnDefeatMenu;

        private static readonly string[] DefaultPassiveSlotOrder =
        {
            "cuong_luc", "than_toc", "giap_cung", "hoi_phuc", "tu_truong"
        };

        private static readonly string[] ShopPrefKeys =
        {
            "GG_Shop_HP", "GG_Shop_ATK", "GG_Shop_END", "GG_Shop_SPD"
        };

        public Canvas MasterCanvas => _canvas != null ? _canvas : (_canvas = GetComponent<Canvas>());

        private GrindAndGloryManager ResolveManager()
        {
            if (_manager == null) _manager = GrindAndGloryManager.Instance;
            if (_manager == null) _manager = FindAnyObjectByType<GrindAndGloryManager>();
            return _manager;
        }

        public void InitializeUI(GrindAndGloryManager manager)
        {
            _manager = manager;
            if (_canvas == null) _canvas = GetComponent<Canvas>();

            EnsureEventSystemFromPrefab();
            ConfigureCanvasForSceneCamera();
            CacheEquipmentSlotsIfUnbound();
            EnsureFallbackButtonListeners();
            RefreshStateUI();
        }

        private static void EnsureEventSystemFromPrefab()
        {
            if (FindAnyObjectByType<EventSystem>() != null) return;
            GameObject esPrefab = GameDatabase.GetEventSystemPrefab();
            if (esPrefab != null)
            {
                GameObject inst = Instantiate(esPrefab);
                inst.name = "EventSystem";
            }
        }

        private void CacheEquipmentSlotsIfUnbound()
        {
            if (_weaponSlotsContainer != null && (_weaponSlots == null || _weaponSlots.Length == 0 || _weaponSlots[0] == null))
            {
                _weaponSlots = _weaponSlotsContainer.GetComponentsInChildren<EquipmentSlotUI>(true);
            }
            if (_passiveSlotsContainer != null && (_passiveSlots == null || _passiveSlots.Length == 0 || _passiveSlots[0] == null))
            {
                _passiveSlots = _passiveSlotsContainer.GetComponentsInChildren<EquipmentSlotUI>(true);
            }
        }

        /// <summary>
        /// Gắn Canvas vào Main Camera của Scene (nếu Canvas đang ở chế độ ScreenSpaceCamera)
        /// mà không tự ý đổi RenderMode người dùng đã chọn trên Inspector.
        /// </summary>
        public void ConfigureCanvasForSceneCamera(Camera targetCamera = null)
        {
            if (_canvas == null) return;
            if (_canvas.renderMode != RenderMode.ScreenSpaceCamera) return;

            Camera cam = targetCamera != null
                ? targetCamera
                : (_manager != null && _manager.MainCamera != null ? _manager.MainCamera : Camera.main);
            if (cam == null) cam = FindAnyObjectByType<Camera>();
            if (cam != null) _canvas.worldCamera = cam;
        }

        // ==================== SỰ KIỆN NÚT BẤM HIỂN THỊ TRÊN INSPECTOR (PERSISTENT ONCLICK) ====================
        public void OnClickNewGame() => ResolveManager()?.OpenPreGameSetup();
        public void OnClickContinue() => ResolveManager()?.ContinueSavedGame();
        public void OnClickOpenMerchant() => ResolveManager()?.OpenMerchantShop();

        public void OnClickExitGame()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        public void OnClickSelectHero(int heroIndex)
        {
            GrindAndGloryManager mgr = ResolveManager();
            if (mgr == null || heroIndex < 0 || heroIndex >= GameDatabase.Heroes.Count) return;
            if (AudioManager.Instance != null) AudioManager.Instance.PlaySfx("sfx_button");
            mgr.SelectedHero = GameDatabase.Heroes[heroIndex].Id;
            RefreshSetupHighlight();
        }

        public void OnClickSelectStage(int stageNumber)
        {
            GrindAndGloryManager mgr = ResolveManager();
            if (mgr == null) return;
            if (AudioManager.Instance != null) AudioManager.Instance.PlaySfx("sfx_button");
            mgr.SelectedStageNumber = Mathf.Clamp(stageNumber, 1, 3);
            RefreshSetupHighlight();
        }

        public void OnClickBackToMainMenu() => ResolveManager()?.OpenMainMenu();
        public void OnClickQuickDemoUnlock() => ResolveManager()?.UnlockAllAndGrantDemoResources();

        public void OnClickStartBattle()
        {
            GrindAndGloryManager mgr = ResolveManager();
            if (mgr == null) return;
            mgr.StartStageBattle(mgr.SelectedHero, mgr.SelectedStageNumber);
        }

        public void OnClickBuyShopUpgrade(int shopSlotIndex)
        {
            GrindAndGloryManager mgr = ResolveManager();
            if (mgr == null || shopSlotIndex < 0 || shopSlotIndex >= ShopPrefKeys.Length) return;

            string prefKey = ShopPrefKeys[shopSlotIndex];
            if (mgr.TrySpendGold(100))
            {
                int cur = SaveSystem.GetShopLevel(prefKey);
                SaveSystem.SetShopLevel(prefKey, cur + 1);
                if (AudioManager.Instance != null) AudioManager.Instance.PlaySfx("sfx_levelup", 0.75f);
                RefreshMerchantShopUI();
            }
            else if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlaySfx("sfx_hit", 0.5f);
            }
        }

        public void OnClickPauseGame() => ResolveManager()?.TogglePauseMenu(true);
        public void OnClickResumeGame() => ResolveManager()?.TogglePauseMenu(false);
        public void OnClickSelectUpgradeCard(int cardIndex) => ResolveManager()?.SelectUpgradeCard(cardIndex);

        public void OnClickToggleBgm()
        {
            if (AudioManager.Instance == null) return;
            float next = AudioManager.Instance.BgmVolume > 0.1f ? 0f : 0.55f;
            AudioManager.Instance.SetBgmVolume(next);
            ShowBanner($"Âm lượng Nhạc nền (BGM): {(next > 0f ? "BẬT" : "TẮT")}");
        }

        public void OnClickToggleSfx()
        {
            if (AudioManager.Instance == null) return;
            float next = AudioManager.Instance.SfxVolume > 0.1f ? 0f : 0.75f;
            AudioManager.Instance.SetSfxVolume(next);
            AudioManager.Instance.PlaySfx("sfx_button");
        }

        public void OnClickTestLevelUp()
        {
            GrindAndGloryManager mgr = ResolveManager();
            if (mgr != null) mgr.TogglePauseMenu(false);
            if (PlayerController.Instance != null)
            {
                int needed = GameDatabase.GetCumulativeExpThreshold(PlayerController.Instance.CurrentLevel) - PlayerController.Instance.TotalExp;
                PlayerController.Instance.GainExp(Mathf.Max(1, needed));
            }
        }

        public void OnClickTestAddKills()
        {
            GrindAndGloryManager mgr = ResolveManager();
            if (mgr == null) return;
            mgr.TogglePauseMenu(false);
            mgr.DebugAddKills(50);
        }

        public void OnClickTestSpawnMiniBoss()
        {
            GrindAndGloryManager mgr = ResolveManager();
            if (mgr == null) return;
            mgr.TogglePauseMenu(false);
            mgr.SpawnStageMiniBoss();
        }

        public void OnClickTestSpawnFinalBoss()
        {
            GrindAndGloryManager mgr = ResolveManager();
            if (mgr == null) return;
            mgr.TogglePauseMenu(false);
            mgr.SpawnStageFinalBoss();
        }

        public void OnClickTestToggleGodMode()
        {
            if (PlayerController.Instance == null) return;
            PlayerController.Instance.Heal(9999f, false);
            PlayerController.Instance.CleanseStatusEffects();
            PlayerController.Instance.GodMode = !PlayerController.Instance.GodMode;
            if (_pauseGodModeBtnText != null)
            {
                _pauseGodModeBtnText.text = $"Hồi Đầy HP & Bật/Tắt Bất Tử (God Mode: {(PlayerController.Instance.GodMode ? "ĐANG BẬT" : "TẮT")})";
            }
        }

        public void OnClickRetryStage()
        {
            GrindAndGloryManager mgr = ResolveManager();
            if (mgr == null) return;
            mgr.StartStageBattle(mgr.SelectedHero, mgr.SelectedStageNumber);
        }

        public void OnClickResetSave()
        {
            GrindAndGloryManager mgr = ResolveManager();
            if (mgr == null) return;

            if (_resetSaveConfirmTimer > 0f)
            {
                _resetSaveConfirmTimer = 0f;
                if (_resetSaveBtnText != null) _resetSaveBtnText.text = "Xóa Dữ Liệu Lưu (save_data.json)";
                mgr.ResetAllSavedProgress();
            }
            else
            {
                _resetSaveConfirmTimer = 4.0f;
                if (_resetSaveBtnText != null) _resetSaveBtnText.text = "BẤM LẦN NỮA ĐỂ XÁC NHẬN XÓA TOÀN BỘ LƯU!";
                if (AudioManager.Instance != null) AudioManager.Instance.PlaySfx("sfx_button", 0.7f);
            }
        }

        public void OnClickNextStage()
        {
            GrindAndGloryManager mgr = ResolveManager();
            if (mgr == null) return;
            int nextStage = Mathf.Clamp(mgr.SelectedStageNumber + 1, 1, 3);
            mgr.StartStageBattle(mgr.SelectedHero, nextStage);
        }

        public void OnClickDefeatOpenShop() => ResolveManager()?.OpenMerchantFromAnyScene();

        /// <summary>
        /// Chỉ gắn listener dự phòng nếu nút bấm trên Inspector CHƯA có sẵn Persistent Event nào,
        /// đảm bảo giữ nguyên 100% sự kiện OnClick() người dùng đã kéo thả trên Inspector!
        /// </summary>
        private static void BindFallbackIfEmpty(UnityEngine.UI.Button btn, UnityEngine.Events.UnityAction action)
        {
            if (btn == null || action == null) return;
            if (btn.onClick.GetPersistentEventCount() > 0) return;
            btn.onClick.RemoveListener(action);
            btn.onClick.AddListener(action);
        }

        private static void DisableKeyboardSubmitNavigation(UnityEngine.UI.Button btn)
        {
            if (btn == null) return;
            UnityEngine.UI.Navigation nav = btn.navigation;
            if (nav.mode != UnityEngine.UI.Navigation.Mode.None)
            {
                nav.mode = UnityEngine.UI.Navigation.Mode.None;
                btn.navigation = nav;
            }
        }

        private void EnsureFallbackButtonListeners()
        {
            BindFallbackIfEmpty(_btnNewGame, OnClickNewGame);
            BindFallbackIfEmpty(_btnContinue, OnClickContinue);
            BindFallbackIfEmpty(_btnMerchant, OnClickOpenMerchant);
            BindFallbackIfEmpty(_btnExit, OnClickExitGame);

            for (int i = 0; i < 3; i++)
            {
                int heroIdx = i;
                if (_heroCardButtons != null && i < _heroCardButtons.Length)
                    BindFallbackIfEmpty(_heroCardButtons[i], () => OnClickSelectHero(heroIdx));

                int stageNum = i + 1;
                if (_stageCardButtons != null && i < _stageCardButtons.Length)
                    BindFallbackIfEmpty(_stageCardButtons[i], () => OnClickSelectStage(stageNum));

                int cardIdx = i;
                if (_upgradeCardButtons != null && i < _upgradeCardButtons.Length)
                {
                    DisableKeyboardSubmitNavigation(_upgradeCardButtons[i]);
                    BindFallbackIfEmpty(_upgradeCardButtons[i], () => OnClickSelectUpgradeCard(cardIdx));
                }
            }

            BindFallbackIfEmpty(_btnBackMenu, OnClickBackToMainMenu);
            BindFallbackIfEmpty(_btnQuickDemoUnlock, OnClickQuickDemoUnlock);
            BindFallbackIfEmpty(_btnStartBattle, OnClickStartBattle);

            for (int i = 0; i < 4; i++)
            {
                int shopIdx = i;
                if (_shopBuyButtons != null && i < _shopBuyButtons.Length)
                    BindFallbackIfEmpty(_shopBuyButtons[i], () => OnClickBuyShopUpgrade(shopIdx));
            }

            BindFallbackIfEmpty(_btnShopGrantGold, OnClickQuickDemoUnlock);
            BindFallbackIfEmpty(_btnCloseShop, OnClickBackToMainMenu);
            DisableKeyboardSubmitNavigation(_btnHudPause);
            BindFallbackIfEmpty(_btnHudPause, OnClickPauseGame);

            BindFallbackIfEmpty(_btnBgmToggle, OnClickToggleBgm);
            BindFallbackIfEmpty(_btnSfxToggle, OnClickToggleSfx);
            BindFallbackIfEmpty(_btnTestLvUp, OnClickTestLevelUp);
            BindFallbackIfEmpty(_btnTestAddKills, OnClickTestAddKills);
            BindFallbackIfEmpty(_btnTestMiniBoss, OnClickTestSpawnMiniBoss);
            BindFallbackIfEmpty(_btnTestFinalBoss, OnClickTestSpawnFinalBoss);
            BindFallbackIfEmpty(_btnTestGodMode, OnClickTestToggleGodMode);
            BindFallbackIfEmpty(_btnResume, OnClickResumeGame);
            BindFallbackIfEmpty(_btnRetryStage, OnClickRetryStage);
            BindFallbackIfEmpty(_btnPauseToMenu, OnClickBackToMainMenu);
            BindFallbackIfEmpty(_btnResetSave, OnClickResetSave);

            BindFallbackIfEmpty(_btnNextStage, OnClickNextStage);
            BindFallbackIfEmpty(_btnWinMainMenu, OnClickBackToMainMenu);
            BindFallbackIfEmpty(_btnRetry, OnClickRetryStage);
            BindFallbackIfEmpty(_btnDefeatShop, OnClickDefeatOpenShop);
            BindFallbackIfEmpty(_btnDefeatMenu, OnClickBackToMainMenu);
        }

        // ==================== ĐỒNG BỘ TRẠNG THÁI & CẬP NHẬT DỮ LIỆU GIAO DIỆN ====================
        public void SetEditorActivePanel(GameFlowState st)
        {
            if (_mainMenuPanel != null) _mainMenuPanel.SetActive(st == GameFlowState.MainMenu);
            if (_setupPanel != null) _setupPanel.SetActive(st == GameFlowState.PreGameSetup);
            if (_merchantPanel != null) _merchantPanel.SetActive(st == GameFlowState.MerchantShop);

            bool showHud = st == GameFlowState.Playing || st == GameFlowState.LevelUpSelection || st == GameFlowState.Paused;
            if (_hudPanel != null) _hudPanel.SetActive(showHud);
            if (_levelUpPanel != null) _levelUpPanel.SetActive(st == GameFlowState.LevelUpSelection);
            if (_pausePanel != null) _pausePanel.SetActive(st == GameFlowState.Paused);
            if (_victoryPanel != null) _victoryPanel.SetActive(st == GameFlowState.Victory);
            if (_defeatPanel != null) _defeatPanel.SetActive(st == GameFlowState.Defeat);
        }

        public void RefreshStateUI()
        {
            GrindAndGloryManager mgr = ResolveManager();
            if (mgr == null) return;
            GameFlowState st = mgr.State;

            SetEditorActivePanel(st);

            if (st == GameFlowState.MainMenu)
            {
                RefreshMainMenuShowcase();
            }
            else if (st == GameFlowState.PreGameSetup)
            {
                RefreshSetupCardsDataIfEnabled();
                RefreshSetupHighlight();
            }
            else if (st == GameFlowState.MerchantShop)
            {
                RefreshMerchantShopUI();
            }
            else if (st == GameFlowState.Victory)
            {
                PopulateVictoryScreen();
            }
            else if (st == GameFlowState.Defeat)
            {
                PopulateDefeatScreen();
            }

            if (EventSystem.current != null)
            {
                EventSystem.current.SetSelectedGameObject(null);
            }

            _lastEquipmentHash = -1;
            if (Application.isPlaying && _hudPanel != null && _hudPanel.activeSelf)
            {
                UpdateLiveGameplayHud(mgr);
            }
        }

        private void RefreshMainMenuShowcase()
        {
            if (!_syncSetupCardsFromDatabase) return;
            for (int i = 0; i < 3 && i < GameDatabase.Heroes.Count; i++)
            {
                HeroDefinition h = GameDatabase.Heroes[i];
                if (_menuShowcasePortraits != null && i < _menuShowcasePortraits.Length && _menuShowcasePortraits[i] != null)
                {
                    Sprite sp = GameDatabase.GetHeroPortraitSprite(h.Id);
                    if (sp != null) _menuShowcasePortraits[i].sprite = sp;
                }
                if (_menuShowcaseNames != null && i < _menuShowcaseNames.Length && _menuShowcaseNames[i] != null)
                {
                    _menuShowcaseNames[i].text = h.DisplayName.Split('(')[0].Trim();
                }
            }
        }

        private void RefreshSetupCardsDataIfEnabled()
        {
            if (!_syncSetupCardsFromDatabase) return;

            for (int i = 0; i < 3 && i < GameDatabase.Heroes.Count; i++)
            {
                HeroDefinition h = GameDatabase.Heroes[i];
                if (_heroCardPortraits != null && i < _heroCardPortraits.Length && _heroCardPortraits[i] != null)
                {
                    Sprite sp = GameDatabase.GetHeroPortraitSprite(h.Id);
                    if (sp != null) _heroCardPortraits[i].sprite = sp;
                }
                if (GameDatabase.Weapons.TryGetValue(h.StartingWeaponId, out WeaponDefinition mainW))
                {
                    if (_heroCardWeaponIcons != null && i < _heroCardWeaponIcons.Length && _heroCardWeaponIcons[i] != null)
                    {
                        Sprite wsp = GameDatabase.GetWeaponIconSprite(mainW.Id);
                        if (wsp != null) _heroCardWeaponIcons[i].sprite = wsp;
                    }
                    if (_heroCardWeaponLabels != null && i < _heroCardWeaponLabels.Length && _heroCardWeaponLabels[i] != null)
                    {
                        _heroCardWeaponLabels[i].text = mainW.DisplayName;
                    }
                }
                if (_heroCardNameTexts != null && i < _heroCardNameTexts.Length && _heroCardNameTexts[i] != null)
                {
                    _heroCardNameTexts[i].text = $"{h.DisplayName.Split('(')[0].Trim()}\n<size=36><color=#7FD8FF>{h.RoleTitle}</color></size>";
                }
                if (_heroCardStatsTexts != null && i < _heroCardStatsTexts.Length && _heroCardStatsTexts[i] != null)
                {
                    _heroCardStatsTexts[i].text = $"Máu  {h.BaseHP}\nSức mạnh  {h.BaseAttack}\nTốc độ  {h.BaseSpeed}";
                }
            }

            for (int i = 0; i < 3 && i < GameDatabase.Stages.Count; i++)
            {
                StageDefinition s = GameDatabase.Stages[i];
                if (_stageCardPreviews != null && i < _stageCardPreviews.Length && _stageCardPreviews[i] != null)
                {
                    Sprite psp = GameDatabase.GetStagePreviewSprite(s.StageNumber);
                    if (psp != null) _stageCardPreviews[i].sprite = psp;
                }
                if (_stageCardBossIcons != null && i < _stageCardBossIcons.Length && _stageCardBossIcons[i] != null)
                {
                    Sprite bsp = GameDatabase.GetMonsterPortraitSprite(s.FinalBossId);
                    if (bsp != null) _stageCardBossIcons[i].sprite = bsp;
                }
                if (_stageCardTitleTexts != null && i < _stageCardTitleTexts.Length && _stageCardTitleTexts[i] != null)
                {
                    _stageCardTitleTexts[i].text = $"{s.Title} ({s.ChapterCode})";
                }
                if (_stageCardInfoTexts != null && i < _stageCardInfoTexts.Length && _stageCardInfoTexts[i] != null)
                {
                    _stageCardInfoTexts[i].text = $"Hạ {s.FinalBossKillsRequired} quái và đánh bại trùm.\n\nTrùm phụ: {s.MiniBossKillsRequired} quái";
                }
            }
        }

        private void RefreshSetupHighlight()
        {
            GrindAndGloryManager mgr = ResolveManager();
            if (mgr == null) return;

            for (int i = 0; i < 3; i++)
            {
                bool heroSel = (int)mgr.SelectedHero == i;
                if (_heroCardBorders != null && i < _heroCardBorders.Length && _heroCardBorders[i] != null)
                {
                    _heroCardBorders[i].color = heroSel ? _selectedHeroCardColor : _unselectedCardColor;
                }

                bool stageSel = mgr.SelectedStageNumber == i + 1;
                if (_stageCardBorders != null && i < _stageCardBorders.Length && _stageCardBorders[i] != null)
                {
                    _stageCardBorders[i].color = stageSel ? _selectedStageCardColor : _unselectedCardColor;
                }
            }

            HeroDefinition h = GameDatabase.GetHero(mgr.SelectedHero);
            StageDefinition s = GameDatabase.GetStage(mgr.SelectedStageNumber);
            if (!GameDatabase.Weapons.TryGetValue(h.StartingWeaponId, out WeaponDefinition w)) return;
            if (_setupSummaryText != null)
            {
                _setupSummaryText.text = $"Đang chọn: Nhân vật [{h.DisplayName.Split('(')[0].Trim()}] - Vũ khí chính [{w.DisplayName}]  |  Bản đồ [{s.Title}] (Mốc thắng: {s.FinalBossKillsRequired} Kills + Hạ Final Boss)";
            }
        }

        private void RefreshMerchantShopUI()
        {
            GrindAndGloryManager mgr = ResolveManager();
            if (_merchantGoldText != null && mgr != null)
            {
                _merchantGoldText.text = $"Vàng tích lũy hiện có: {mgr.TotalSavedGold} Gold";
            }
            for (int i = 0; i < ShopPrefKeys.Length; i++)
            {
                if (_shopLevelTexts != null && i < _shopLevelTexts.Length && _shopLevelTexts[i] != null)
                {
                    _shopLevelTexts[i].text = $"Cấp: +{SaveSystem.GetShopLevel(ShopPrefKeys[i])}";
                }
            }
        }

        public void TriggerControlsHintFade()
        {
            if (_controlsHintObj == null) return;
            _controlsHintObj.SetActive(true);
            if (_controlsHintGroup != null) _controlsHintGroup.alpha = 1f;
            _controlsHintTimer = 8.0f;
        }

        public void ShowLevelUpCards(List<UpgradeOption> options)
        {
            RefreshStateUI();
            GrindAndGloryManager mgr = ResolveManager();
            if (PlayerController.Instance != null && _levelUpHeaderText != null)
            {
                string extra = (mgr != null && mgr.PendingLevelUps > 0) ? $" (CÒN +{mgr.PendingLevelUps} LƯỢT CHỌN)" : "";
                _levelUpHeaderText.text = $"LÊN CẤP LEVEL {PlayerController.Instance.CurrentLevel}! CHỌN 1 NÂNG CẤP VŨ KHÍ / KỸ NĂNG{extra}";
            }

            for (int i = 0; i < 3; i++)
            {
                if (options == null || i >= options.Count) continue;
                UpgradeOption opt = options[i];
                if (_upgradeCardIcons != null && i < _upgradeCardIcons.Length && _upgradeCardIcons[i] != null)
                {
                    Sprite sp = opt.IsWeapon
                        ? GameDatabase.GetWeaponIconSprite(opt.ItemId)
                        : GameDatabase.GetPassiveIconSprite(opt.ItemId);
                    if (sp == null) sp = ResourceCache.GetSprite(opt.IconPath, 64f);
                    _upgradeCardIcons[i].sprite = sp;
                }
                if (_upgradeCardHeaderBars != null && i < _upgradeCardHeaderBars.Length && _upgradeCardHeaderBars[i] != null &&
                    _upgradeRibbonColors != null && _upgradeRibbonColors.Length > 0)
                {
                    int colIdx = Mathf.Clamp(opt.CardStyleIndex, 0, _upgradeRibbonColors.Length - 1);
                    _upgradeCardHeaderBars[i].color = _upgradeRibbonColors[colIdx];
                }
                if (_upgradeCardTitles != null && i < _upgradeCardTitles.Length && _upgradeCardTitles[i] != null)
                    _upgradeCardTitles[i].text = opt.Title;
                if (_upgradeCardSubtitles != null && i < _upgradeCardSubtitles.Length && _upgradeCardSubtitles[i] != null)
                    _upgradeCardSubtitles[i].text = opt.Subtitle;
                if (_upgradeCardDescs != null && i < _upgradeCardDescs.Length && _upgradeCardDescs[i] != null)
                    _upgradeCardDescs[i].text = opt.Description;
            }
        }

        private void PopulateVictoryScreen()
        {
            GrindAndGloryManager mgr = ResolveManager();
            if (mgr == null || _victoryTitleText == null || _victoryDetailText == null) return;

            StageDefinition stg = mgr.CurrentStage ?? GameDatabase.GetStage(1);
            PlayerController p = PlayerController.Instance;
            int lv = p != null ? p.CurrentLevel : 1;
            int mins = Mathf.FloorToInt(mgr.StageElapsedTime / 60f);
            int secs = Mathf.FloorToInt(mgr.StageElapsedTime % 60f);
            string combatStats =
                $"<color=#FFE066>• Nhân vật:</color> {GameDatabase.GetHero(mgr.SelectedHero).DisplayName} (Level {lv})  |  <color=#88E5FF>Thời gian:</color> {mins:00}:{secs:00}\n" +
                $"<color=#7FFFD4>• Quái tiêu diệt:</color> {mgr.CurrentKills} Kills  |  <color=#FFD700>Vàng trận này:</color> +{mgr.SessionGold}G (Tổng: {mgr.TotalSavedGold}G)\n" +
                $"<color=#FFAE66>• Tổng sát thương:</color> {Mathf.RoundToInt(mgr.TotalDamageDealt):N0} DMG (<color=#FFE066>{mgr.TotalCritHits} Chí mạng</color>)\n" +
                $"<color=#99FFAA>• Vũ khí MVP:</color> {mgr.GetMvpWeaponSummary()}";

            if (mgr.SelectedStageNumber >= 3)
            {
                _victoryTitleText.text = "CHIẾN THẮNG TOÀN BỘ GAME GRIND AND GLORY!";
                _victoryDetailText.text =
                    "Chúc mừng nhà mạo hiểm gia! Bạn đã đánh bại <b>Herald of Death</b>, đóng Cổng Địa Ngục và khôi phục bình yên cho vùng đất <b>Astral</b>!\n\n" +
                    combatStats;
                if (_victoryNextStageBtnObj != null) _victoryNextStageBtnObj.SetActive(false);
            }
            else
            {
                _victoryTitleText.text = $"CHIẾN THẮNG {stg.Title.ToUpper()}!";
                _victoryDetailText.text =
                    $"Bạn đã vượt qua <b>{stg.Title}</b> và tiêu diệt Final Boss <b>{GameDatabase.Monsters[stg.FinalBossId].DisplayName}</b>!\n\n" +
                    combatStats;
                if (_victoryNextStageBtnObj != null) _victoryNextStageBtnObj.SetActive(true);
            }
        }

        private void PopulateDefeatScreen()
        {
            GrindAndGloryManager mgr = ResolveManager();
            if (mgr == null || _defeatDetailText == null) return;

            var snap = GrindAndGloryManager.LastDefeatSnapshot;
            bool useSnap = snap.HasSnapshot;

            HeroId heroId = useSnap ? snap.Hero : mgr.SelectedHero;
            HeroDefinition hDef = GameDatabase.GetHero(heroId);
            StageDefinition stg = mgr.CurrentStage ?? GameDatabase.GetStage(useSnap ? snap.StageNumber : mgr.SelectedStageNumber);
            PlayerController p = PlayerController.Instance;

            int lv = useSnap ? snap.LevelReached : (p != null ? p.CurrentLevel : 1);
            int kills = useSnap ? snap.Kills : mgr.CurrentKills;
            int targetKills = useSnap ? snap.FinalBossKillsRequired : stg.FinalBossKillsRequired;
            int sessGold = useSnap ? snap.SessionGold : mgr.SessionGold;
            float elapsed = useSnap ? snap.ElapsedSeconds : mgr.StageElapsedTime;
            float totalDmg = useSnap ? snap.TotalDamageDealt : mgr.TotalDamageDealt;
            int crits = useSnap ? snap.TotalCritHits : mgr.TotalCritHits;
            string mvp = useSnap && !string.IsNullOrEmpty(snap.MvpWeaponSummary) ? snap.MvpWeaponSummary : mgr.GetMvpWeaponSummary();
            string stageTitle = useSnap && !string.IsNullOrEmpty(snap.StageTitle) ? snap.StageTitle : stg.Title;

            int mins = Mathf.FloorToInt(elapsed / 60f);
            int secs = Mathf.FloorToInt(elapsed % 60f);

            if (_defeatHeroPortrait != null && hDef != null)
            {
                _defeatHeroPortrait.sprite = GameDatabase.GetHeroPortraitSprite(heroId);
            }
            if (_defeatHeroBadgeText != null && hDef != null)
            {
                _defeatHeroBadgeText.text = $"{hDef.CodeName}\n<color=#88E5FF>Level {lv}</color>";
            }

            _defeatDetailText.text =
                $"<color=#FF8888><b>ĐỊA ĐIỂM:</b></color> <b>{stageTitle}</b>\n" +
                $"Nhà mạo hiểm gia <b>{hDef?.CodeName}</b> đã gục ngã khi lượng máu (HP) về 0.\n\n" +
                $"<color=#FFE066>• Cấp độ đạt được:</color> Level {lv}  |  <color=#88E5FF>Thời gian sống sót:</color> {mins:00}:{secs:00}\n" +
                $"<color=#7FFFD4>• Quái tiêu diệt:</color> {kills} / {targetKills} Kills  |  <color=#FFD700>Vàng trận này:</color> +{sessGold}G (Tổng: {mgr.TotalSavedGold}G)\n" +
                $"<color=#FFAE66>• Tổng sát thương:</color> {Mathf.RoundToInt(totalDmg):N0} DMG (<color=#FFE066>{crits} Chí mạng</color>)\n" +
                $"<color=#99FFAA>• Vũ khí MVP:</color> {mvp}";
        }

        public void ShowBanner(string message)
        {
            if (_bannerObj == null || _bannerText == null) return;
            _bannerText.text = message;
            _bannerObj.SetActive(true);
            _bannerTimer = 4.2f;
        }

        private void Update()
        {
            if (!Application.isPlaying) return;
            float unscaledDt = Time.unscaledDeltaTime;

            if (_bannerTimer > 0f)
            {
                _bannerTimer -= unscaledDt;
                if (_bannerTimer <= 0f && _bannerObj != null)
                {
                    _bannerObj.SetActive(false);
                }
            }

            if (_controlsHintTimer > 0f && _controlsHintObj != null)
            {
                _controlsHintTimer -= unscaledDt;
                if (_controlsHintGroup != null)
                {
                    _controlsHintGroup.alpha = _controlsHintTimer < 1.5f
                        ? Mathf.Clamp01(_controlsHintTimer / 1.5f) : 1f;
                }
                if (_controlsHintTimer <= 0f)
                {
                    _controlsHintObj.SetActive(false);
                }
            }

            if (_resetSaveConfirmTimer > 0f)
            {
                _resetSaveConfirmTimer -= unscaledDt;
                if (_resetSaveConfirmTimer <= 0f && _resetSaveBtnText != null)
                {
                    _resetSaveBtnText.text = "Xóa Dữ Liệu Lưu (save_data.json)";
                }
            }

            GrindAndGloryManager mgr = ResolveManager();
            if (mgr == null || _hudPanel == null || !_hudPanel.activeSelf) return;
            UpdateLiveGameplayHud(mgr);
        }

        private static void ApplyBarRatio(UnityEngine.UI.Image fillImage, UnityEngine.UI.Slider optionalSlider, float ratio)
        {
            float clamped = Mathf.Clamp01(ratio);
            if (optionalSlider != null)
            {
                optionalSlider.normalizedValue = clamped;
            }
            if (fillImage == null) return;

            if (fillImage.type == UnityEngine.UI.Image.Type.Filled)
            {
                fillImage.fillAmount = clamped;
            }
            else
            {
                RectTransform parentRt = fillImage.transform.parent as RectTransform;
                float fullWidth = parentRt != null && parentRt.rect.width > 1f
                    ? parentRt.rect.width
                    : fillImage.rectTransform.sizeDelta.x;
                fillImage.rectTransform.sizeDelta = new Vector2(fullWidth * clamped, fillImage.rectTransform.sizeDelta.y);
            }
        }

        private void UpdateLiveGameplayHud(GrindAndGloryManager mgr)
        {
            PlayerController p = PlayerController.Instance;
            StageDefinition stg = mgr.CurrentStage;
            if (p == null || p.HeroDef == null || stg == null) return;

            if (_hudHeroPortrait != null) _hudHeroPortrait.sprite = GameDatabase.GetHeroPortraitSprite(p.HeroDef.Id);
            if (_hudLevelText != null) _hudLevelText.text = $"LV. {p.CurrentLevel} — {p.HeroDef.CodeName} ({p.HeroDef.RoleTitle})";

            float hpRatio = Mathf.Clamp01(p.CurrentHP / Mathf.Max(1f, p.MaxHP));
            ApplyBarRatio(_hudHpFill, _hudHpSlider, hpRatio);
            if (_hudHpText != null) _hudHpText.text = $"HP: {Mathf.CeilToInt(p.CurrentHP)} / {Mathf.CeilToInt(p.MaxHP)}";

            int prevExp = GameDatabase.GetCumulativeExpThreshold(p.CurrentLevel - 1);
            int nextExp = GameDatabase.GetCumulativeExpThreshold(p.CurrentLevel);
            int curInLv = Mathf.Max(0, p.TotalExp - prevExp);
            int reqInLv = Mathf.Max(1, nextExp - prevExp);
            float expRatio = Mathf.Clamp01((float)curInLv / reqInLv);
            ApplyBarRatio(_hudExpFill, _hudExpSlider, expRatio);
            if (_hudExpText != null) _hudExpText.text = $"EXP: {p.TotalExp} / {nextExp} (+{reqInLv - curInLv} lên Lv.{p.CurrentLevel + 1})";

            if (_hudStatsText != null)
                _hudStatsText.text = $"{p.HeroDef.AttackStatLabel}: {p.BaseAttackStat:0.#} | END: {p.GetEffectiveEndurance():0.#} | SPD: {p.GetEffectiveMoveSpeed():F1}";

            string dashStatus = p.DashCooldownRemaining <= 0.01f
                ? "<color=#66FF99>[Space] Lướt: SẴN SÀNG</color>"
                : $"<color=#FFD166>[Space] Lướt: {p.DashCooldownRemaining:F1}s</color>";
            string aimStatus = p.AimMode == PlayerAimMode.MouseCursor
                ? "<color=#FFE066>[T] Ngắm: CHUỘT</color>"
                : (p.AimMode == PlayerAimMode.AutoTarget ? "<color=#7FD8FF>[T] Ngắm: TỰ ĐỘNG</color>" : "<color=#CCCCCC>[T] Ngắm: HƯỚNG ĐI</color>");
            string buffs = "";
            if (p.GodMode) buffs += " <color=#FFE066>[BẤT TỬ]</color>";
            if (p.EggSpeedBuffRemaining > 0f) buffs += $" <color=#66FFFF>[TĂNG TỐC {p.EggSpeedBuffRemaining:F1}s]</color>";
            if (p.PlayerBurnRemaining > 0f) buffs += " <color=#FF8844>[BỎNG]</color>";
            if (p.PlayerBleedRemaining > 0f) buffs += " <color=#FF4466>[CHẢY MÁU]</color>";
            if (_hudDashAndBuffText != null) _hudDashAndBuffText.text = $"{dashStatus}  |  {aimStatus}{buffs}";

            if (_hudKillCounterText != null) _hudKillCounterText.text = $"QUÁI TIÊU DIỆT: {mgr.CurrentKills} / {stg.FinalBossKillsRequired}";
            string miniStatus = mgr.MiniBossDefeated ? "<color=#66FF88>Đã hạ Mini Boss</color>" : $"Mini Boss: {mgr.CurrentKills}/{stg.MiniBossKillsRequired}";
            string finalStatus = mgr.FinalBossSpawned ? "<color=#FF6666>ĐANG ĐẤU FINAL BOSS!</color>" : $"Final Boss: {mgr.CurrentKills}/{stg.FinalBossKillsRequired}";
            if (_hudBossProgressText != null) _hudBossProgressText.text = $"{miniStatus}  •  {finalStatus}";

            if (_hudRadarTrackerText != null) _hudRadarTrackerText.text = BuildRadarStatusString(mgr, p);

            int mins = Mathf.FloorToInt(mgr.StageElapsedTime / 60f);
            int secs = Mathf.FloorToInt(mgr.StageElapsedTime % 60f);
            if (_hudGoldAndTimeText != null) _hudGoldAndTimeText.text = $"Vàng: {mgr.TotalSavedGold}G  |  {mins:00}:{secs:00}";

            // Boss Bar
            if (_hudBossBarObj != null)
            {
                if (mgr.ActiveBoss != null && !mgr.ActiveBoss.IsDead)
                {
                    _hudBossBarObj.SetActive(true);
                    EnemyController boss = mgr.ActiveBoss;
                    string tag = boss.Definition.Category == MonsterCategory.FinalBoss ? "FINAL BOSS" : "MINI BOSS";
                    if (_hudBossNameText != null) _hudBossNameText.text = $"{tag}: {boss.Definition.DisplayName.ToUpper()}";
                    float bRatio = Mathf.Clamp01(boss.CurrentHP / Mathf.Max(1f, boss.MaxHP));
                    ApplyBarRatio(_hudBossHpFill, _hudBossHpSlider, bRatio);
                    if (_hudBossHpValueText != null) _hudBossHpValueText.text = $"{Mathf.CeilToInt(boss.CurrentHP)} / {Mathf.CeilToInt(boss.MaxHP)}";
                }
                else
                {
                    _hudBossBarObj.SetActive(false);
                }
            }

            // Cập nhật dữ liệu lên các ô EquipmentSlotUI kéo thả có sẵn (KHÔNG Destroy / KHÔNG tạo mới GameObject)
            int hash = ComputeEquipmentHash(p);
            if (hash != _lastEquipmentHash)
            {
                _lastEquipmentHash = hash;
                RefreshEquipmentSlotsInPlace(p);
            }
        }

        private void RefreshEquipmentSlotsInPlace(PlayerController p)
        {
            CacheEquipmentSlotsIfUnbound();

            if (_weaponSlots != null)
            {
                for (int i = 0; i < _weaponSlots.Length; i++)
                {
                    EquipmentSlotUI slot = _weaponSlots[i];
                    if (slot == null) continue;

                    if (i < p.WeaponOrder.Count)
                    {
                        string wId = p.WeaponOrder[i];
                        int lv = p.GetWeaponLevel(wId);
                        float dmg = p.GetComputedWeaponDamage(wId);
                        Sprite icon = GameDatabase.GetWeaponIconSprite(wId);
                        slot.ApplyWeaponState(true, icon, lv, dmg);
                    }
                    else
                    {
                        slot.ApplyWeaponState(false, null, 0, 0f);
                    }
                }
            }

            if (_passiveSlots != null)
            {
                for (int i = 0; i < _passiveSlots.Length; i++)
                {
                    EquipmentSlotUI slot = _passiveSlots[i];
                    if (slot == null) continue;

                    string pid = !string.IsNullOrEmpty(slot.PresetPassiveId)
                        ? slot.PresetPassiveId
                        : (i < DefaultPassiveSlotOrder.Length ? DefaultPassiveSlotOrder[i] : "");
                    if (string.IsNullOrEmpty(pid) || !GameDatabase.PassiveSkills.ContainsKey(pid)) continue;

                    int lv = p.GetPassiveLevel(pid);
                    Sprite icon = GameDatabase.GetPassiveIconSprite(pid);
                    slot.ApplyPassiveState(icon, lv);
                }
            }
        }

        private static string BuildRadarStatusString(GrindAndGloryManager mgr, PlayerController p)
        {
            Vector2 pPos = p.transform.position;

            for (int i = 0; i < DropItemController.ActiveDrops.Count; i++)
            {
                DropItemController d = DropItemController.ActiveDrops[i];
                if (d != null && d.ItemType == DropItemType.ItemBox)
                {
                    Vector2 diff = (Vector2)d.transform.position - pPos;
                    return $"<color=#FFE066>★ RƯƠNG VŨ KHÍ ({GetCompassArrow(diff)} {diff.magnitude:0.0}m)</color>";
                }
            }

            if (mgr.ActiveBoss != null && !mgr.ActiveBoss.IsDead)
            {
                Vector2 diff = (Vector2)mgr.ActiveBoss.transform.position - pPos;
                return $"<color=#FF7777>⚠ MỤC TIÊU BOSS: {mgr.ActiveBoss.Definition.DisplayName} ({GetCompassArrow(diff)} {diff.magnitude:0.0}m)</color>";
            }

            return $"Quái quanh khu vực: {EnemyController.ActiveEnemies.Count} mục tiêu";
        }

        private static string GetCompassArrow(Vector2 diff)
        {
            if (diff.sqrMagnitude < 0.25f) return "●";
            float angle = Mathf.Atan2(diff.y, diff.x) * Mathf.Rad2Deg;
            if (angle < 0f) angle += 360f;
            int sector = Mathf.RoundToInt(angle / 45f) % 8;
            string[] arrows = { "→ Đông", "↗ ĐB", "↑ Bắc", "↖ TB", "← Tây", "↙ TN", "↓ Nam", "↘ ĐN" };
            return arrows[sector];
        }

        private static int ComputeEquipmentHash(PlayerController p)
        {
            int h = 17 + p.CurrentLevel * 13 + Mathf.RoundToInt(p.BaseAttackStat);
            foreach (var kv in p.EquippedWeapons) h = h * 31 + kv.Key.GetHashCode() + kv.Value;
            foreach (var kv in p.EquippedPassives) h = h * 31 + kv.Key.GetHashCode() + kv.Value;
            return h;
        }
    }
}
