using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.UI;
#endif

namespace GrindAndGlory
{
    public enum UISceneScope
    {
        All = 0,
        MenuOnly = 1,
        GameplayOnly = 2,
        GameOverOnly = 3
    }

    public class GrindAndGloryUI : MonoBehaviour
    {
        private GrindAndGloryManager _manager;
        private Font _font;

        [Header("1. Master Canvas & 8 Màn hình (Kéo thả chỉnh sửa tự do trên Scene)")]
        [SerializeField] private Canvas _canvas;
        [SerializeField] private GameObject _mainMenuPanel;
        [SerializeField] private GameObject _setupPanel;
        [SerializeField] private GameObject _merchantPanel;
        [SerializeField] private GameObject _hudPanel;
        [SerializeField] private GameObject _levelUpPanel;
        [SerializeField] private GameObject _pausePanel;
        [SerializeField] private GameObject _victoryPanel;
        [SerializeField] private GameObject _defeatPanel;

        [Header("2. Nút bấm Menu Chính (MainMenuPanel)")]
        [SerializeField] private Button _btnNewGame;
        [SerializeField] private Button _btnContinue;
        [SerializeField] private Button _btnMerchant;
        [SerializeField] private Button _btnExit;

        [Header("3. Thiết lập Trước trận (PreGameSetupPanel)")]
        [SerializeField] private Image[] _heroCardBorders = new Image[3];
        [SerializeField] private Button[] _heroCardButtons = new Button[3];
        [SerializeField] private Image[] _stageCardBorders = new Image[3];
        [SerializeField] private Button[] _stageCardButtons = new Button[3];
        [SerializeField] private Text _setupSummaryText;
        [SerializeField] private Button _btnBackMenu;
        [SerializeField] private Button _btnQuickDemoUnlock;
        [SerializeField] private Button _btnStartBattle;

        [Header("4. Cửa hàng Thương gia (MerchantShopPanel)")]
        [SerializeField] private Text _merchantGoldText;
        [SerializeField] private Text[] _shopLevelTexts = new Text[4];
        [SerializeField] private Button[] _shopBuyButtons = new Button[4];
        [SerializeField] private Button _btnShopGrantGold;
        [SerializeField] private Button _btnCloseShop;

        [Header("5. Giao diện Chiến đấu (GameplayHUDPanel)")]
        [SerializeField] private Image _hudHeroPortrait;
        [SerializeField] private Text _hudLevelText;
        [SerializeField] private Image _hudHpFill;
        [SerializeField] private Text _hudHpText;
        [SerializeField] private Image _hudExpFill;
        [SerializeField] private Text _hudExpText;
        [SerializeField] private Text _hudStatsText;
        [SerializeField] private Text _hudDashAndBuffText;
        [SerializeField] private Text _hudKillCounterText;
        [SerializeField] private Text _hudBossProgressText;
        [SerializeField] private Text _hudRadarTrackerText;
        [SerializeField] private Text _hudGoldAndTimeText;
        [SerializeField] private Button _btnHudPause;

        [Header("6. Thanh máu Boss & Banner Sự kiện")]
        [SerializeField] private GameObject _hudBossBarObj;
        [SerializeField] private Text _hudBossNameText;
        [SerializeField] private Image _hudBossHpFill;
        [SerializeField] private Text _hudBossHpValueText;
        [SerializeField] private GameObject _bannerObj;
        [SerializeField] private Text _bannerText;
        private float _bannerTimer;
        [SerializeField] private GameObject _controlsHintObj;
        [SerializeField] private CanvasGroup _controlsHintGroup;
        private float _controlsHintTimer;
        [SerializeField] private OffscreenIndicatorHUD _offscreenIndicators;

        [Header("7. Khung Ô Trang bị Vũ khí & Kỹ năng Nội tại")]
        [SerializeField] private Transform _weaponSlotsContainer;
        [SerializeField] private Transform _passiveSlotsContainer;
        private int _lastEquipmentHash = -1;

        [Header("8. Bảng Chọn 3 Thẻ Nâng Cấp (LevelUpSelectionPanel)")]
        [SerializeField] private Text _levelUpHeaderText;
        [SerializeField] private Button[] _upgradeCardButtons = new Button[3];
        [SerializeField] private Image[] _upgradeCardHeaderBars = new Image[3];
        [SerializeField] private Image[] _upgradeCardIcons = new Image[3];
        [SerializeField] private Text[] _upgradeCardTitles = new Text[3];
        [SerializeField] private Text[] _upgradeCardSubtitles = new Text[3];
        [SerializeField] private Text[] _upgradeCardDescs = new Text[3];

        [Header("9. Bảng Tạm dừng & Cài đặt (PauseSettingsPanel)")]
        [SerializeField] private Button _btnBgmToggle;
        [SerializeField] private Button _btnSfxToggle;
        [SerializeField] private Button _btnTestLvUp;
        [SerializeField] private Button _btnTestAddKills;
        [SerializeField] private Button _btnTestMiniBoss;
        [SerializeField] private Button _btnTestFinalBoss;
        [SerializeField] private Button _btnTestGodMode;
        [SerializeField] private Text _pauseGodModeBtnText;
        [SerializeField] private Button _btnResume;
        [SerializeField] private Button _btnRetryStage;
        [SerializeField] private Button _btnPauseToMenu;
        [SerializeField] private Button _btnResetSave;
        [SerializeField] private Text _resetSaveBtnText;
        private float _resetSaveConfirmTimer;

        [Header("10. Màn hình Chiến thắng & Thất bại (Victory / Defeat)")]
        [SerializeField] private Text _victoryTitleText;
        [SerializeField] private Text _victoryDetailText;
        [SerializeField] private GameObject _victoryNextStageBtnObj;
        [SerializeField] private Button _btnNextStage;
        [SerializeField] private Button _btnWinMainMenu;
        [SerializeField] private Image _defeatHeroPortrait;
        [SerializeField] private Text _defeatHeroBadgeText;
        [SerializeField] private Text _defeatDetailText;
        [SerializeField] private Button _btnRetry;
        [SerializeField] private Button _btnDefeatShop;
        [SerializeField] private Button _btnDefeatMenu;

        public Canvas MasterCanvas => _canvas;

        private Font GetUIFont()
        {
            if (_font == null)
            {
#if UNITY_EDITOR
                if (!Application.isPlaying)
                {
                    _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                }
#endif
                if (_font == null)
                {
                    _font = Font.CreateDynamicFontFromOSFont(new[] { "Segoe UI", "Arial", "Tahoma" }, 32);
                }
                if (_font == null)
                {
                    _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                }
            }
            return _font;
        }

        public void InitializeUI(GrindAndGloryManager manager, bool forceRebuildHierarchy = false, UISceneScope scope = UISceneScope.All)
        {
            _manager = manager;
            GetUIFont();
            EnsureEventSystem();

            // Nếu trên Scene ĐÃ CÓ SẴN Canvas_GrindAndGloryUI (MainMenu / Stage / GameOver),
            // giữ nguyên 100% bố cục kéo thả người dùng đã sửa — chỉ đồng bộ Camera & gắn sự kiện click cho các Button!
            if (!forceRebuildHierarchy && _canvas != null && (_mainMenuPanel != null || _hudPanel != null || _defeatPanel != null))
            {
                ConfigureCanvasForSceneCamera();
                if (_hudPanel != null) EnsureOffscreenIndicators();
                WireAllButtonListeners();
                RefreshStateUI();
                return;
            }

            // Khởi tạo mới theo phạm vi của từng Scene (tách biệt hoàn toàn Menu vs Stage Gameplay vs GameOver)
            CreateMasterCanvas();
            if (scope == UISceneScope.All || scope == UISceneScope.MenuOnly)
            {
                BuildMainMenuPanel();
                BuildPreGameSetupPanel();
                BuildMerchantShopPanel();
            }
            if (scope == UISceneScope.All || scope == UISceneScope.GameplayOnly)
            {
                BuildGameplayHudPanel();
                BuildLevelUpPanel();
                BuildPauseSettingsPanel();
                BuildVictoryPanel();
            }
            if (scope == UISceneScope.All || scope == UISceneScope.GameOverOnly)
            {
                BuildDefeatPanel();
            }
            BuildEventBanner();

            WireAllButtonListeners();
            RefreshStateUI();
        }

        private void BuildEventBanner()
        {
            if (_canvas == null) return;
            _bannerObj = CreatePanel(_canvas.transform, "EventBanner", new Vector2(0.5f, 1f), new Vector2(760f, 74f), new Color(0.10f, 0.12f, 0.20f, 0.94f));
            _bannerObj.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, -145f);
            AddOutline(_bannerObj, new Color(1f, 0.82f, 0.25f, 0.9f), 2f);
            _bannerText = CreateText(_bannerObj.transform, "BannerText", "", Vector2.zero, new Vector2(730f, 66f), 19, new Color(1f, 0.92f, 0.45f), FontStyle.Bold);
            _bannerObj.SetActive(false);
        }

        private void EnsureEventSystem()
        {
            if (FindAnyObjectByType<EventSystem>() != null) return;
            GameObject esObj = new GameObject("EventSystem");
            esObj.AddComponent<EventSystem>();
#if ENABLE_INPUT_SYSTEM
            esObj.AddComponent<InputSystemUIInputModule>();
#else
            esObj.AddComponent<StandaloneInputModule>();
#endif
        }

        private static void BindButton(Button btn, UnityEngine.Events.UnityAction action)
        {
            if (btn == null) return;
            btn.onClick.RemoveAllListeners();
            if (action != null) btn.onClick.AddListener(action);
        }

        private void WireAllButtonListeners()
        {
            if (_manager == null) return;

            // 1. Main Menu
            BindButton(_btnNewGame, () => _manager.OpenPreGameSetup());
            BindButton(_btnContinue, () => _manager.ContinueSavedGame());
            BindButton(_btnMerchant, () => _manager.OpenMerchantShop());
            BindButton(_btnExit, () =>
            {
#if UNITY_EDITOR
                UnityEditor.EditorApplication.isPlaying = false;
#else
                Application.Quit();
#endif
            });

            // 2. Pre-Game Setup
            for (int i = 0; i < 3; i++)
            {
                if (i < _heroCardButtons.Length && _heroCardButtons[i] != null && i < GameDatabase.Heroes.Count)
                {
                    HeroId capturedHero = GameDatabase.Heroes[i].Id;
                    BindButton(_heroCardButtons[i], () =>
                    {
                        if (AudioManager.Instance != null) AudioManager.Instance.PlaySfx("sfx_button");
                        _manager.SelectedHero = capturedHero;
                        RefreshSetupHighlight();
                    });
                }

                if (i < _stageCardButtons.Length && _stageCardButtons[i] != null && i < GameDatabase.Stages.Count)
                {
                    int capturedStage = GameDatabase.Stages[i].StageNumber;
                    BindButton(_stageCardButtons[i], () =>
                    {
                        if (AudioManager.Instance != null) AudioManager.Instance.PlaySfx("sfx_button");
                        _manager.SelectedStageNumber = capturedStage;
                        RefreshSetupHighlight();
                    });
                }
            }

            BindButton(_btnBackMenu, () => _manager.OpenMainMenu());
            BindButton(_btnQuickDemoUnlock, () => _manager.UnlockAllAndGrantDemoResources());
            BindButton(_btnStartBattle, () => _manager.StartStageBattle(_manager.SelectedHero, _manager.SelectedStageNumber));

            // 3. Merchant Shop
            string[] shopKeys = { "GG_Shop_HP", "GG_Shop_ATK", "GG_Shop_END", "GG_Shop_SPD" };
            for (int i = 0; i < 4; i++)
            {
                if (i < _shopBuyButtons.Length && _shopBuyButtons[i] != null)
                {
                    string prefKey = shopKeys[i];
                    BindButton(_shopBuyButtons[i], () =>
                    {
                        if (_manager.TrySpendGold(100))
                        {
                            int cur = SaveSystem.GetShopLevel(prefKey);
                            SaveSystem.SetShopLevel(prefKey, cur + 1);
                            if (AudioManager.Instance != null) AudioManager.Instance.PlaySfx("sfx_levelup", 0.75f);
                            RefreshMerchantShopUI();
                        }
                        else
                        {
                            if (AudioManager.Instance != null) AudioManager.Instance.PlaySfx("sfx_hit", 0.5f);
                        }
                    });
                }
            }
            BindButton(_btnShopGrantGold, () => _manager.UnlockAllAndGrantDemoResources());
            BindButton(_btnCloseShop, () => _manager.OpenMainMenu());

            // 4. Gameplay HUD
            BindButton(_btnHudPause, () => _manager.TogglePauseMenu(true));

            // 5. Level Up Cards
            for (int i = 0; i < 3; i++)
            {
                if (i < _upgradeCardButtons.Length && _upgradeCardButtons[i] != null)
                {
                    int cardIndex = i;
                    BindButton(_upgradeCardButtons[i], () => _manager.SelectUpgradeCard(cardIndex));
                }
            }

            // 6. Pause & Settings
            BindButton(_btnBgmToggle, () =>
            {
                if (AudioManager.Instance != null)
                {
                    float next = AudioManager.Instance.BgmVolume > 0.1f ? 0f : 0.55f;
                    AudioManager.Instance.SetBgmVolume(next);
                    ShowBanner($"Âm lượng Nhạc nền (BGM): {(next > 0f ? "BẬT" : "TẮT")}");
                }
            });
            BindButton(_btnSfxToggle, () =>
            {
                if (AudioManager.Instance != null)
                {
                    float next = AudioManager.Instance.SfxVolume > 0.1f ? 0f : 0.75f;
                    AudioManager.Instance.SetSfxVolume(next);
                    AudioManager.Instance.PlaySfx("sfx_button");
                }
            });
            BindButton(_btnTestLvUp, () =>
            {
                _manager.TogglePauseMenu(false);
                if (PlayerController.Instance != null)
                {
                    int needed = GameDatabase.GetCumulativeExpThreshold(PlayerController.Instance.CurrentLevel) - PlayerController.Instance.TotalExp;
                    PlayerController.Instance.GainExp(Mathf.Max(1, needed));
                }
            });
            BindButton(_btnTestAddKills, () =>
            {
                _manager.TogglePauseMenu(false);
                _manager.DebugAddKills(50);
            });
            BindButton(_btnTestMiniBoss, () =>
            {
                _manager.TogglePauseMenu(false);
                _manager.SpawnStageMiniBoss();
            });
            BindButton(_btnTestFinalBoss, () =>
            {
                _manager.TogglePauseMenu(false);
                _manager.SpawnStageFinalBoss();
            });
            BindButton(_btnTestGodMode, () =>
            {
                if (PlayerController.Instance != null)
                {
                    PlayerController.Instance.Heal(9999f, false);
                    PlayerController.Instance.CleanseStatusEffects();
                    PlayerController.Instance.GodMode = !PlayerController.Instance.GodMode;
                    if (_pauseGodModeBtnText != null)
                    {
                        _pauseGodModeBtnText.text = $"Hồi Đầy HP & Bật/Tắt Bất Tử (God Mode: {(PlayerController.Instance.GodMode ? "ĐANG BẬT" : "TẮT")})";
                    }
                }
            });
            BindButton(_btnResume, () => _manager.TogglePauseMenu(false));
            BindButton(_btnRetryStage, () => _manager.StartStageBattle(_manager.SelectedHero, _manager.SelectedStageNumber));
            BindButton(_btnPauseToMenu, () => _manager.OpenMainMenu());
            BindButton(_btnResetSave, () =>
            {
                if (_resetSaveConfirmTimer > 0f)
                {
                    _resetSaveConfirmTimer = 0f;
                    if (_resetSaveBtnText != null) _resetSaveBtnText.text = "Xóa Dữ Liệu Lưu (save_data.json)";
                    _manager.ResetAllSavedProgress();
                }
                else
                {
                    _resetSaveConfirmTimer = 4.0f;
                    if (_resetSaveBtnText != null) _resetSaveBtnText.text = "BẤM LẦN NỮA ĐỂ XÁC NHẬN XÓA TOÀN BỘ LƯU!";
                    if (AudioManager.Instance != null) AudioManager.Instance.PlaySfx("sfx_button", 0.7f);
                }
            });

            // 7. Victory & Defeat
            BindButton(_btnNextStage, () =>
            {
                int nextStage = Mathf.Clamp(_manager.SelectedStageNumber + 1, 1, 3);
                _manager.StartStageBattle(_manager.SelectedHero, nextStage);
            });
            BindButton(_btnWinMainMenu, () => _manager.OpenMainMenu());
            BindButton(_btnRetry, () => _manager.StartStageBattle(_manager.SelectedHero, _manager.SelectedStageNumber));
            BindButton(_btnDefeatShop, () => _manager.OpenMerchantFromAnyScene());
            BindButton(_btnDefeatMenu, () => _manager.OpenMainMenu());
        }

        private void CreateMasterCanvas()
        {
            if (_canvas != null)
            {
                if (Application.isPlaying) Destroy(_canvas.gameObject);
                else DestroyImmediate(_canvas.gameObject);
                _canvas = null;
            }

            GameObject existingRoot = GameObject.Find("Canvas_GrindAndGloryUI");
            if (existingRoot != null)
            {
                if (Application.isPlaying) Destroy(existingRoot);
                else DestroyImmediate(existingRoot);
            }

            // Đặt Canvas làm đối tượng gốc (Root GameObject) trên Hierarchy để người dùng dễ click chọn và kéo thả!
            GameObject canvasObj = new GameObject("Canvas_GrindAndGloryUI");
            _canvas = canvasObj.AddComponent<Canvas>();
            ConfigureCanvasForSceneCamera();

            CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            canvasObj.AddComponent<GraphicRaycaster>();
        }

        /// <summary>
        /// Gắn Canvas trực tiếp vào Main Camera (Screen Space - Camera) để khung UI tự thu nhỏ
        /// và khớp khít đúng khung Camera ngay trong Scene View, đồng thời luôn vẽ trên cùng mọi sprite/thanh máu.
        /// </summary>
        public void ConfigureCanvasForSceneCamera(Camera targetCamera = null)
        {
            if (_canvas == null) return;

            Camera cam = targetCamera != null
                ? targetCamera
                : (_manager != null && _manager.MainCamera != null ? _manager.MainCamera : Camera.main);
            if (cam == null) cam = FindAnyObjectByType<Camera>();

            _canvas.renderMode = RenderMode.ScreenSpaceCamera;
            _canvas.worldCamera = cam;
            _canvas.planeDistance = 5f;
            _canvas.sortingOrder = 20000;
        }

        // ==================== 1. MAIN MENU PANEL ====================
        private void BuildMainMenuPanel()
        {
            _mainMenuPanel = CreateFullScreenPanel("MainMenuPanel", new Color(0.025f, 0.04f, 0.075f, 1f));
            CreateText(_mainMenuPanel.transform, "Brand", "PIXEL GAMING   /   ASTRAL", new Vector2(-540f, 420f), new Vector2(600f, 40f), 22, new Color(0.45f, 0.8f, 0.85f), FontStyle.Bold, TextAnchor.MiddleLeft);
            CreateText(_mainMenuPanel.transform, "GameTitle", "GRIND\nAND GLORY", new Vector2(-480f, 180f), new Vector2(720f, 250f), 88, Color.white, FontStyle.Bold, TextAnchor.MiddleLeft);
            CreateText(_mainMenuPanel.transform, "Subtitle", "Bảo vệ Astral. Viết nên huyền thoại.", new Vector2(-480f, 10f), new Vector2(720f, 55f), 28, new Color(0.65f, 0.73f, 0.82f), FontStyle.Normal, TextAnchor.MiddleLeft);

            _btnNewGame = CreateMenuButton(_mainMenuPanel.transform, "BtnNewGame", "Bắt đầu hành trình  →", new Vector2(-560f, -115f), new Vector2(560f, 78f), new Color(0.12f, 0.58f, 0.65f), null);
            _btnContinue = CreateMenuButton(_mainMenuPanel.transform, "BtnContinue", "Tiếp tục", new Vector2(-560f, -215f), new Vector2(560f, 70f), new Color(0.10f, 0.15f, 0.23f), null);
            _btnMerchant = CreateMenuButton(_mainMenuPanel.transform, "BtnMerchant", "Nâng cấp", new Vector2(-710f, -310f), new Vector2(260f, 65f), new Color(0.10f, 0.15f, 0.23f), null);
            _btnExit = CreateMenuButton(_mainMenuPanel.transform, "BtnExit", "Thoát", new Vector2(-410f, -310f), new Vector2(260f, 65f), new Color(0.10f, 0.15f, 0.23f), null);

            var showcase = CreatePanel(_mainMenuPanel.transform, "HeroShowcase", new Vector2(0.5f, 0.5f), new Vector2(650f, 700f), new Color(0.055f, 0.09f, 0.15f));
            showcase.GetComponent<RectTransform>().anchoredPosition = new Vector2(470f, 20f);
            CreateText(showcase.transform, "Label", "NHỮNG NGƯỜI BẢO VỆ ASTRAL", new Vector2(0f, 280f), new Vector2(590f, 50f), 24, new Color(0.45f, 0.8f, 0.85f), FontStyle.Bold);
            for (int i = 0; i < 3; i++)
            {
                var h = GameDatabase.Heroes[i];
                float x = (i - 1) * 200f;
                CreateImage(showcase.transform, $"Hero_{h.CodeName}", h.PortraitSprite, new Vector2(x, 35f), new Vector2(175f, 260f));
                CreateText(showcase.transform, $"Name_{h.CodeName}", h.DisplayName.Split('(')[0].Trim(), new Vector2(x, -150f), new Vector2(190f, 45f), 27, Color.white, FontStyle.Bold);
            }
            CreateText(showcase.transform, "Caption", "3 anh hùng • 3 vùng đất\nMột hành trình sinh tồn", new Vector2(0f, -260f), new Vector2(580f, 90f), 25, new Color(0.65f, 0.73f, 0.82f));
            CreateText(_mainMenuPanel.transform, "Footer", "WASD  Di chuyển      CHUỘT  Ngắm bắn 360°      [T]  Đổi chế độ ngắm      SPACE  Lướt né      ESC  Tạm dừng", new Vector2(0f, -465f), new Vector2(1800f, 45f), 22, new Color(0.55f, 0.64f, 0.73f));
        }

        // ==================== 2. PRE-GAME SETUP PANEL ====================
        private void BuildPreGameSetupPanel()
        {
            _setupPanel = CreateFullScreenPanel("PreGameSetupPanel", new Color(0.05f, 0.07f, 0.12f, 1f));

            CreateText(_setupPanel.transform, "HeaderTitle", "Chuẩn bị hành trình",
                new Vector2(0f, 475f), new Vector2(1400f, 54f), 38, new Color(1f, 0.85f, 0.25f), FontStyle.Bold);

            CreateText(_setupPanel.transform, "HeroSecLabel", "Chọn nhân vật",
                new Vector2(0f, 415f), new Vector2(1600f, 36f), 22, new Color(0.8f, 0.92f, 1f), FontStyle.Bold);

            _heroCardBorders = new Image[3];
            _heroCardButtons = new Button[3];
            for (int i = 0; i < 3; i++)
            {
                HeroDefinition h = GameDatabase.Heroes[i];
                float xPos = (i - 1) * 560f;
                GameObject card = CreatePanel(_setupPanel.transform, $"HeroCard_{h.CodeName}", new Vector2(0.5f, 0.5f), new Vector2(525f, 325f), new Color(0.13f, 0.16f, 0.24f, 0.98f));
                card.GetComponent<RectTransform>().anchoredPosition = new Vector2(xPos, 215f);
                _heroCardBorders[i] = card.GetComponent<Image>();
                _heroCardBorders[i].raycastTarget = true;
                AddOutline(card, new Color(0.4f, 0.5f, 0.7f, 0.8f), 2f);

                GameObject iconBg = CreatePanel(card.transform, "PortraitBG", new Vector2(0.5f, 0.5f), new Vector2(122f, 132f), new Color(0.08f, 0.1f, 0.15f, 1f));
                iconBg.GetComponent<RectTransform>().anchoredPosition = new Vector2(-180f, 75f);
                CreateImage(iconBg.transform, "Portrait", h.PortraitSprite, Vector2.zero, new Vector2(114f, 126f));

                WeaponDefinition mainW = GameDatabase.Weapons[h.StartingWeaponId];
                CreateImage(card.transform, "WeaponIcon", mainW.IconSprite, new Vector2(-180f, -45f), new Vector2(62f, 62f));
                CreateText(card.transform, "WeaponLbl", mainW.DisplayName, new Vector2(-180f, -100f), new Vector2(140f, 30f), 15, new Color(1f, 0.85f, 0.35f), FontStyle.Bold);

                CreateText(card.transform, "HeroName", $"{h.DisplayName.Split('(')[0].Trim()}\n<size=36><color=#7FD8FF>{h.RoleTitle}</color></size>",
                    new Vector2(55f, 112f), new Vector2(320f, 56f), 24, Color.white, FontStyle.Bold, TextAnchor.MiddleLeft);

                string statsStr = $"Máu  {h.BaseHP}\nSức mạnh  {h.BaseAttack}\nTốc độ  {h.BaseSpeed}";
                CreateText(card.transform, "HeroStats", statsStr,
                    new Vector2(55f, 28f), new Vector2(325f, 85f), 17, new Color(0.9f, 0.95f, 0.9f), FontStyle.Normal, TextAnchor.MiddleLeft);

                CreateText(card.transform, "HeroProg", "Tự động tấn công • Lướt để né đòn",
                    new Vector2(45f, -72f), new Vector2(340f, 92f), 14, new Color(0.78f, 0.84f, 0.95f), FontStyle.Normal, TextAnchor.UpperLeft);

                Button btn = card.AddComponent<Button>();
                btn.targetGraphic = _heroCardBorders[i];
                _heroCardButtons[i] = btn;
            }

            CreateText(_setupPanel.transform, "StageSecLabel", "Chọn vùng đất",
                new Vector2(0f, -2f), new Vector2(1600f, 36f), 22, new Color(0.8f, 0.92f, 1f), FontStyle.Bold);

            _stageCardBorders = new Image[3];
            _stageCardButtons = new Button[3];
            for (int i = 0; i < 3; i++)
            {
                StageDefinition s = GameDatabase.Stages[i];
                float xPos = (i - 1) * 560f;
                GameObject sCard = CreatePanel(_setupPanel.transform, $"StageCard_{s.StageNumber}", new Vector2(0.5f, 0.5f), new Vector2(525f, 290f), new Color(0.13f, 0.15f, 0.22f, 0.98f));
                sCard.GetComponent<RectTransform>().anchoredPosition = new Vector2(xPos, -175f);
                _stageCardBorders[i] = sCard.GetComponent<Image>();
                _stageCardBorders[i].raycastTarget = true;
                AddOutline(sCard, new Color(0.4f, 0.5f, 0.7f, 0.8f), 2f);

                CreateImage(sCard.transform, "StagePreview", s.PreviewSprite, new Vector2(-175f, 32f), new Vector2(130f, 130f));

                MonsterDefinition finalDef = GameDatabase.Monsters[s.FinalBossId];
                CreateImage(sCard.transform, "FinalBossIcon", finalDef.PortraitSprite, new Vector2(-175f, -82f), new Vector2(78f, 70f));

                CreateText(sCard.transform, "StageTitle", $"{s.Title} ({s.ChapterCode})",
                    new Vector2(55f, 102f), new Vector2(325f, 38f), 22, new Color(1f, 0.86f, 0.3f), FontStyle.Bold, TextAnchor.MiddleLeft);

                string stageInfo = $"Hạ {s.FinalBossKillsRequired} quái và đánh bại trùm.\n\nTrùm phụ: {s.MiniBossKillsRequired} quái";
                CreateText(sCard.transform, "StageInfo", stageInfo,
                    new Vector2(55f, -20f), new Vector2(325f, 195f), 16, new Color(0.9f, 0.92f, 0.96f), FontStyle.Normal, TextAnchor.UpperLeft);

                Button sBtn = sCard.AddComponent<Button>();
                sBtn.targetGraphic = _stageCardBorders[i];
                _stageCardButtons[i] = sBtn;
            }

            _setupSummaryText = CreateText(_setupPanel.transform, "SetupSummary", "",
                new Vector2(0f, -365f), new Vector2(1400f, 36f), 21, new Color(0.6f, 1f, 0.7f), FontStyle.Bold);

            _btnBackMenu = CreateMenuButton(_setupPanel.transform, "BtnBackMenu", "Quay lại", new Vector2(-480f, -445f), new Vector2(340f, 62f),
                new Color(0.32f, 0.36f, 0.48f), null);

            _btnQuickDemoUnlock = CreateMenuButton(_setupPanel.transform, "BtnQuickDemoUnlock", "[F1] MỞ KHÓA 3 MÀN & +5000 GOLD", new Vector2(-60f, -445f), new Vector2(420f, 62f),
                new Color(0.22f, 0.52f, 0.68f), null);

            _btnStartBattle = CreateMenuButton(_setupPanel.transform, "BtnStartBattle", "Vào trận", new Vector2(410f, -445f), new Vector2(440f, 68f),
                new Color(0.92f, 0.45f, 0.12f), null);
        }

        private void RefreshSetupHighlight()
        {
            for (int i = 0; i < 3; i++)
            {
                bool heroSel = ((int)_manager.SelectedHero == i);
                if (i < _heroCardBorders.Length && _heroCardBorders[i] != null)
                {
                    _heroCardBorders[i].color = heroSel
                        ? new Color(0.22f, 0.36f, 0.56f, 1f)
                        : new Color(0.12f, 0.14f, 0.20f, 0.95f);
                }

                bool stageSel = (_manager.SelectedStageNumber == i + 1);
                if (i < _stageCardBorders.Length && _stageCardBorders[i] != null)
                {
                    _stageCardBorders[i].color = stageSel
                        ? new Color(0.38f, 0.26f, 0.52f, 1f)
                        : new Color(0.12f, 0.14f, 0.20f, 0.95f);
                }
            }

            HeroDefinition h = GameDatabase.GetHero(_manager.SelectedHero);
            StageDefinition s = GameDatabase.GetStage(_manager.SelectedStageNumber);
            if (!GameDatabase.Weapons.TryGetValue(h.StartingWeaponId, out WeaponDefinition w)) return;
            if (_setupSummaryText != null)
            {
                _setupSummaryText.text = $"Đang chọn: Nhân vật [{h.DisplayName.Split('(')[0].Trim()}] - Vũ khí chính [{w.DisplayName}]  |  Bản đồ [{s.Title}] (Mốc thắng: {s.FinalBossKillsRequired} Kills + Hạ Final Boss)";
            }
        }

        // ==================== 3. MERCHANT SHOP PANEL ====================
        private void BuildMerchantShopPanel()
        {
            _merchantPanel = CreateFullScreenPanel("MerchantShopPanel", new Color(0.05f, 0.06f, 0.11f, 1f));
            GameObject box = CreatePanel(_merchantPanel.transform, "ShopBox", new Vector2(0.5f, 0.5f), new Vector2(1180f, 760f), new Color(0.12f, 0.14f, 0.22f, 0.98f));
            AddOutline(box, new Color(0.95f, 0.78f, 0.25f, 0.9f), 3f);

            CreateText(box.transform, "ShopTitle", "THƯƠNG GIA XỨ ASTRAL (NPC MERCHANT)",
                new Vector2(0f, 320f), new Vector2(960f, 50f), 36, new Color(1f, 0.85f, 0.28f), FontStyle.Bold);

            GameObject npcCard = CreatePanel(box.transform, "MerchantAvatarBox", new Vector2(0.5f, 0.5f), new Vector2(180f, 180f), new Color(0.08f, 0.1f, 0.15f, 1f));
            npcCard.GetComponent<RectTransform>().anchoredPosition = new Vector2(-420f, 145f);
            GameObject npcImg = CreateImage(npcCard.transform, "MerchantSprite", "Sprites/npc_merchant", Vector2.zero, new Vector2(140f, 140f));
            SpriteAnimator mAnim = npcImg.AddComponent<SpriteAnimator>();
            mAnim.Initialize("merchant", 64f, 8f, true);

            CreateText(box.transform, "ShopLore",
                "\"Ta từng là một cư dân của vùng đất Astral tươi đẹp... Hãy dùng số Vàng (Gold) thu được từ việc tiêu diệt lũ quái vật để cường hóa trang bị khởi đầu cho nhóm mạo hiểm gia Mercy, Inirius và Eni!\"",
                new Vector2(85f, 165f), new Vector2(780f, 95f), 20, new Color(0.88f, 0.93f, 1f), FontStyle.Italic, TextAnchor.MiddleLeft);

            _merchantGoldText = CreateText(box.transform, "GoldBalance", "Vàng hiện có: 300 Gold",
                new Vector2(85f, 85f), new Vector2(520f, 42f), 26, new Color(1f, 0.88f, 0.2f), FontStyle.Bold, TextAnchor.MiddleLeft);

            string[] titles = { "Giáp Sinh Mệnh (+20 HP Khởi điểm)", "Đá Cường Hóa (+2 Sức Tấn Công)", "Khiên Astral (+2 Endurance / Giáp)", "Giày Gió (+0.15 Tốc độ di chuyển)" };
            string[] icons = { "Sprites/skill_hoi_phuc", "Sprites/skill_cuong_luc", "Sprites/skill_giap_cung", "Sprites/skill_than_toc" };

            _shopLevelTexts = new Text[4];
            _shopBuyButtons = new Button[4];
            for (int i = 0; i < 4; i++)
            {
                float yPos = -10f - i * 68f;
                GameObject row = CreatePanel(box.transform, $"ShopRow_{i}", new Vector2(0.5f, 0.5f), new Vector2(1020f, 58f), new Color(0.16f, 0.19f, 0.29f, 1f));
                row.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, yPos);

                CreateImage(row.transform, "Icon", icons[i], new Vector2(-460f, 0f), new Vector2(46f, 46f));
                CreateText(row.transform, "Name", titles[i], new Vector2(-130f, 0f), new Vector2(560f, 40f), 20, Color.white, FontStyle.Bold, TextAnchor.MiddleLeft);
                _shopLevelTexts[i] = CreateText(row.transform, "Lv", "Cấp: 0", new Vector2(180f, 0f), new Vector2(160f, 40f), 20, new Color(0.55f, 0.95f, 1f), FontStyle.Bold);

                _shopBuyButtons[i] = CreateMenuButton(row.transform, "BuyBtn", "NÂNG CẤP (100 Gold)", new Vector2(380f, 0f), new Vector2(220f, 46f),
                    new Color(0.22f, 0.58f, 0.30f), null);
            }

            _btnShopGrantGold = CreateMenuButton(box.transform, "BtnShopGrantGold", "[F1] Nhận +5,000 Gold Thử Nghiệm", new Vector2(220f, -310f), new Vector2(380f, 58f),
                new Color(0.52f, 0.36f, 0.16f), null);

            _btnCloseShop = CreateMenuButton(box.transform, "BtnCloseShop", "Quay lại", new Vector2(-220f, -310f), new Vector2(380f, 58f),
                new Color(0.35f, 0.40f, 0.52f), null);
        }

        private void RefreshMerchantShopUI()
        {
            if (_merchantGoldText != null && _manager != null)
            {
                _merchantGoldText.text = $"Vàng tích lũy hiện có: {_manager.TotalSavedGold} Gold";
            }
            string[] keys = { "GG_Shop_HP", "GG_Shop_ATK", "GG_Shop_END", "GG_Shop_SPD" };
            for (int i = 0; i < 4; i++)
            {
                if (i < _shopLevelTexts.Length && _shopLevelTexts[i] != null)
                {
                    _shopLevelTexts[i].text = $"Cấp: +{SaveSystem.GetShopLevel(keys[i])}";
                }
            }
        }

        // ==================== 4. GAMEPLAY HUD PANEL ====================
        private void BuildGameplayHudPanel()
        {
            _hudPanel = CreateFullScreenPanel("GameplayHUDPanel", new Color(0f, 0f, 0f, 0f));
            _hudPanel.GetComponent<Image>().raycastTarget = false;

            // TOP-LEFT
            GameObject topLeftBox = CreatePanel(_hudPanel.transform, "TopLeftStatusBox", new Vector2(0f, 1f), new Vector2(560f, 178f), new Color(0.08f, 0.10f, 0.16f, 0.88f));
            RectTransform tlRt = topLeftBox.GetComponent<RectTransform>();
            tlRt.pivot = new Vector2(0f, 1f);
            tlRt.anchoredPosition = new Vector2(20f, -20f);
            AddOutline(topLeftBox, new Color(0.4f, 0.5f, 0.7f, 0.8f), 2f);

            GameObject portFrame = CreatePanel(topLeftBox.transform, "PortraitFrame", new Vector2(0f, 0.5f), new Vector2(96f, 124f), new Color(0.14f, 0.17f, 0.26f, 1f));
            portFrame.GetComponent<RectTransform>().anchoredPosition = new Vector2(62f, 10f);
            _hudHeroPortrait = CreateImage(portFrame.transform, "HeroPortrait", "Sprites/hero_mercy", Vector2.zero, new Vector2(84f, 108f)).GetComponent<Image>();

            _hudLevelText = CreateText(topLeftBox.transform, "LevelText", "LV. 1 - Mercy",
                new Vector2(315f, 64f), new Vector2(395f, 30f), 21, new Color(1f, 0.88f, 0.25f), FontStyle.Bold, TextAnchor.MiddleLeft);

            GameObject hpBg = CreatePanel(topLeftBox.transform, "HPBarBG", new Vector2(0.5f, 0.5f), new Vector2(400f, 28f), new Color(0.22f, 0.08f, 0.10f, 1f));
            hpBg.GetComponent<RectTransform>().anchoredPosition = new Vector2(52f, 28f);
            GameObject hpFillObj = CreatePanel(hpBg.transform, "HPBarFill", new Vector2(0f, 0.5f), new Vector2(400f, 28f), new Color(0.88f, 0.20f, 0.24f, 1f));
            RectTransform hpFillRt = hpFillObj.GetComponent<RectTransform>();
            hpFillRt.pivot = new Vector2(0f, 0.5f);
            hpFillRt.anchoredPosition = Vector2.zero;
            _hudHpFill = hpFillObj.GetComponent<Image>();
            _hudHpText = CreateText(hpBg.transform, "HPText", "HP: 150 / 150", Vector2.zero, new Vector2(390f, 26f), 16, Color.white, FontStyle.Bold);

            GameObject expBg = CreatePanel(topLeftBox.transform, "EXPBarBG", new Vector2(0.5f, 0.5f), new Vector2(400f, 22f), new Color(0.08f, 0.16f, 0.28f, 1f));
            expBg.GetComponent<RectTransform>().anchoredPosition = new Vector2(52f, -3f);
            GameObject expFillObj = CreatePanel(expBg.transform, "EXPBarFill", new Vector2(0f, 0.5f), new Vector2(0f, 22f), new Color(0.20f, 0.72f, 1f, 1f));
            RectTransform expFillRt = expFillObj.GetComponent<RectTransform>();
            expFillRt.pivot = new Vector2(0f, 0.5f);
            expFillRt.anchoredPosition = Vector2.zero;
            _hudExpFill = expFillObj.GetComponent<Image>();
            _hudExpText = CreateText(expBg.transform, "EXPText", "EXP: 0 / 30", Vector2.zero, new Vector2(390f, 22f), 14, Color.white, FontStyle.Bold);

            _hudStatsText = CreateText(topLeftBox.transform, "StatsLine", "ATK: 18 | END: 12 | SPD: 4.2",
                new Vector2(52f, -34f), new Vector2(405f, 24f), 15, new Color(0.78f, 0.88f, 1f), FontStyle.Normal, TextAnchor.MiddleLeft);

            _hudDashAndBuffText = CreateText(topLeftBox.transform, "DashAndBuffLine", "[Space] Lướt: SẴN SÀNG | [T] Ngắm: CHUỘT",
                new Vector2(0f, -66f), new Vector2(530f, 24f), 14, new Color(0.55f, 1f, 0.75f), FontStyle.Bold, TextAnchor.MiddleLeft);

            // TOP-RIGHT
            GameObject topRightBox = CreatePanel(_hudPanel.transform, "TopRightKillBox", new Vector2(1f, 1f), new Vector2(485f, 168f), new Color(0.08f, 0.10f, 0.16f, 0.88f));
            RectTransform trRt = topRightBox.GetComponent<RectTransform>();
            trRt.pivot = new Vector2(1f, 1f);
            trRt.anchoredPosition = new Vector2(-20f, -20f);
            AddOutline(topRightBox, new Color(0.85f, 0.45f, 0.25f, 0.85f), 2f);

            _hudKillCounterText = CreateText(topRightBox.transform, "KillCountText", "QUÁI TIÊU DIỆT (KILLS): 0 / 250",
                new Vector2(0f, 54f), new Vector2(460f, 32f), 22, new Color(1f, 0.55f, 0.35f), FontStyle.Bold);

            _hudBossProgressText = CreateText(topRightBox.transform, "BossThresholdText", "Mini Boss: 100 Kills | Final Boss: 250 Kills",
                new Vector2(0f, 22f), new Vector2(460f, 26f), 15, new Color(0.95f, 0.90f, 0.65f), FontStyle.Normal);

            _hudRadarTrackerText = CreateText(topRightBox.transform, "RadarTrackerText", "Radar mục tiêu: Đang quét khu vực...",
                new Vector2(0f, -6f), new Vector2(460f, 24f), 14, new Color(0.55f, 0.92f, 1f), FontStyle.Bold);

            _hudGoldAndTimeText = CreateText(topRightBox.transform, "GoldAndTimeText", "Vàng: 0 Gold | Thời gian: 00:00",
                new Vector2(-80f, -48f), new Vector2(290f, 28f), 15, new Color(0.8f, 0.95f, 0.85f), FontStyle.Bold);

            _btnHudPause = CreateMenuButton(topRightBox.transform, "BtnHudPause", "[R / Esc] Menu", new Vector2(152f, -48f), new Vector2(146f, 34f),
                new Color(0.28f, 0.34f, 0.48f), null);
            Text pauseBtnTxt = _btnHudPause.GetComponentInChildren<Text>();
            if (pauseBtnTxt != null) pauseBtnTxt.fontSize = 32;

            // TOP-CENTER
            _hudBossBarObj = CreatePanel(_hudPanel.transform, "BossHPBarPanel", new Vector2(0.5f, 1f), new Vector2(720f, 78f), new Color(0.16f, 0.06f, 0.08f, 0.92f));
            RectTransform bossRt = _hudBossBarObj.GetComponent<RectTransform>();
            bossRt.pivot = new Vector2(0.5f, 1f);
            bossRt.anchoredPosition = new Vector2(0f, -20f);
            AddOutline(_hudBossBarObj, new Color(1f, 0.25f, 0.25f, 0.9f), 2f);

            _hudBossNameText = CreateText(_hudBossBarObj.transform, "BossName", "FINAL BOSS: GOLEM",
                new Vector2(0f, 18f), new Vector2(690f, 28f), 20, new Color(1f, 0.82f, 0.28f), FontStyle.Bold);

            GameObject bHpBg = CreatePanel(_hudBossBarObj.transform, "BossHPBG", new Vector2(0.5f, 0.5f), new Vector2(680f, 24f), new Color(0.08f, 0.04f, 0.05f, 1f));
            bHpBg.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, -14f);
            GameObject bHpFillObj = CreatePanel(bHpBg.transform, "BossHPFill", new Vector2(0f, 0.5f), new Vector2(680f, 24f), new Color(0.95f, 0.18f, 0.22f, 1f));
            RectTransform bFillRt = bHpFillObj.GetComponent<RectTransform>();
            bFillRt.pivot = new Vector2(0f, 0.5f);
            bFillRt.anchoredPosition = Vector2.zero;
            _hudBossHpFill = bHpFillObj.GetComponent<Image>();
            _hudBossHpValueText = CreateText(bHpBg.transform, "BossHPVal", "3500 / 3500", Vector2.zero, new Vector2(660f, 24f), 15, Color.white, FontStyle.Bold);
            _hudBossBarObj.SetActive(false);

            // BOTTOM
            GameObject bottomEquipBar = CreatePanel(_hudPanel.transform, "BottomEquipmentBar", new Vector2(0.5f, 0f), new Vector2(1140f, 114f), new Color(0.08f, 0.10f, 0.16f, 0.88f));
            RectTransform botRt = bottomEquipBar.GetComponent<RectTransform>();
            botRt.pivot = new Vector2(0.5f, 0f);
            botRt.anchoredPosition = new Vector2(0f, 16f);
            AddOutline(bottomEquipBar, new Color(0.45f, 0.55f, 0.75f, 0.85f), 2f);

            CreateText(bottomEquipBar.transform, "WeaponSlotsTitle", "Ô TRANG BỊ VŨ KHÍ (CÔNG THỨC SÁT THƯƠNG GDD):",
                new Vector2(-265f, 40f), new Vector2(540f, 24f), 15, new Color(1f, 0.86f, 0.35f), FontStyle.Bold, TextAnchor.MiddleLeft);

            CreateText(bottomEquipBar.transform, "PassiveSlotsTitle", "KỸ NĂNG NỘI TẠI (PASSIVE SKILLS):",
                new Vector2(290f, 40f), new Vector2(460f, 24f), 15, new Color(0.55f, 0.92f, 1f), FontStyle.Bold, TextAnchor.MiddleLeft);

            GameObject wContainer = new GameObject("WeaponSlotsContainer", typeof(RectTransform));
            wContainer.transform.SetParent(bottomEquipBar.transform, false);
            wContainer.GetComponent<RectTransform>().anchoredPosition = new Vector2(-275f, -10f);
            _weaponSlotsContainer = wContainer.transform;

            GameObject pContainer = new GameObject("PassiveSlotsContainer", typeof(RectTransform));
            pContainer.transform.SetParent(bottomEquipBar.transform, false);
            pContainer.GetComponent<RectTransform>().anchoredPosition = new Vector2(285f, -10f);
            _passiveSlotsContainer = pContainer.transform;

            // Quick Controls Hint pill (tự mờ đi sau 6.5 giây đầu trận)
            _controlsHintObj = CreatePanel(_hudPanel.transform, "QuickControlsHint", new Vector2(0.5f, 0f), new Vector2(1080f, 36f), new Color(0.06f, 0.09f, 0.15f, 0.84f));
            RectTransform hintRt = _controlsHintObj.GetComponent<RectTransform>();
            hintRt.pivot = new Vector2(0.5f, 0f);
            hintRt.anchoredPosition = new Vector2(0f, 138f);
            AddOutline(_controlsHintObj, new Color(0.35f, 0.82f, 1f, 0.65f), 1.5f);
            _controlsHintGroup = _controlsHintObj.AddComponent<CanvasGroup>();
            _controlsHintGroup.blocksRaycasts = false;
            CreateText(_controlsHintObj.transform, "HintText",
                "[WASD] Di chuyển  •  [Chuột] Ngắm 360°  •  [Space / Shift] Lướt né  •  [T] Đổi ngắm  •  [Lăn chuột] Zoom  •  [R / Esc] Tạm dừng",
                Vector2.zero, new Vector2(1050f, 30f), 14, new Color(0.82f, 0.95f, 1f), FontStyle.Bold);
            _controlsHintObj.SetActive(false);

            EnsureOffscreenIndicators();
            BuildDefaultPreviewEquipmentSlots();
        }

        private void EnsureOffscreenIndicators()
        {
            if (_hudPanel == null) return;
            if (_offscreenIndicators == null)
            {
                _offscreenIndicators = _hudPanel.GetComponent<OffscreenIndicatorHUD>();
                if (_offscreenIndicators == null)
                {
                    _offscreenIndicators = _hudPanel.AddComponent<OffscreenIndicatorHUD>();
                }
            }
            if (Application.isPlaying)
            {
                _offscreenIndicators.Initialize(GetUIFont());
            }
        }

        public void TriggerControlsHintFade()
        {
            if (_controlsHintObj == null) return;
            _controlsHintObj.SetActive(true);
            if (_controlsHintGroup != null) _controlsHintGroup.alpha = 1f;
            _controlsHintTimer = 8.0f;
        }

        private void BuildDefaultPreviewEquipmentSlots()
        {
            if (_weaponSlotsContainer == null || _passiveSlotsContainer == null) return;
            for (int i = 0; i < 6; i++)
            {
                float x = (i - 2.5f) * 84f;
                GameObject slot = CreatePanel(_weaponSlotsContainer, $"WSlot_{i}", new Vector2(0.5f, 0.5f), new Vector2(76f, 74f), new Color(0.14f, 0.17f, 0.26f, 1f));
                slot.GetComponent<RectTransform>().anchoredPosition = new Vector2(x, 0f);
                AddOutline(slot, new Color(0.95f, 0.75f, 0.25f, 0.8f), 1.5f);
                if (i == 0)
                {
                    CreateImage(slot.transform, "Icon", "Sprites/weapon_00", new Vector2(0f, 10f), new Vector2(44f, 44f));
                    CreateText(slot.transform, "Lv", "Lv.1 (100)", new Vector2(0f, -24f), new Vector2(74f, 20f), 12, new Color(1f, 0.9f, 0.3f), FontStyle.Bold);
                }
            }

            string[] pIds = { "cuong_luc", "than_toc", "giap_cung", "hoi_phuc", "tu_truong" };
            for (int i = 0; i < pIds.Length; i++)
            {
                float x = (i - 2f) * 78f;
                PassiveSkillDefinition pDef = GameDatabase.PassiveSkills[pIds[i]];
                GameObject slot = CreatePanel(_passiveSlotsContainer, $"PSlot_{pIds[i]}", new Vector2(0.5f, 0.5f), new Vector2(70f, 74f), new Color(0.11f, 0.13f, 0.18f, 0.65f));
                slot.GetComponent<RectTransform>().anchoredPosition = new Vector2(x, 0f);
                AddOutline(slot, new Color(0.3f, 0.35f, 0.45f, 0.5f), 1.5f);
                GameObject iconObj = CreateImage(slot.transform, "Icon", pDef.IconSprite, new Vector2(0f, 10f), new Vector2(44f, 44f));
                iconObj.GetComponent<Image>().color = new Color(1f, 1f, 1f, 0.28f);
                CreateText(slot.transform, "Lv", "-", new Vector2(0f, -24f), new Vector2(66f, 20f), 13, new Color(0.6f, 0.6f, 0.6f), FontStyle.Bold);
            }
        }

        // ==================== 5. LEVEL UP CARD SELECTION PANEL ====================
        private void BuildLevelUpPanel()
        {
            _levelUpPanel = CreateFullScreenPanel("LevelUpSelectionPanel", new Color(0.03f, 0.04f, 0.08f, 0.84f));

            _levelUpHeaderText = CreateText(_levelUpPanel.transform, "LevelUpTitle", "THĂNG CẤP! CHỌN 1 THẺ NÂNG CẤP VŨ KHÍ / KỸ NĂNG",
                new Vector2(0f, 340f), new Vector2(1400f, 58f), 40, new Color(1f, 0.88f, 0.25f), FontStyle.Bold);

            CreateText(_levelUpPanel.transform, "LevelUpHint", "Nhấn Chuột Trái vào thẻ bài hoặc bấm phím số [1], [2], [3] trên bàn phím",
                new Vector2(0f, 285f), new Vector2(1100f, 34f), 20, new Color(0.8f, 0.9f, 1f), FontStyle.Italic);

            _upgradeCardButtons = new Button[3];
            _upgradeCardHeaderBars = new Image[3];
            _upgradeCardIcons = new Image[3];
            _upgradeCardTitles = new Text[3];
            _upgradeCardSubtitles = new Text[3];
            _upgradeCardDescs = new Text[3];

            for (int i = 0; i < 3; i++)
            {
                float xPos = (i - 1) * 430f;
                GameObject card = CreatePanel(_levelUpPanel.transform, $"UpgradeCard_{i + 1}", new Vector2(0.5f, 0.5f), new Vector2(390f, 520f), new Color(0.24f, 0.27f, 0.36f, 0.99f));
                card.GetComponent<RectTransform>().anchoredPosition = new Vector2(xPos, -25f);
                card.GetComponent<Image>().raycastTarget = true;
                AddOutline(card, new Color(0.85f, 0.9f, 1f, 0.95f), 3f);

                GameObject badge = CreatePanel(card.transform, "KeyBadge", new Vector2(0.5f, 0.5f), new Vector2(68f, 44f), new Color(0.12f, 0.14f, 0.20f, 1f));
                badge.GetComponent<RectTransform>().anchoredPosition = new Vector2(-140f, 222f);
                CreateText(badge.transform, "KeyTxt", $"[{i + 1}]", Vector2.zero, new Vector2(64f, 40f), 22, new Color(1f, 0.88f, 0.3f), FontStyle.Bold);

                GameObject iconBox = CreatePanel(card.transform, "IconBlackBox", new Vector2(0.5f, 0.5f), new Vector2(145f, 145f), new Color(0.05f, 0.06f, 0.08f, 1f));
                iconBox.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, 140f);
                AddOutline(iconBox, new Color(0.5f, 0.55f, 0.7f, 0.8f), 2f);

                _upgradeCardIcons[i] = CreateImage(iconBox.transform, "UpgradeIcon", "Sprites/weapon_00", Vector2.zero, new Vector2(110f, 110f)).GetComponent<Image>();

                GameObject ribbon = CreatePanel(card.transform, "RibbonBar", new Vector2(0.5f, 0.5f), new Vector2(360f, 58f), new Color(1f, 0.22f, 0.45f, 1f));
                ribbon.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, 18f);
                _upgradeCardHeaderBars[i] = ribbon.GetComponent<Image>();

                _upgradeCardTitles[i] = CreateText(ribbon.transform, "CardTitle", "Kiếm Ánh Sáng (Lv.2)",
                    Vector2.zero, new Vector2(340f, 52f), 23, Color.white, FontStyle.Bold);

                _upgradeCardSubtitles[i] = CreateText(card.transform, "CardSubtitle", "Nâng cấp Vũ khí Chính",
                    new Vector2(0f, -32f), new Vector2(340f, 30f), 17, new Color(0.95f, 0.88f, 0.55f), FontStyle.Bold);

                _upgradeCardDescs[i] = CreateText(card.transform, "CardDesc", "Tăng sát thương và tầm quét cận chiến.",
                    new Vector2(0f, -135f), new Vector2(340f, 165f), 18, new Color(0.92f, 0.95f, 1f), FontStyle.Normal);

                Button btn = card.AddComponent<Button>();
                btn.targetGraphic = card.GetComponent<Image>();
                _upgradeCardButtons[i] = btn;
            }
        }

        public void ShowLevelUpCards(List<UpgradeOption> options)
        {
            RefreshStateUI();
            if (PlayerController.Instance != null && _levelUpHeaderText != null)
            {
                _levelUpHeaderText.text = $"LÊN CẤP LEVEL {PlayerController.Instance.CurrentLevel}! CHỌN 1 NÂNG CẤP VŨ KHÍ / KỸ NĂNG";
            }

            Color[] ribbonColors = new Color[]
            {
                new Color(0.98f, 0.22f, 0.45f, 1f),
                new Color(0.05f, 0.68f, 0.98f, 1f),
                new Color(0.38f, 0.44f, 0.62f, 1f)
            };

            for (int i = 0; i < 3; i++)
            {
                if (i >= options.Count) continue;
                UpgradeOption opt = options[i];
                if (i < _upgradeCardIcons.Length && _upgradeCardIcons[i] != null)
                    _upgradeCardIcons[i].sprite = ResourceCache.GetSprite(opt.IconPath, 64f);
                if (i < _upgradeCardHeaderBars.Length && _upgradeCardHeaderBars[i] != null)
                    _upgradeCardHeaderBars[i].color = ribbonColors[Mathf.Clamp(opt.CardStyleIndex, 0, 2)];
                if (i < _upgradeCardTitles.Length && _upgradeCardTitles[i] != null)
                    _upgradeCardTitles[i].text = opt.Title;
                if (i < _upgradeCardSubtitles.Length && _upgradeCardSubtitles[i] != null)
                    _upgradeCardSubtitles[i].text = opt.Subtitle;
                if (i < _upgradeCardDescs.Length && _upgradeCardDescs[i] != null)
                    _upgradeCardDescs[i].text = opt.Description;
            }
        }

        // ==================== 6. PAUSE & SETTINGS PANEL ====================
        private void BuildPauseSettingsPanel()
        {
            _pausePanel = CreateFullScreenPanel("PauseSettingsPanel", new Color(0.03f, 0.04f, 0.08f, 0.86f));
            GameObject box = CreatePanel(_pausePanel.transform, "PauseBox", new Vector2(0.5f, 0.5f), new Vector2(920f, 760f), new Color(0.12f, 0.15f, 0.23f, 0.98f));
            AddOutline(box, new Color(0.6f, 0.75f, 1f, 0.9f), 3f);

            CreateText(box.transform, "PauseTitle", "Tạm dừng",
                new Vector2(0f, 320f), new Vector2(820f, 48f), 34, new Color(1f, 0.86f, 0.28f), FontStyle.Bold);

            CreateText(box.transform, "AudioLbl", "ĐIỀU CHỈNH ÂM THANH (NHẠC NỀN BGM & HIỆU ỨNG SFX):",
                new Vector2(0f, 255f), new Vector2(780f, 32f), 20, new Color(0.75f, 0.92f, 1f), FontStyle.Bold);

            _btnBgmToggle = CreateMenuButton(box.transform, "BgmToggle", "Nhạc nền", new Vector2(-210f, 200f), new Vector2(390f, 48f),
                new Color(0.22f, 0.42f, 0.65f), null);

            _btnSfxToggle = CreateMenuButton(box.transform, "SfxToggle", "Âm thanh", new Vector2(210f, 200f), new Vector2(390f, 48f),
                new Color(0.22f, 0.42f, 0.65f), null);

            CreateText(box.transform, "DemoTitle", "CÔNG CỤ KIỂM THỬ & BÁO CÁO NHANH (DEMO / TEST TOOLS):",
                new Vector2(0f, 128f), new Vector2(820f, 32f), 19, new Color(0.6f, 1f, 0.72f), FontStyle.Bold);

            _btnTestLvUp = CreateMenuButton(box.transform, "BtnTestLvUp", "+1 Lên Cấp Ngay (Mở Thẻ Bài Nâng Cấp)", new Vector2(-210f, 72f), new Vector2(390f, 48f),
                new Color(0.52f, 0.32f, 0.68f), null);

            _btnTestAddKills = CreateMenuButton(box.transform, "BtnTestAddKills", "+50 Quái Tiêu Diệt (+50 Kill Count)", new Vector2(210f, 72f), new Vector2(390f, 48f),
                new Color(0.52f, 0.32f, 0.68f), null);

            _btnTestMiniBoss = CreateMenuButton(box.transform, "BtnTestMiniBoss", "Triệu Hồi Mini Boss Của Màn Ngay", new Vector2(-210f, 12f), new Vector2(390f, 48f),
                new Color(0.68f, 0.38f, 0.18f), null);

            _btnTestFinalBoss = CreateMenuButton(box.transform, "BtnTestFinalBoss", "Triệu Hồi Final Boss Của Màn Ngay", new Vector2(210f, 12f), new Vector2(390f, 48f),
                new Color(0.75f, 0.22f, 0.25f), null);

            _btnTestGodMode = CreateMenuButton(box.transform, "BtnTestGodMode", "Hồi Đầy HP & Bật/Tắt Bất Tử (God Mode: TẮT)", new Vector2(0f, -48f), new Vector2(810f, 46f),
                new Color(0.20f, 0.55f, 0.45f), null);
            _pauseGodModeBtnText = _btnTestGodMode.GetComponentInChildren<Text>();

            _btnResume = CreateMenuButton(box.transform, "BtnResume", "Tiếp tục", new Vector2(0f, -135f), new Vector2(560f, 56f),
                new Color(0.20f, 0.65f, 0.32f), null);

            _btnRetryStage = CreateMenuButton(box.transform, "BtnRetryStage", "Chơi lại", new Vector2(-145f, -206f), new Vector2(270f, 50f),
                new Color(0.82f, 0.48f, 0.15f), null);

            _btnPauseToMenu = CreateMenuButton(box.transform, "BtnPauseToMenu", "Về trang chủ", new Vector2(145f, -206f), new Vector2(270f, 50f),
                new Color(0.55f, 0.22f, 0.26f), null);

            _btnResetSave = CreateMenuButton(box.transform, "BtnResetSave", "Xóa Dữ Liệu Lưu (save_data.json)", new Vector2(0f, -276f), new Vector2(560f, 44f),
                new Color(0.32f, 0.18f, 0.22f), null);
            _resetSaveBtnText = _btnResetSave.GetComponentInChildren<Text>();
            if (_resetSaveBtnText != null) _resetSaveBtnText.fontSize = 36;
        }

        // ==================== 7. VICTORY & DEFEAT PANELS ====================
        private void BuildVictoryPanel()
        {
            _victoryPanel = CreateFullScreenPanel("VictoryPanel", new Color(0f, 0f, 0f, 0.92f));
            CreateImage(_victoryPanel.transform, "BgWin", "Sprites/bg_win", Vector2.zero, new Vector2(1920f, 1080f));

            GameObject overlay = CreatePanel(_victoryPanel.transform, "WinOverlayBox", new Vector2(0.5f, 0.5f), new Vector2(1020f, 640f), new Color(0.07f, 0.12f, 0.18f, 0.88f));
            AddOutline(overlay, new Color(1f, 0.84f, 0.25f, 0.95f), 3f);

            _victoryTitleText = CreateText(overlay.transform, "WinTitle", "CHIẾN THẮNG MÀN CHƠI (STAGE CLEAR!)",
                new Vector2(0f, 235f), new Vector2(960f, 64f), 46, new Color(1f, 0.88f, 0.25f), FontStyle.Bold);

            _victoryDetailText = CreateText(overlay.transform, "WinDetail", "",
                new Vector2(0f, 35f), new Vector2(920f, 270f), 22, Color.white, FontStyle.Normal);

            _btnNextStage = CreateMenuButton(overlay.transform, "BtnNextStage", "Màn tiếp theo", new Vector2(210f, -195f), new Vector2(420f, 64f),
                new Color(0.18f, 0.68f, 0.34f), null);
            _victoryNextStageBtnObj = _btnNextStage.gameObject;

            _btnWinMainMenu = CreateMenuButton(overlay.transform, "BtnWinMainMenu", "Về trang chủ", new Vector2(-210f, -195f), new Vector2(360f, 64f),
                new Color(0.28f, 0.42f, 0.65f), null);
        }

        private void BuildDefeatPanel()
        {
            _defeatPanel = CreateFullScreenPanel("DefeatPanel", new Color(0.05f, 0.015f, 0.025f, 1f));
            GameObject bgArt = CreateImage(_defeatPanel.transform, "BgDefeat", "Sprites/bg_defeat", Vector2.zero, new Vector2(1920f, 1080f));
            Image bgArtImg = bgArt.GetComponent<Image>();
            if (bgArtImg != null)
            {
                bgArtImg.preserveAspect = false;
                bgArtImg.color = new Color(0.82f, 0.72f, 0.74f, 0.65f);
            }

            GameObject overlay = CreatePanel(_defeatPanel.transform, "DefeatOverlayBox", new Vector2(0.5f, 0.5f), new Vector2(1140f, 670f), new Color(0.11f, 0.04f, 0.06f, 0.94f));
            AddOutline(overlay, new Color(0.95f, 0.25f, 0.28f, 0.95f), 3f);

            // Header Ribbon
            GameObject headerBar = CreatePanel(overlay.transform, "DefeatHeaderRibbon", new Vector2(0.5f, 0.5f), new Vector2(1060f, 92f), new Color(0.28f, 0.06f, 0.08f, 0.96f));
            headerBar.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, 260f);
            AddOutline(headerBar, new Color(1f, 0.35f, 0.35f, 0.85f), 2f);

            CreateText(headerBar.transform, "DefeatTitle", "THẤT BẠI — GAME OVER",
                new Vector2(0f, 14f), new Vector2(1000f, 54f), 46, new Color(1f, 0.34f, 0.34f), FontStyle.Bold);
            CreateText(headerBar.transform, "DefeatSubtitle", "Nhà mạo hiểm gia đã kiệt sức trên chiến trường Astral",
                new Vector2(0f, -26f), new Vector2(1000f, 28f), 18, new Color(0.95f, 0.82f, 0.82f), FontStyle.Italic);

            // Left: Fallen Hero Portrait Card
            GameObject heroCard = CreatePanel(overlay.transform, "DefeatHeroCard", new Vector2(0.5f, 0.5f), new Vector2(260f, 295f), new Color(0.07f, 0.03f, 0.05f, 0.96f));
            heroCard.GetComponent<RectTransform>().anchoredPosition = new Vector2(-395f, 35f);
            AddOutline(heroCard, new Color(0.85f, 0.32f, 0.35f, 0.85f), 2f);

            _defeatHeroPortrait = CreateImage(heroCard.transform, "DefeatHeroPortrait", "Sprites/hero_mercy", new Vector2(0f, 32f), new Vector2(190f, 190f)).GetComponent<Image>();
            _defeatHeroBadgeText = CreateText(heroCard.transform, "DefeatHeroBadge", "Mercy • Level 1",
                new Vector2(0f, -108f), new Vector2(240f, 52f), 20, new Color(1f, 0.86f, 0.35f), FontStyle.Bold);

            // Right: Combat Run Summary Box
            GameObject summaryCard = CreatePanel(overlay.transform, "DefeatSummaryCard", new Vector2(0.5f, 0.5f), new Vector2(765f, 295f), new Color(0.07f, 0.03f, 0.05f, 0.92f));
            summaryCard.GetComponent<RectTransform>().anchoredPosition = new Vector2(148f, 35f);
            AddOutline(summaryCard, new Color(0.65f, 0.28f, 0.32f, 0.75f), 2f);

            _defeatDetailText = CreateText(summaryCard.transform, "DefeatDetail",
                "Tổng kết trận đấu sẽ hiển thị tại đây khi nhân vật kiệt sức (HP = 0).\n\n• Cấp độ: Level 1  |  Thời gian sống sót: 00:00\n• Quái tiêu diệt: 0 / 250 Kills  |  Vàng đã lưu: +0G\n• Tổng sát thương: 0 DMG (0 Chí mạng)\n• Vũ khí MVP: Kiếm Ánh Sáng",
                Vector2.zero, new Vector2(715f, 255f), 21, new Color(0.96f, 0.92f, 0.92f), FontStyle.Normal, TextAnchor.MiddleLeft);

            // Bottom 3 Action Buttons: Main Menu | Merchant Shop | Retry Stage
            _btnDefeatMenu = CreateMenuButton(overlay.transform, "BtnDefeatMenu", "Về trang chủ", new Vector2(-355f, -185f), new Vector2(320f, 64f),
                new Color(0.28f, 0.32f, 0.44f), null);

            _btnDefeatShop = CreateMenuButton(overlay.transform, "BtnDefeatShop", "Thương gia (Nâng cấp)", new Vector2(0f, -185f), new Vector2(340f, 64f),
                new Color(0.72f, 0.50f, 0.14f), null);

            _btnRetry = CreateMenuButton(overlay.transform, "BtnRetry", "Chơi lại màn này", new Vector2(355f, -185f), new Vector2(320f, 64f),
                new Color(0.86f, 0.32f, 0.18f), null);

            CreateText(overlay.transform, "DefeatFooterTip",
                "Vàng thu thập trong trận đã tự động lưu vào save_data.json — hãy ghé Thương gia cường hóa chỉ số trước khi tái chiến!",
                new Vector2(0f, -268f), new Vector2(1060f, 34f), 17, new Color(0.95f, 0.85f, 0.55f), FontStyle.Italic);
        }

        // ==================== UI UPDATE & REFRESH ====================
        public void SetEditorActivePanel(GameFlowState st)
        {
            if (_mainMenuPanel != null) _mainMenuPanel.SetActive(st == GameFlowState.MainMenu);
            if (_setupPanel != null) _setupPanel.SetActive(st == GameFlowState.PreGameSetup);
            if (_merchantPanel != null) _merchantPanel.SetActive(st == GameFlowState.MerchantShop);

            bool showHud = (st == GameFlowState.Playing || st == GameFlowState.LevelUpSelection || st == GameFlowState.Paused);
            if (_hudPanel != null) _hudPanel.SetActive(showHud);
            if (_levelUpPanel != null) _levelUpPanel.SetActive(st == GameFlowState.LevelUpSelection);
            if (_pausePanel != null) _pausePanel.SetActive(st == GameFlowState.Paused);
            if (_victoryPanel != null) _victoryPanel.SetActive(st == GameFlowState.Victory);
            if (_defeatPanel != null) _defeatPanel.SetActive(st == GameFlowState.Defeat);
        }

        public void RefreshStateUI()
        {
            if (_manager == null) return;
            GameFlowState st = _manager.State;

            SetEditorActivePanel(st);

            if (st == GameFlowState.PreGameSetup)
            {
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
            _lastEquipmentHash = -1;
        }

        private void PopulateVictoryScreen()
        {
            if (_victoryTitleText == null || _victoryDetailText == null) return;
            StageDefinition stg = _manager.CurrentStage ?? GameDatabase.GetStage(1);
            PlayerController p = PlayerController.Instance;
            int lv = p != null ? p.CurrentLevel : 1;
            int mins = Mathf.FloorToInt(_manager.StageElapsedTime / 60f);
            int secs = Mathf.FloorToInt(_manager.StageElapsedTime % 60f);
            string combatStats =
                $"<color=#FFE066>• Nhân vật:</color> {GameDatabase.GetHero(_manager.SelectedHero).DisplayName} (Level {lv})  |  <color=#88E5FF>Thời gian:</color> {mins:00}:{secs:00}\n" +
                $"<color=#7FFFD4>• Quái tiêu diệt:</color> {_manager.CurrentKills} Kills  |  <color=#FFD700>Vàng trận này:</color> +{_manager.SessionGold}G (Tổng: {_manager.TotalSavedGold}G)\n" +
                $"<color=#FFAE66>• Tổng sát thương:</color> {Mathf.RoundToInt(_manager.TotalDamageDealt):N0} DMG (<color=#FFE066>{_manager.TotalCritHits} Chí mạng</color>)\n" +
                $"<color=#99FFAA>• Vũ khí MVP:</color> {_manager.GetMvpWeaponSummary()}";

            if (_manager.SelectedStageNumber >= 3)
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
            if (_defeatDetailText == null) return;

            var snap = GrindAndGloryManager.LastDefeatSnapshot;
            bool useSnap = snap.HasSnapshot;

            HeroId heroId = useSnap ? snap.Hero : _manager.SelectedHero;
            HeroDefinition hDef = GameDatabase.GetHero(heroId);
            StageDefinition stg = _manager.CurrentStage ?? GameDatabase.GetStage(useSnap ? snap.StageNumber : _manager.SelectedStageNumber);
            PlayerController p = PlayerController.Instance;

            int lv = useSnap ? snap.LevelReached : (p != null ? p.CurrentLevel : 1);
            int kills = useSnap ? snap.Kills : _manager.CurrentKills;
            int targetKills = useSnap ? snap.FinalBossKillsRequired : stg.FinalBossKillsRequired;
            int sessGold = useSnap ? snap.SessionGold : _manager.SessionGold;
            float elapsed = useSnap ? snap.ElapsedSeconds : _manager.StageElapsedTime;
            float totalDmg = useSnap ? snap.TotalDamageDealt : _manager.TotalDamageDealt;
            int crits = useSnap ? snap.TotalCritHits : _manager.TotalCritHits;
            string mvp = useSnap && !string.IsNullOrEmpty(snap.MvpWeaponSummary) ? snap.MvpWeaponSummary : _manager.GetMvpWeaponSummary();
            string stageTitle = useSnap && !string.IsNullOrEmpty(snap.StageTitle) ? snap.StageTitle : stg.Title;

            int mins = Mathf.FloorToInt(elapsed / 60f);
            int secs = Mathf.FloorToInt(elapsed % 60f);

            if (_defeatHeroPortrait != null && hDef != null)
            {
                _defeatHeroPortrait.sprite = ResourceCache.GetSprite(hDef.PortraitSprite, 64f);
            }
            if (_defeatHeroBadgeText != null && hDef != null)
            {
                _defeatHeroBadgeText.text = $"{hDef.CodeName}\n<color=#88E5FF>Level {lv}</color>";
            }

            _defeatDetailText.text =
                $"<color=#FF8888><b>ĐỊA ĐIỂM:</b></color> <b>{stageTitle}</b>\n" +
                $"Nhà mạo hiểm gia <b>{hDef?.CodeName}</b> đã gục ngã khi lượng máu (HP) về 0.\n\n" +
                $"<color=#FFE066>• Cấp độ đạt được:</color> Level {lv}  |  <color=#88E5FF>Thời gian sống sót:</color> {mins:00}:{secs:00}\n" +
                $"<color=#7FFFD4>• Quái tiêu diệt:</color> {kills} / {targetKills} Kills  |  <color=#FFD700>Vàng trận này:</color> +{sessGold}G (Tổng: {_manager.TotalSavedGold}G)\n" +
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

            if (_manager == null || _hudPanel == null || !_hudPanel.activeSelf) return;
            UpdateLiveGameplayHud();
        }

        private void UpdateLiveGameplayHud()
        {
            PlayerController p = PlayerController.Instance;
            StageDefinition stg = _manager.CurrentStage;
            if (p == null || p.HeroDef == null || stg == null) return;

            if (_hudHeroPortrait != null) _hudHeroPortrait.sprite = ResourceCache.GetSprite(p.HeroDef.PortraitSprite, 64f);
            if (_hudLevelText != null) _hudLevelText.text = $"LV. {p.CurrentLevel} — {p.HeroDef.CodeName} ({p.HeroDef.RoleTitle})";

            float hpRatio = Mathf.Clamp01(p.CurrentHP / Mathf.Max(1f, p.MaxHP));
            if (_hudHpFill != null) _hudHpFill.rectTransform.sizeDelta = new Vector2(400f * hpRatio, 28f);
            if (_hudHpText != null) _hudHpText.text = $"HP: {Mathf.CeilToInt(p.CurrentHP)} / {Mathf.CeilToInt(p.MaxHP)}";

            int prevExp = GameDatabase.GetCumulativeExpThreshold(p.CurrentLevel - 1);
            int nextExp = GameDatabase.GetCumulativeExpThreshold(p.CurrentLevel);
            int curInLv = Mathf.Max(0, p.TotalExp - prevExp);
            int reqInLv = Mathf.Max(1, nextExp - prevExp);
            float expRatio = Mathf.Clamp01((float)curInLv / reqInLv);
            if (_hudExpFill != null) _hudExpFill.rectTransform.sizeDelta = new Vector2(400f * expRatio, 22f);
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

            if (_hudKillCounterText != null) _hudKillCounterText.text = $"QUÁI TIÊU DIỆT: {_manager.CurrentKills} / {stg.FinalBossKillsRequired}";
            string miniStatus = _manager.MiniBossDefeated ? "<color=#66FF88>Đã hạ Mini Boss</color>" : $"Mini Boss: {_manager.CurrentKills}/{stg.MiniBossKillsRequired}";
            string finalStatus = _manager.FinalBossSpawned ? "<color=#FF6666>ĐANG ĐẤU FINAL BOSS!</color>" : $"Final Boss: {_manager.CurrentKills}/{stg.FinalBossKillsRequired}";
            if (_hudBossProgressText != null) _hudBossProgressText.text = $"{miniStatus}  •  {finalStatus}";

            if (_hudRadarTrackerText != null) _hudRadarTrackerText.text = BuildRadarStatusString(p);

            int mins = Mathf.FloorToInt(_manager.StageElapsedTime / 60f);
            int secs = Mathf.FloorToInt(_manager.StageElapsedTime % 60f);
            if (_hudGoldAndTimeText != null) _hudGoldAndTimeText.text = $"Vàng: {_manager.TotalSavedGold}G  |  {mins:00}:{secs:00}";

            // Boss Bar
            if (_hudBossBarObj != null)
            {
                if (_manager.ActiveBoss != null && !_manager.ActiveBoss.IsDead)
                {
                    _hudBossBarObj.SetActive(true);
                    EnemyController boss = _manager.ActiveBoss;
                    string tag = boss.Definition.Category == MonsterCategory.FinalBoss ? "FINAL BOSS" : "MINI BOSS";
                    if (_hudBossNameText != null) _hudBossNameText.text = $"{tag}: {boss.Definition.DisplayName.ToUpper()}";
                    float bRatio = Mathf.Clamp01(boss.CurrentHP / Mathf.Max(1f, boss.MaxHP));
                    if (_hudBossHpFill != null) _hudBossHpFill.rectTransform.sizeDelta = new Vector2(680f * bRatio, 24f);
                    if (_hudBossHpValueText != null) _hudBossHpValueText.text = $"{Mathf.CeilToInt(boss.CurrentHP)} / {Mathf.CeilToInt(boss.MaxHP)}";
                }
                else
                {
                    _hudBossBarObj.SetActive(false);
                }
            }

            // Refresh Weapon & Passive Slots when equipment or level changes
            int hash = ComputeEquipmentHash(p);
            if (hash != _lastEquipmentHash)
            {
                _lastEquipmentHash = hash;
                RebuildHudEquipmentSlots(p);
            }
        }

        private string BuildRadarStatusString(PlayerController p)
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

            if (_manager.ActiveBoss != null && !_manager.ActiveBoss.IsDead)
            {
                Vector2 diff = (Vector2)_manager.ActiveBoss.transform.position - pPos;
                return $"<color=#FF7777>⚠ MỤC TIÊU BOSS: {_manager.ActiveBoss.Definition.DisplayName} ({GetCompassArrow(diff)} {diff.magnitude:0.0}m)</color>";
            }

            return $"Quái quanh khu vực: {EnemyController.ActiveEnemies.Count} mục tiêu";
        }

        private string GetCompassArrow(Vector2 diff)
        {
            if (diff.sqrMagnitude < 0.25f) return "●";
            float angle = Mathf.Atan2(diff.y, diff.x) * Mathf.Rad2Deg;
            if (angle < 0f) angle += 360f;
            int sector = Mathf.RoundToInt(angle / 45f) % 8;
            string[] arrows = { "→ Đông", "↗ ĐB", "↑ Bắc", "↖ TB", "← Tây", "↙ TN", "↓ Nam", "↘ ĐN" };
            return arrows[sector];
        }

        private int ComputeEquipmentHash(PlayerController p)
        {
            int h = 17 + p.CurrentLevel * 13 + Mathf.RoundToInt(p.BaseAttackStat);
            foreach (var kv in p.EquippedWeapons) h = h * 31 + kv.Key.GetHashCode() + kv.Value;
            foreach (var kv in p.EquippedPassives) h = h * 31 + kv.Key.GetHashCode() + kv.Value;
            return h;
        }

        private void RebuildHudEquipmentSlots(PlayerController p)
        {
            if (_weaponSlotsContainer == null || _passiveSlotsContainer == null) return;
            for (int i = _weaponSlotsContainer.childCount - 1; i >= 0; i--)
            {
                if (Application.isPlaying) Destroy(_weaponSlotsContainer.GetChild(i).gameObject);
                else DestroyImmediate(_weaponSlotsContainer.GetChild(i).gameObject);
            }
            for (int i = _passiveSlotsContainer.childCount - 1; i >= 0; i--)
            {
                if (Application.isPlaying) Destroy(_passiveSlotsContainer.GetChild(i).gameObject);
                else DestroyImmediate(_passiveSlotsContainer.GetChild(i).gameObject);
            }

            // Up to 6 weapon slots
            for (int i = 0; i < 6; i++)
            {
                float x = (i - 2.5f) * 84f;
                GameObject slot = CreatePanel(_weaponSlotsContainer, $"WSlot_{i}", new Vector2(0.5f, 0.5f), new Vector2(76f, 74f), new Color(0.14f, 0.17f, 0.26f, 1f));
                slot.GetComponent<RectTransform>().anchoredPosition = new Vector2(x, 0f);
                AddOutline(slot, new Color(0.95f, 0.75f, 0.25f, 0.8f), 1.5f);

                if (i < p.WeaponOrder.Count)
                {
                    string wId = p.WeaponOrder[i];
                    int lv = p.GetWeaponLevel(wId);
                    float dmg = p.GetComputedWeaponDamage(wId);
                    WeaponDefinition wDef = GameDatabase.Weapons[wId];
                    CreateImage(slot.transform, "Icon", wDef.IconSprite, new Vector2(0f, 10f), new Vector2(44f, 44f));
                    CreateText(slot.transform, "Lv", $"Lv.{lv} ({dmg:0})", new Vector2(0f, -24f), new Vector2(74f, 20f), 12, new Color(1f, 0.9f, 0.3f), FontStyle.Bold);
                }
            }

            // 5 passive skill slots
            string[] pIds = { "cuong_luc", "than_toc", "giap_cung", "hoi_phuc", "tu_truong" };
            for (int i = 0; i < pIds.Length; i++)
            {
                float x = (i - 2f) * 78f;
                string pid = pIds[i];
                int lv = p.GetPassiveLevel(pid);
                PassiveSkillDefinition pDef = GameDatabase.PassiveSkills[pid];

                Color bgCol = lv > 0 ? new Color(0.16f, 0.26f, 0.38f, 1f) : new Color(0.11f, 0.13f, 0.18f, 0.65f);
                GameObject slot = CreatePanel(_passiveSlotsContainer, $"PSlot_{pid}", new Vector2(0.5f, 0.5f), new Vector2(70f, 74f), bgCol);
                slot.GetComponent<RectTransform>().anchoredPosition = new Vector2(x, 0f);
                AddOutline(slot, lv > 0 ? new Color(0.4f, 0.85f, 1f, 0.9f) : new Color(0.3f, 0.35f, 0.45f, 0.5f), 1.5f);

                GameObject iconObj = CreateImage(slot.transform, "Icon", pDef.IconSprite, new Vector2(0f, 10f), new Vector2(44f, 44f));
                iconObj.GetComponent<Image>().color = lv > 0 ? Color.white : new Color(1f, 1f, 1f, 0.28f);
                CreateText(slot.transform, "Lv", lv > 0 ? $"Lv.{lv}" : "-", new Vector2(0f, -24f), new Vector2(66f, 20f), 13,
                    lv > 0 ? new Color(0.5f, 0.95f, 1f) : new Color(0.6f, 0.6f, 0.6f), FontStyle.Bold);
            }
        }

        // ==================== UI BUILDER HELPERS ====================
        private GameObject CreateFullScreenPanel(string name, Color bgColor)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(_canvas.transform, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            Image img = go.GetComponent<Image>();
            img.sprite = ResourceCache.GetWhiteSprite();
            img.color = bgColor;
            return go;
        }

        private GameObject CreatePanel(Transform parent, string name, Vector2 anchor, Vector2 size, Color color)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.sizeDelta = size;
            rt.anchoredPosition = Vector2.zero;
            Image img = go.GetComponent<Image>();
            img.sprite = ResourceCache.GetWhiteSprite();
            img.color = color;
            img.raycastTarget = false;
            return go;
        }

        private GameObject CreateImage(Transform parent, string name, string resourcePath, Vector2 pos, Vector2 size)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            Image img = go.GetComponent<Image>();
            img.sprite = ResourceCache.GetSprite(resourcePath, 64f);
            img.preserveAspect = true;
            img.raycastTarget = false;
            return go;
        }

        private Text CreateText(Transform parent, string name, string content, Vector2 pos, Vector2 size, int fontSize, Color color, FontStyle style = FontStyle.Normal, TextAnchor align = TextAnchor.MiddleCenter)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = size * 2.0f;
            rt.localScale = new Vector3(0.5f, 0.5f, 1.0f);

            Text txt = go.GetComponent<Text>();
            txt.font = GetUIFont();
            txt.text = content;
            txt.fontSize = Mathf.Max(20, fontSize) * 2;
            txt.color = color;
            txt.fontStyle = style;
            txt.alignment = align;
            txt.horizontalOverflow = HorizontalWrapMode.Wrap;
            txt.verticalOverflow = VerticalWrapMode.Overflow;
            txt.supportRichText = true;
            txt.raycastTarget = false;

            Shadow sh = go.AddComponent<Shadow>();
            sh.effectColor = new Color(0f, 0f, 0f, 0.18f);
            sh.effectDistance = new Vector2(0.5f, -0.5f);
            return txt;
        }

        private Button CreateMenuButton(Transform parent, string name, string label, Vector2 pos, Vector2 size, Color bgColor, UnityEngine.Events.UnityAction onClick)
        {
            GameObject go = CreatePanel(parent, name, new Vector2(0.5f, 0.5f), size, bgColor);
            go.GetComponent<RectTransform>().anchoredPosition = pos;
            Image img = go.GetComponent<Image>();
            img.raycastTarget = true;
            AddOutline(go, new Color(0.55f, 0.7f, 0.85f, 0.25f), 1f);

            Button btn = go.AddComponent<Button>();
            btn.targetGraphic = img;
            ColorBlock cb = btn.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = new Color(1.1f, 1.1f, 1.1f, 1f);
            cb.pressedColor = new Color(0.8f, 0.8f, 0.8f, 1f);
            btn.colors = cb;
            if (onClick != null) btn.onClick.AddListener(onClick);

            CreateText(go.transform, "Label", label, Vector2.zero, size - new Vector2(32f, 10f), 26, Color.white, FontStyle.Bold);
            return btn;
        }

        private void AddOutline(GameObject go, Color color, float dist)
        {
            Outline ol = go.AddComponent<Outline>();
            ol.effectColor = color;
            ol.effectDistance = new Vector2(dist, -dist);
        }
    }
}
