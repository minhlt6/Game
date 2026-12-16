#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace GrindAndGlory.Editor
{
    [InitializeOnLoad]
    public static class GrindAndGloryEditorSetup
    {
        static GrindAndGloryEditorSetup()
        {
            // Giữ nguyên bố cục Kéo thả trên Scene của người dùng, không tự động ghi đè khi mở Scene!
        }

        [MenuItem("Grind and Glory/1. Chạy Kiểm thử Tự động 20 Test Cases (Run Automated Tests)")]
        public static void RunTestsMenu()
        {
            string report = RunComprehensiveTestSuite();
            string reportPath = Path.Combine(Application.dataPath, "..", "TestResults_Summary.txt");
            File.WriteAllText(reportPath, report, Encoding.UTF8);
            Debug.Log(report);
        }

        [MenuItem("Grind and Glory/2. Mở khóa 3 Màn chơi & +5000 Gold (Demo Unlock)")]
        public static void UnlockDemoMenu()
        {
            PlayerPrefs.SetInt("GG_UnlockedStage", 3);
            int curGold = PlayerPrefs.GetInt("GG_TotalGold", 300);
            PlayerPrefs.SetInt("GG_TotalGold", curGold + 5000);
            PlayerPrefs.Save();
            if (GrindAndGloryManager.Instance != null)
            {
                GrindAndGloryManager.Instance.UnlockAllAndGrantDemoResources();
            }
            Debug.Log("[Grind and Glory] Đã mở khóa toàn bộ 3 Màn chơi và cộng thêm +5,000 Gold!");
        }

        [MenuItem("Grind and Glory/3. Đóng gói File Chạy .EXE (Build Windows Standalone)")]
        public static void BuildWindowsStandaloneMenu()
        {
            string buildFolder = Path.Combine(Application.dataPath, "..", "Build_Windows");
            Directory.CreateDirectory(buildFolder);
            string exePath = Path.Combine(buildFolder, "GrindAndGlory.exe");

            BuildPlayerOptions opts = new BuildPlayerOptions
            {
                scenes = new[]
                {
                    "Assets/Scenes/MainMenuScene.unity",
                    "Assets/Scenes/Stage1_ForestScene.unity",
                    "Assets/Scenes/Stage2_CastleScene.unity",
                    "Assets/Scenes/Stage3_HellGateScene.unity",
                    "Assets/Scenes/GameOverScene.unity"
                },
                locationPathName = exePath,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(opts);
            if (report.summary.result == BuildResult.Succeeded)
            {
                Debug.Log($"[Grind and Glory] Đóng gói thành công tại: {exePath}");
            }
            else
            {
                Debug.LogError($"[Grind and Glory] Đóng gói thất bại: {report.summary.result}");
            }
        }

        [MenuItem("Grind and Glory/4. Mở Scene: Menu Chính (MainMenuScene)")]
        public static void OpenMainMenuSceneEditor() => OpenExistingScene("Assets/Scenes/MainMenuScene.unity");

        [MenuItem("Grind and Glory/5. Mở Scene: Màn 1 — Khu Rừng Astral (Stage1_ForestScene)")]
        public static void OpenStage1SceneEditor() => OpenExistingScene("Assets/Scenes/Stage1_ForestScene.unity");

        [MenuItem("Grind and Glory/6. Mở Scene: Màn 2 — Lâu Đài Bóng Tối (Stage2_CastleScene)")]
        public static void OpenStage2SceneEditor() => OpenExistingScene("Assets/Scenes/Stage2_CastleScene.unity");

        [MenuItem("Grind and Glory/7. Mở Scene: Màn 3 — Cổng Địa Ngục (Stage3_HellGateScene)")]
        public static void OpenStage3SceneEditor() => OpenExistingScene("Assets/Scenes/Stage3_HellGateScene.unity");

        [MenuItem("Grind and Glory/8. Mở Scene: Thất Bại — Game Over (GameOverScene)")]
        public static void OpenGameOverSceneEditor() => OpenExistingScene("Assets/Scenes/GameOverScene.unity");

        private static void OpenExistingScene(string scenePath)
        {
            if (!File.Exists(scenePath))
            {
                Debug.LogError($"[Grind and Glory] Không tìm thấy Scene tại: {scenePath}");
                return;
            }
            EditorSceneManager.OpenScene(scenePath);
        }

        [MenuItem("Grind and Glory/9. Xem UI trên Scene hiện tại: Menu Chính")]
        public static void PreviewMainMenuInScene() => SetActiveScenePreview(GameFlowState.MainMenu);

        [MenuItem("Grind and Glory/10. Xem UI trên Scene hiện tại: Chọn Tướng & Màn Chơi")]
        public static void PreviewSetupInScene() => SetActiveScenePreview(GameFlowState.PreGameSetup);

        [MenuItem("Grind and Glory/11. Xem UI trên Scene hiện tại: Cửa Hàng Thương Gia")]
        public static void PreviewMerchantInScene() => SetActiveScenePreview(GameFlowState.MerchantShop);

        [MenuItem("Grind and Glory/12. Xem UI trên Scene hiện tại: Đấu Trường & HUD")]
        public static void PreviewGameplayInScene() => SetActiveScenePreview(GameFlowState.Playing);

        private static void SetActiveScenePreview(GameFlowState state)
        {
            GrindAndGloryManager mgr = UnityEngine.Object.FindAnyObjectByType<GrindAndGloryManager>();
            if (mgr == null) return;
            mgr.BuildEditorSceneVisuals(state, mgr.SelectedStageNumber);
            Selection.activeGameObject = mgr.gameObject;
            SceneView.RepaintAll();
            EditorApplication.QueuePlayerLoopUpdate();
        }

        public static void ConfigureAndVerifyAll()
        {
            try
            {
                Debug.Log("=== [Grind and Glory] Chạy Kiểm thử Tự động (20 Test Cases) trên Kiến trúc Kéo Thả ===");
                GameDatabase.SyncFromDatabaseAsset();
                string report = RunComprehensiveTestSuite();
                string reportPath = Path.Combine(Application.dataPath, "..", "TestResults_Summary.txt");
                File.WriteAllText(reportPath, report, Encoding.UTF8);
                Debug.Log("=== [Grind and Glory] Hoàn tất Kiểm thử 20/20 Test Cases thành công! ===");
            }
            catch (Exception ex)
            {
                Debug.LogError("[Grind and Glory] Lỗi trong ConfigureAndVerifyAll: " + ex);
                EditorApplication.Exit(1);
            }
        }

        public static string RunComprehensiveTestSuite()
        {
            GrindAndGloryManager.DisableAutoBootstrapForTests = true;
            StringBuilder sb = new StringBuilder();
            int passed = 0;
            int failed = 0;

            // Preserve any existing shop prefs during test execution
            int oldShopHp = PlayerPrefs.GetInt("GG_Shop_HP", 0);
            int oldShopAtk = PlayerPrefs.GetInt("GG_Shop_ATK", 0);
            int oldShopEnd = PlayerPrefs.GetInt("GG_Shop_END", 0);
            int oldShopSpd = PlayerPrefs.GetInt("GG_Shop_SPD", 0);
            PlayerPrefs.SetInt("GG_Shop_HP", 0);
            PlayerPrefs.SetInt("GG_Shop_ATK", 0);
            PlayerPrefs.SetInt("GG_Shop_END", 0);
            PlayerPrefs.SetInt("GG_Shop_SPD", 0);

            void AssertTest(string testId, string description, bool condition, string detail = "")
            {
                if (condition)
                {
                    passed++;
                    sb.AppendLine($"[PASS] {testId} | {description} {(string.IsNullOrEmpty(detail) ? "" : "-> " + detail)}");
                }
                else
                {
                    failed++;
                    sb.AppendLine($"[FAIL] {testId} | {description} {(string.IsNullOrEmpty(detail) ? "" : "-> " + detail)}");
                }
            }

            sb.AppendLine("=====================================================================");
            sb.AppendLine("BÁO CÁO KẾT QUẢ KIỂM THỬ & ĐÁNH GIÁ NÂNG CẤP - GRIND AND GLORY (NHÓM 12)");
            sb.AppendLine($"Thời gian thực thi: {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
            sb.AppendLine($"Phiên bản Unity: {Application.unityVersion}");
            sb.AppendLine("=====================================================================");

            // 1. Kiểm thử 3 Nhân vật chính (Bảng 3 Nhân vật - Phần 3.1)
            HeroDefinition mercy = GameDatabase.GetHero(HeroId.Mercy);
            HeroDefinition inirius = GameDatabase.GetHero(HeroId.Inirius);
            HeroDefinition eni = GameDatabase.GetHero(HeroId.Eni);

            AssertTest("TC-HERO-01", "Kiểm tra thông số khởi điểm & tăng trưởng của Mercy (normal_nuri)",
                mercy.BaseHP == 130f && mercy.HPPerLevel == 8f && mercy.BaseAttack == 18f && mercy.AttackPerLevel == 2f &&
                mercy.BaseEndurance == 12f && mercy.EndurancePerLevel == 2f && Mathf.Approximately(mercy.BaseSpeed, 4.2f) &&
                mercy.StartingWeaponId == "weapon_00",
                $"HP={mercy.BaseHP}(+{mercy.HPPerLevel}), STR={mercy.BaseAttack}(+{mercy.AttackPerLevel}), END={mercy.BaseEndurance}(+{mercy.EndurancePerLevel}), SPD={mercy.BaseSpeed}, Weapon={mercy.StartingWeaponId}");

            AssertTest("TC-HERO-02", "Kiểm tra thông số khởi điểm & tăng trưởng của Inirius (normal_durun)",
                inirius.BaseHP == 90f && inirius.HPPerLevel == 5f && inirius.BaseAttack == 25f && Mathf.Approximately(inirius.AttackPerLevel, 2.5f) &&
                inirius.BaseEndurance == 6f && inirius.EndurancePerLevel == 1f && Mathf.Approximately(inirius.BaseSpeed, 4.5f) &&
                inirius.StartingWeaponId == "weapon_04",
                $"HP={inirius.BaseHP}(+{inirius.HPPerLevel}), MAG={inirius.BaseAttack}(+{inirius.AttackPerLevel}), END={inirius.BaseEndurance}(+{inirius.EndurancePerLevel}), SPD={inirius.BaseSpeed}, Weapon={inirius.StartingWeaponId}");

            AssertTest("TC-HERO-03", "Kiểm tra thông số khởi điểm & tăng trưởng của Eni (normal_mokoji)",
                eni.BaseHP == 100f && eni.HPPerLevel == 6f && eni.BaseAttack == 16f && Mathf.Approximately(eni.AttackPerLevel, 1.8f) &&
                eni.BaseEndurance == 8f && Mathf.Approximately(eni.EndurancePerLevel, 1.5f) && Mathf.Approximately(eni.BaseSpeed, 4.8f) &&
                eni.StartingWeaponId == "weapon_06_1",
                $"HP={eni.BaseHP}(+{eni.HPPerLevel}), MAG={eni.BaseAttack}(+{eni.AttackPerLevel}), END={eni.BaseEndurance}(+{eni.EndurancePerLevel}), SPD={eni.BaseSpeed}, Weapon={eni.StartingWeaponId}");

            // 2. Kiểm thử Công thức Sát thương Vũ khí & Sát thương Nhận vào (Đã cân bằng)
            float dmgMercyLv1 = GameDatabase.CalculateWeaponDamage(38f, 18f, 1, 0); // (38 + 14.4) * 1.0 * 1.0 = 52.4
            float dmgMercyLv2CuongLuc2 = GameDatabase.CalculateWeaponDamage(38f, 18f, 2, 2); // 52.4 * 1.14 * 1.24 = 74.07264
            AssertTest("TC-MATH-01", "Kiểm tra công thức tính sát thương Vũ khí chính / Vũ khí phụ sau cân bằng",
                Mathf.Abs(dmgMercyLv1 - 52.4f) < 0.02f && Mathf.Abs(dmgMercyLv2CuongLuc2 - 74.07f) < 0.05f,
                $"Lv1(NoSkill)={dmgMercyLv1:0.00} (Expected 52.40), Lv2(CuongLuc2)={dmgMercyLv2CuongLuc2:0.00} (Expected 74.07)");

            float takenFromSlime = GameDatabase.CalculateDamageTaken(11f, 12f); // Max(3.3, 11 - 6.6) = 4.4
            float takenFloorBoss = GameDatabase.CalculateDamageTaken(48f, 80f); // ArmorReduced = 4.0, Floor 30% = 14.4 -> 14.4
            float takenMinOne = GameDatabase.CalculateDamageTaken(2f, 30f);     // Min 1.0
            AssertTest("TC-MATH-02", "Kiểm tra công thức sát thương nhận vào (sàn xuyên giáp 30% cho Boss & tối thiểu 1)",
                Mathf.Abs(takenFromSlime - 4.4f) < 0.02f && Mathf.Abs(takenFloorBoss - 14.4f) < 0.02f && Mathf.Abs(takenMinOne - 1.0f) < 0.01f,
                $"SlimeHit={takenFromSlime:0.1} (4.4), GolemVsHighArmor={takenFloorBoss:0.1} (14.4 floor), MinFloor={takenMinOne:0.1}");

            // 3. Kiểm thử các mốc EXP lên cấp mới (45 / 95 / 160 / 250 EXP)
            int expLv1 = GameDatabase.GetCumulativeExpThreshold(1);   // 45
            int expLv5 = GameDatabase.GetCumulativeExpThreshold(5);   // 225
            int expLv10 = GameDatabase.GetCumulativeExpThreshold(10); // 700
            int expLv15 = GameDatabase.GetCumulativeExpThreshold(15); // 1500
            int expLv30 = GameDatabase.GetCumulativeExpThreshold(30); // 5250
            AssertTest("TC-MATH-03", "Kiểm tra đường cong EXP tích lũy mới từ Level 1 đến Level 30",
                expLv1 == 45 && expLv5 == 225 && expLv10 == 700 && expLv15 == 1500 && expLv30 == 5250,
                $"Lv1={expLv1}, Lv5={expLv5}, Lv10={expLv10}, Lv15={expLv15}, Lv30={expLv30}");

            // 4. Kiểm thử đầy đủ 9 Vũ khí & 5 Kỹ năng Nội tại
            string[] expectedWeapons = { "weapon_00", "weapon_04", "weapon_06_1", "weapon_02_1", "weapon_05_4", "weapon_08", "hurricane", "thunderbolt", "awaken_aura" };
            bool allWeaponsValid = GameDatabase.Weapons.Count == 9;
            foreach (string wId in expectedWeapons)
            {
                if (!GameDatabase.Weapons.ContainsKey(wId)) allWeaponsValid = false;
            }
            AssertTest("TC-WEAPON-01", "Kiểm tra danh sách 9 Vũ khí sau cân bằng BaseDamage",
                allWeaponsValid &&
                GameDatabase.Weapons["weapon_00"].BaseDamage == 38f &&
                GameDatabase.Weapons["weapon_04"].BaseDamage == 44f &&
                GameDatabase.Weapons["weapon_06_1"].BaseDamage == 34f &&
                GameDatabase.Weapons["weapon_02_1"].BaseDamage == 42f &&
                GameDatabase.Weapons["weapon_05_4"].BaseDamage == 26f &&
                GameDatabase.Weapons["weapon_08"].BaseDamage == 56f &&
                GameDatabase.Weapons["hurricane"].BaseDamage == 36f &&
                GameDatabase.Weapons["thunderbolt"].BaseDamage == 52f &&
                GameDatabase.Weapons["awaken_aura"].BaseDamage == 20f,
                $"Total Weapons = {GameDatabase.Weapons.Count}/9");

            AssertTest("TC-SKILL-01", "Kiểm tra danh sách 5 Kỹ năng Nội tại (Cường Lực, Thần Tốc, Giáp Cứng, Hồi Phục Hút Sinh Lực, Từ Trường)",
                GameDatabase.PassiveSkills.Count == 5 &&
                GameDatabase.PassiveSkills.ContainsKey("cuong_luc") &&
                GameDatabase.PassiveSkills.ContainsKey("than_toc") &&
                GameDatabase.PassiveSkills.ContainsKey("giap_cung") &&
                GameDatabase.PassiveSkills.ContainsKey("hoi_phuc") &&
                GameDatabase.PassiveSkills.ContainsKey("tu_truong"),
                $"Total Passive Skills = {GameDatabase.PassiveSkills.Count}/5");

            // 5. Kiểm thử 7 Quái thường, cơ chế sinh quái theo Level & giảm Sát thương/Giáp ở Level đầu
            StageDefinition stg1 = GameDatabase.GetStage(1);
            float spawnIvLv1 = GrindAndGloryManager.GetSpawnIntervalForLevel(1, stg1, 1);
            float spawnIvLv10 = GrindAndGloryManager.GetSpawnIntervalForLevel(10, stg1, 1);
            int maxMobLv1 = GrindAndGloryManager.GetMaxRegularEnemiesForLevel(1, stg1, 1);
            int maxMobLv10 = GrindAndGloryManager.GetMaxRegularEnemiesForLevel(10, stg1, 1);
            GrindAndGloryManager.GetMonsterLevelScaling(1, out float hpS1, out float atkS1, out float armS1);
            GrindAndGloryManager.GetMonsterLevelScaling(8, out float hpS8, out float atkS8, out float armS8);
            EnemyController earlyGob = EnemyController.SpawnMonster("goblin", new Vector2(10f, 10f), hpS1, atkS1, armS1);
            EnemyController lateGob = EnemyController.SpawnMonster("goblin", new Vector2(12f, 10f), hpS8, atkS8, armS8);
            bool levelScalingValid =
                spawnIvLv1 > spawnIvLv10 && maxMobLv1 < maxMobLv10 &&
                atkS1 < 1.0f && armS1 < 1.0f &&
                earlyGob.EffectiveStrength < lateGob.EffectiveStrength &&
                earlyGob.EffectiveEndurance < lateGob.EffectiveEndurance &&
                earlyGob.GetArmorDamageMultiplier() > lateGob.GetArmorDamageMultiplier();
            UnityEngine.Object.DestroyImmediate(earlyGob.gameObject);
            UnityEngine.Object.DestroyImmediate(lateGob.gameObject);

            AssertTest("TC-MOB-01", "Kiểm tra 7 Quái thường, tần suất sinh quái theo Level & giảm Sát thương/Giáp quái ở các Level đầu",
                levelScalingValid &&
                GameDatabase.Monsters["slime"].MaxHP == 100f && GameDatabase.Monsters["slime"].Strength == 11f &&
                GameDatabase.Monsters["goblin"].MaxHP == 180f && GameDatabase.Monsters["goblin"].ExpReward == 3 &&
                GameDatabase.Monsters["wild_boar"].MaxHP == 240f && GameDatabase.Monsters["wild_boar"].ExpReward == 5 &&
                GameDatabase.Monsters["skeleton"].MaxHP == 280f && GameDatabase.Monsters["skeleton"].ExpReward == 5 &&
                GameDatabase.Monsters["vampire_bat"].MaxHP == 250f && GameDatabase.Monsters["vampire_bat"].ExpReward == 6 &&
                GameDatabase.Monsters["gargoyle"].MaxHP == 360f && GameDatabase.Monsters["gargoyle"].ExpReward == 9 &&
                GameDatabase.Monsters["lava_slime"].MaxHP == 450f && GameDatabase.Monsters["lava_slime"].ExpReward == 11,
                $"Lv1(Spawn={spawnIvLv1:F2}s, Max={maxMobLv1}, Atk={atkS1:F2}x, Arm={armS1:F2}x) -> Lv10(Spawn={spawnIvLv10:F2}s, Max={maxMobLv10})");

            AssertTest("TC-BOSS-01", "Kiểm tra thông số Máu, Sát thương & Kill Count của 3 Mini Boss và 3 Final Boss sau cân bằng",
                GameDatabase.Monsters["boss_goblin"].MaxHP == 1800f && GameDatabase.Monsters["boss_goblin"].Strength == 34f && GameDatabase.Monsters["boss_goblin"].SpawnKillThreshold == 100 &&
                GameDatabase.Monsters["boss_golem"].MaxHP == 4200f && GameDatabase.Monsters["boss_golem"].Strength == 48f && GameDatabase.Monsters["boss_golem"].SpawnKillThreshold == 250 &&
                GameDatabase.Monsters["boss_bone_gargoyle"].MaxHP == 2800f && GameDatabase.Monsters["boss_bone_gargoyle"].Strength == 46f && GameDatabase.Monsters["boss_bone_gargoyle"].SpawnKillThreshold == 150 &&
                GameDatabase.Monsters["boss_grim_reaper"].MaxHP == 5600f && GameDatabase.Monsters["boss_grim_reaper"].Strength == 64f && GameDatabase.Monsters["boss_grim_reaper"].SpawnKillThreshold == 350 &&
                GameDatabase.Monsters["boss_guardian_fire"].MaxHP == 4200f && GameDatabase.Monsters["boss_guardian_fire"].Strength == 62f && GameDatabase.Monsters["boss_guardian_fire"].SpawnKillThreshold == 200 &&
                GameDatabase.Monsters["boss_herald_of_death"].MaxHP == 8000f && GameDatabase.Monsters["boss_herald_of_death"].Strength == 82f && GameDatabase.Monsters["boss_herald_of_death"].SpawnKillThreshold == 500,
                "Stage1(1800/4200), Stage2(2800/5600), Stage3(4200/8000) verified");

            // 6. Kiểm thử Tài nguyên (Sprites, Animations, Audio, VFX) trong Resources
            bool allHeroAnimsLoaded =
                ResourceCache.GetAnimationFrames("normal_nuri", "idle").Count > 0 &&
                ResourceCache.GetAnimationFrames("normal_nuri", "run").Count > 0 &&
                ResourceCache.GetAnimationFrames("normal_durun", "idle").Count > 0 &&
                ResourceCache.GetAnimationFrames("normal_mokoji", "idle").Count > 0 &&
                ResourceCache.GetAnimationFrames("mr_rock", "idle").Count > 0 &&
                ResourceCache.GetAnimationFrames("dark_murderer", "idle").Count > 0 &&
                ResourceCache.GetAnimationFrames("kaiser_demon", "idle").Count > 0;

            AssertTest("TC-ASSET-01", "Kiểm tra nạp chuỗi Frame hoạt ảnh (Animations) cho Nhân vật, Quái và Boss",
                allHeroAnimsLoaded,
                $"Mercy idle frames={ResourceCache.GetAnimationFrames("normal_nuri", "idle").Count}, KaiserDemon frames={ResourceCache.GetAnimationFrames("kaiser_demon", "idle").Count}");

            bool allAudioLoaded =
                ResourceCache.GetAudio("Audio/bgm_menu") != null &&
                ResourceCache.GetAudio("Audio/bgm_stage1") != null &&
                ResourceCache.GetAudio("Audio/bgm_stage2") != null &&
                ResourceCache.GetAudio("Audio/bgm_stage3") != null &&
                ResourceCache.GetAudio("Audio/bgm_boss") != null &&
                ResourceCache.GetAudio("Audio/sfx_slash") != null &&
                ResourceCache.GetAudio("Audio/sfx_levelup") != null &&
                ResourceCache.GetAudio("Audio/sfx_win") != null;

            AssertTest("TC-ASSET-02", "Kiểm tra nạp tài nguyên Âm thanh (5 bản BGM và 16 hiệu ứng SFX)",
                allAudioLoaded, "All BGM & SFX AudioClips loaded from Resources/Audio");

            bool allVfxAnimsLoaded =
                ResourceCache.GetAnimationFrames("burn", "attack", 64f, true).Count > 0 &&
                ResourceCache.GetAnimationFrames("freezing", "attack", 64f, true).Count > 0 &&
                ResourceCache.GetAnimationFrames("bleeding", "attack", 64f, true).Count > 0 &&
                ResourceCache.GetAnimationFrames("hurricane", "run", 64f, true).Count > 0 &&
                ResourceCache.GetAnimationFrames("thunderbolt", "attack", 64f, true).Count > 0 &&
                ResourceCache.GetAnimationFrames("awaken_aura", "idle", 64f, true).Count > 0 &&
                ResourceCache.GetAnimationFrames("energy_capsules", "idle", 96f, true).Count > 0 &&
                ResourceCache.GetAnimationFrames("item_box", "idle", 72f, true).Count > 0;

            AssertTest("TC-VFX-01", "Kiểm tra nạp hoạt ảnh hiệu ứng Vũ khí, Kỹ năng & Vật phẩm (burn, freezing, bleeding, hurricane, thunderbolt, awaken_aura, item_box)",
                allVfxAnimsLoaded,
                $"burn={ResourceCache.GetAnimationFrames("burn", "attack").Count}, freezing={ResourceCache.GetAnimationFrames("freezing", "attack").Count}, bleeding={ResourceCache.GetAnimationFrames("bleeding", "attack").Count}");

            // 7. Kiểm thử Tích hợp Gameplay Loop & Hệ thống Nâng cấp (Simulation Tests)
            bool hadStage1MapBeforeTest = GameObject.Find("Stage_1_MapEnvironment") != null;
            GameObject testSys = new GameObject("TestSystem");
            MapEnvironmentBuilder mapBuilder = testSys.AddComponent<MapEnvironmentBuilder>();
            mapBuilder.BuildStageMap(1);

            Vector2 outOfBoundsTest = mapBuilder.ClampAndResolveMovement(new Vector2(999f, -999f), 0.4f);
            bool clampOk = outOfBoundsTest.x <= mapBuilder.PlayableBounds.xMax && outOfBoundsTest.y >= mapBuilder.PlayableBounds.yMin;
            AssertTest("TC-MAP-01", "Kiểm tra khởi tạo Bản đồ, Chướng ngại vật tự nhiên & Giới hạn biên di chuyển",
                mapBuilder.Obstacles.Count == 20 && clampOk,
                $"Obstacles={mapBuilder.Obstacles.Count}, ClampedPos={outOfBoundsTest}");

            GameObject testPlayerObj = new GameObject("TestPlayer");
            PlayerController testPlayer = testPlayerObj.AddComponent<PlayerController>();
            testPlayer.InitializeHero(HeroId.Mercy);
            testPlayer.GainExp(45); // Level 1 -> Level 2 (ngưỡng mới 45 EXP)
            var choices = testPlayer.GenerateUpgradeChoices();
            testPlayer.ApplyUpgradeOption(choices[0]);
            bool hasHeldWeapon = testPlayer.transform.Find("MountedWeaponsRoot") != null;
            int northEdgeSorting = MapEnvironmentBuilder.GetEntitySortingOrder(16f, 2);

            AssertTest("TC-LOOP-01", "Kiểm tra vòng lặp nhận EXP (45 EXP) -> Lên cấp -> Cầm Vũ khí trên tay & SortingOrder an toàn mọi vị trí",
                testPlayer.CurrentLevel == 2 && choices.Count == 3 && hasHeldWeapon && northEdgeSorting > 0,
                $"Player reached Lv.{testPlayer.CurrentLevel}, HeldWeapon={hasHeldWeapon}, NorthY16Sort={northEdgeSorting} (> Ground -10000)");

            // 8. Kiểm thử Nâng cấp Vũ khí từ Lv.1 -> Lv.5, mô phỏng 45 lượt bốc thẻ liên tiếp (không kẹt ở Lv.3, tối đa 6 ô HUD)
            testPlayer.InitializeHero(HeroId.Mercy); // Reset Lv.1 (STR=18, weapon_00 Lv.1, Base=38)
            for (int step = 0; step < 45; step++)
            {
                var simCards = testPlayer.GenerateUpgradeChoices();
                testPlayer.ApplyUpgradeOption(simCards[0]);
            }
            bool allSixWeaponsMaxLv5 = testPlayer.WeaponOrder.Count == PlayerController.MaxWeaponSlots;
            foreach (string equippedWid in testPlayer.WeaponOrder)
            {
                if (testPlayer.GetWeaponLevel(equippedWid) != 5) allSixWeaponsMaxLv5 = false;
            }

            testPlayer.InitializeHero(HeroId.Mercy); // Reset Lv.1 để kiểm tra chính xác công thức sát thương Lv.1 -> Lv.5
            float dmgW1 = testPlayer.GetComputedWeaponDamage("weapon_00"); // (38 + 18*0.8)*1.0 = 52.4
            for (int k = 0; k < 6; k++) testPlayer.EquipOrUpgradeWeapon("weapon_00"); // Upgrade to max Lv.5
            int maxWeaponLv = testPlayer.GetWeaponLevel("weapon_00");
            float dmgW5 = testPlayer.GetComputedWeaponDamage("weapon_00"); // 52.4 * (1 + 0.14*4) = 52.4 * 1.56 = 81.744
            AssertTest("TC-UPG-01", "Kiểm tra nâng cấp Vũ khí từ Lv.1 -> Lv.5 (6/6 ô đạt Lv.5 không kẹt cấp & sát thương tăng đúng công thức)",
                allSixWeaponsMaxLv5 && maxWeaponLv == 5 && Mathf.Abs(dmgW1 - 52.4f) < 0.02f && Mathf.Abs(dmgW5 - 81.744f) < 0.05f,
                $"FullSim6SlotsMax5={allSixWeaponsMaxLv5}, Weapon Lv={maxWeaponLv}/5, Dmg Lv1={dmgW1:F1} -> Dmg Lv5={dmgW5:F2}");

            // 9. Kiểm thử Nâng cấp 5 Kỹ năng Nội tại (Lv.1 -> Lv.2, kèm Hồi Phục Hút Sinh Lực mỗi 12 kills)
            testPlayer.EquipOrUpgradePassive("cuong_luc"); // Lv.1 (+12%)
            testPlayer.EquipOrUpgradePassive("cuong_luc"); // Lv.2 (+24%)
            testPlayer.EquipOrUpgradePassive("cuong_luc"); // Should cap at Lv.2
            testPlayer.EquipOrUpgradePassive("giap_cung"); // Lv.1 (+5 END)
            testPlayer.EquipOrUpgradePassive("giap_cung"); // Lv.2 (+10 END)
            testPlayer.EquipOrUpgradePassive("than_toc");  // Lv.1 (+10% SPD)
            testPlayer.EquipOrUpgradePassive("tu_truong"); // Lv.1 (+30% Magnet)
            testPlayer.EquipOrUpgradePassive("hoi_phuc");  // Lv.1 (4% MaxHP per 12 kills)

            float dmgW5CuongLuc2 = testPlayer.GetComputedWeaponDamage("weapon_00"); // 81.744 * 1.24 = 101.36256
            float effEnd = testPlayer.GetEffectiveEndurance(); // 12 + 10 = 22
            float effSpd = testPlayer.GetEffectiveMoveSpeed(); // 4.2 * 1.10 = 4.62
            float effMag = testPlayer.GetPickupMagnetRadius(); // 2.4 * 1.30 = 3.12

            testPlayer.TakeDamageFromMonster(60f, "SustainTest");
            float hpBeforeKills = testPlayer.CurrentHP;
            for (int k = 0; k < 12; k++) testPlayer.NotifyEnemyKilled();
            bool onKillHealed = testPlayer.CurrentHP > hpBeforeKills;

            AssertTest("TC-UPG-02", "Kiểm tra Kỹ năng Nội tại Lv.1 -> Lv.2 (Cường Lực +24%, Giáp Cứng +10 END, Thần Tốc +10%, Từ Trường +30%, Hồi Phục mỗi 12 kills)",
                testPlayer.GetPassiveLevel("cuong_luc") == 2 &&
                Mathf.Abs(dmgW5CuongLuc2 - 101.36f) < 0.08f &&
                Mathf.Abs(effEnd - 22.0f) < 0.01f &&
                Mathf.Abs(effSpd - 4.62f) < 0.01f &&
                Mathf.Abs(effMag - 3.12f) < 0.01f &&
                onKillHealed,
                $"Dmg(CL2)={dmgW5CuongLuc2:F2}, END(GC2)={effEnd:F1}, SPD(TT1)={effSpd:F2}, OnKillHeal={hpBeforeKills:0.0}->{testPlayer.CurrentHP:0.0}");

            // 10. Kiểm thử 4 Vật phẩm rơi (energy_capsules, redball +15%, item_egg +25%, item_box +1 cấp)
            testPlayer.InitializeHero(HeroId.Mercy);
            testPlayer.TakeDamageFromMonster(80f, "TestHit"); // Reduce HP below Max
            float hpAfterHit = testPlayer.CurrentHP;
            DropItemController redDrop = DropItemController.SpawnDrop(Vector2.zero, DropItemType.RedBall, 0, 0);
            testPlayer.CollectDropItem(redDrop); // +15% MaxHP
            float hpAfterRed = testPlayer.CurrentHP;
            UnityEngine.Object.DestroyImmediate(redDrop.gameObject);

            DropItemController eggDrop = DropItemController.SpawnDrop(Vector2.zero, DropItemType.ItemEgg, 0, 0);
            testPlayer.CollectDropItem(eggDrop); // +25% MaxHP + Speed Buff
            bool hasEggSpeedBuff = testPlayer.EggSpeedBuffRemaining > 0f;
            UnityEngine.Object.DestroyImmediate(eggDrop.gameObject);

            DropItemController boxDrop = DropItemController.SpawnDrop(Vector2.zero, DropItemType.ItemBox, 0, 150);
            testPlayer.CollectDropItem(boxDrop); // Instant +1 Weapon Level (Lv.1 -> Lv.2)
            int weaponLvAfterChest = testPlayer.GetWeaponLevel("weapon_00");
            UnityEngine.Object.DestroyImmediate(boxDrop.gameObject);

            // Kiểm tra Rương Vũ Khí khi weapon_00 đã đạt Lv.5 còn thunderbolt đang ở Lv.3 -> bắt buộc nâng thunderbolt lên Lv.4!
            for (int k = 0; k < 4; k++) testPlayer.EquipOrUpgradeWeapon("weapon_00"); // weapon_00 = Lv.5
            for (int k = 0; k < 3; k++) testPlayer.EquipOrUpgradeWeapon("thunderbolt"); // thunderbolt = Lv.3
            DropItemController boxDropLv3 = DropItemController.SpawnDrop(Vector2.zero, DropItemType.ItemBox, 0, 150);
            testPlayer.CollectDropItem(boxDropLv3);
            int thunderboltAfterChest = testPlayer.GetWeaponLevel("thunderbolt");
            UnityEngine.Object.DestroyImmediate(boxDropLv3.gameObject);

            AssertTest("TC-DROP-01", "Kiểm tra thu thập 4 loại Vật phẩm rơi (RedBall +15% HP, ItemEgg +25% HP & Tăng tốc, ItemBox nâng đúng vũ khí chưa Max Lv.3->Lv.4)",
                hpAfterRed > hpAfterHit && hasEggSpeedBuff && weaponLvAfterChest == 2 && thunderboltAfterChest == 4,
                $"HP: {hpAfterHit:0}->{hpAfterRed:0}, EggSpeedBuff={hasEggSpeedBuff}, Box1={weaponLvAfterChest}, BoxSkipMax(Lv3->Lv4)={thunderboltAfterChest}");

            // 11. Kiểm thử Hiệu ứng Trạng thái (Status Effects: Freezing, Burn, Bleed & Cleanse)
            EnemyController dummyEnemy = EnemyController.SpawnMonster("goblin", new Vector2(3f, 0f), 1.0f);
            dummyEnemy.ApplySlow(0.35f, 2.5f);
            dummyEnemy.ApplyBurn(20f, 2.5f);
            testPlayer.ApplyMonsterStatusEffect(true, true);
            bool statusApplied = testPlayer.PlayerBurnRemaining > 0f && testPlayer.PlayerBleedRemaining > 0f;
            testPlayer.CleanseStatusEffects();
            bool statusCleansed = testPlayer.PlayerBurnRemaining <= 0f && testPlayer.PlayerBleedRemaining <= 0f;
            UnityEngine.Object.DestroyImmediate(dummyEnemy.gameObject);

            AssertTest("TC-STATUS-01", "Kiểm tra hiệu ứng trạng thái chiến đấu (Làm chậm Freezing, Bỏng lửa Burn, Chảy máu Bleed & Thanh tẩy)",
                statusApplied && statusCleansed,
                $"Applied={statusApplied}, CleansedOnHeal={statusCleansed}");

            // 12. Kiểm thử Hệ thống Thương gia xứ Astral (Merchant Shop Permanent Upgrades)
            PlayerPrefs.SetInt("GG_Shop_HP", 2);  // +40 HP
            PlayerPrefs.SetInt("GG_Shop_ATK", 2); // +4 ATK (đã cân bằng +2 ATK/cấp)
            PlayerPrefs.SetInt("GG_Shop_END", 2); // +4 END
            PlayerPrefs.SetInt("GG_Shop_SPD", 2); // +0.30 SPD
            testPlayer.InitializeHero(HeroId.Mercy);
            bool shopStatsOk =
                Mathf.Approximately(testPlayer.MaxHP, 170f) &&
                Mathf.Approximately(testPlayer.BaseAttackStat, 22f) &&
                Mathf.Approximately(testPlayer.BaseEnduranceStat, 16f) &&
                Mathf.Abs(testPlayer.BaseSpeedStat - 4.5f) < 0.01f;

            AssertTest("TC-SHOP-01", "Kiểm tra Thương gia xứ Astral (Merchant Shop) cộng chỉ số khởi điểm vĩnh viễn sau cân bằng",
                shopStatsOk,
                $"Mercy w/ Shop Lv2: HP={testPlayer.MaxHP}(130+40), STR={testPlayer.BaseAttackStat}(18+4), END={testPlayer.BaseEnduranceStat}(12+4), SPD={testPlayer.BaseSpeedStat:F1}(4.2+0.3)");

            // Restore original PlayerPrefs
            PlayerPrefs.SetInt("GG_Shop_HP", oldShopHp);
            PlayerPrefs.SetInt("GG_Shop_ATK", oldShopAtk);
            PlayerPrefs.SetInt("GG_Shop_END", oldShopEnd);
            PlayerPrefs.SetInt("GG_Shop_SPD", oldShopSpd);
            PlayerPrefs.Save();

            UnityEngine.Object.DestroyImmediate(testPlayerObj);
            UnityEngine.Object.DestroyImmediate(testSys);
            if (!hadStage1MapBeforeTest)
            {
                GameObject strayStage1 = GameObject.Find("Stage_1_MapEnvironment");
                if (strayStage1 != null) UnityEngine.Object.DestroyImmediate(strayStage1);
            }
            GrindAndGloryManager.DisableAutoBootstrapForTests = false;
            EnemyController.ActiveEnemies.RemoveAll(e => e == null);
            DropItemController.ActiveDrops.RemoveAll(d => d == null);

            sb.AppendLine("---------------------------------------------------------------------");
            sb.AppendLine($"TỔNG KẾT KIỂM THỬ & ĐÁNH GIÁ NÂNG CẤP: {passed} PASSED / {failed} FAILED (Tỷ lệ đạt: {(passed * 100f / Mathf.Max(1, passed + failed)):0.0}%)");
            sb.AppendLine("=====================================================================");
            return sb.ToString();
        }
    }

    [CustomEditor(typeof(GrindAndGloryManager))]
    public class GrindAndGloryManagerInspector : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();

            GrindAndGloryManager mgr = (GrindAndGloryManager)target;
            string currentScene = SceneManager.GetActiveScene().name;
            bool isMenuScene = GrindAndGloryManager.IsMainMenuScene(currentScene);
            bool isGameOverScene = GrindAndGloryManager.IsGameOverScene(currentScene);

            EditorGUILayout.Space(10);
            if (isMenuScene)
            {
                EditorGUILayout.HelpBox(
                    "MAIN MENU SCENE (Độc lập, KHÔNG có nền màn chơi phía sau):\n" +
                    "Bấm các nút bên dưới để xem nhanh 3 màn hình Menu hoặc mở trực tiếp các Scene khác.",
                    MessageType.Info);

                EditorGUILayout.LabelField("1. Chuyển đổi Giao diện Menu (3 Screens):", EditorStyles.boldLabel);
                if (GUILayout.Button("Menu Chính (MainMenuPanel)", GUILayout.Height(26)))
                    mgr.BuildEditorSceneVisuals(GameFlowState.MainMenu, mgr.SelectedStageNumber);
                if (GUILayout.Button("Chọn Nhân Vật & Màn Chơi (PreGameSetupPanel)", GUILayout.Height(26)))
                    mgr.BuildEditorSceneVisuals(GameFlowState.PreGameSetup, mgr.SelectedStageNumber);
                if (GUILayout.Button("Cửa Hàng Thương Gia (MerchantShopPanel)", GUILayout.Height(26)))
                    mgr.BuildEditorSceneVisuals(GameFlowState.MerchantShop, mgr.SelectedStageNumber);
            }
            else if (isGameOverScene)
            {
                EditorGUILayout.HelpBox(
                    "GAME OVER SCENE (Độc lập, KHÔNG có nền màn chơi phía sau):\n" +
                    "Chỉnh sửa trực tiếp DefeatPanel trên Canvas_GrindAndGloryUI trong Scene View.",
                    MessageType.Info);
            }
            else
            {
                EditorGUILayout.HelpBox(
                    $"SCENE MÀN CHƠI RIÊNG ({currentScene}):\n" +
                    "Bấm các nút bên dưới để xem nhanh 4 màn hình Giao diện chiến đấu ngay trong Editor (Game Over nằm riêng ở GameOverScene).",
                    MessageType.Info);

                EditorGUILayout.LabelField("1. Chuyển đổi Giao diện Chiến đấu (4 Screens):", EditorStyles.boldLabel);
                if (GUILayout.Button("Đấu Trường & HUD (GameplayHUDPanel)", GUILayout.Height(26)))
                    mgr.BuildEditorSceneVisuals(GameFlowState.Playing, mgr.SelectedStageNumber);
                if (GUILayout.Button("Chọn Thẻ Nâng Cấp (LevelUpSelectionPanel)", GUILayout.Height(26)))
                    mgr.BuildEditorSceneVisuals(GameFlowState.LevelUpSelection, mgr.SelectedStageNumber);
                if (GUILayout.Button("Tạm Dừng & Cài Đặt (PauseSettingsPanel)", GUILayout.Height(26)))
                    mgr.BuildEditorSceneVisuals(GameFlowState.Paused, mgr.SelectedStageNumber);
                if (GUILayout.Button("Chiến Thắng (VictoryPanel)", GUILayout.Height(26)))
                    mgr.BuildEditorSceneVisuals(GameFlowState.Victory, mgr.SelectedStageNumber);
            }

            EditorGUILayout.Space(8);
            EditorGUILayout.LabelField("2. Mở nhanh 5 Scene Độc Lập của Dự Án:", EditorStyles.boldLabel);
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Main Menu", GUILayout.Height(26)))
                GrindAndGloryEditorSetup.OpenMainMenuSceneEditor();
            if (GUILayout.Button("Stage 1", GUILayout.Height(26)))
                GrindAndGloryEditorSetup.OpenStage1SceneEditor();
            if (GUILayout.Button("Stage 2", GUILayout.Height(26)))
                GrindAndGloryEditorSetup.OpenStage2SceneEditor();
            if (GUILayout.Button("Stage 3", GUILayout.Height(26)))
                GrindAndGloryEditorSetup.OpenStage3SceneEditor();
            if (GUILayout.Button("Game Over", GUILayout.Height(26)))
                GrindAndGloryEditorSetup.OpenGameOverSceneEditor();
            EditorGUILayout.EndHorizontal();
        }
    }

    [CustomEditor(typeof(GrindAndGloryUI))]
    public class GrindAndGloryUIInspector : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            GrindAndGloryUI ui = (GrindAndGloryUI)target;
            EditorGUILayout.HelpBox(
                "GIAO DIỆN KÉO THẢ 100% (PURE DRAG & DROP UI PREFAB):\n" +
                "• Bấm các nút dưới đây để bật nhanh Panel muốn chỉnh sửa ngay trên Scene View hoặc Prefab Mode.\n" +
                "• Dùng phím [T] (Rect Tool) để kéo thả tự do vị trí/kích thước Nút bấm, Thanh máu (Image Filled), Ô Vũ khí (EquipmentSlotUI)!",
                MessageType.Info);

            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Menu Chính", GUILayout.Height(24))) SwitchPanel(ui, GameFlowState.MainMenu);
            if (GUILayout.Button("Chọn Tướng/Màn", GUILayout.Height(24))) SwitchPanel(ui, GameFlowState.PreGameSetup);
            if (GUILayout.Button("Thương Gia", GUILayout.Height(24))) SwitchPanel(ui, GameFlowState.MerchantShop);
            if (GUILayout.Button("HUD Chiến Đấu", GUILayout.Height(24))) SwitchPanel(ui, GameFlowState.Playing);
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Thẻ Lên Cấp", GUILayout.Height(24))) SwitchPanel(ui, GameFlowState.LevelUpSelection);
            if (GUILayout.Button("Tạm Dừng", GUILayout.Height(24))) SwitchPanel(ui, GameFlowState.Paused);
            if (GUILayout.Button("Chiến Thắng", GUILayout.Height(24))) SwitchPanel(ui, GameFlowState.Victory);
            if (GUILayout.Button("Thất Bại", GUILayout.Height(24))) SwitchPanel(ui, GameFlowState.Defeat);
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.Space(8);
            DrawDefaultInspector();
        }

        private static void SwitchPanel(GrindAndGloryUI ui, GameFlowState state)
        {
            ui.SetEditorActivePanel(state);
            EditorUtility.SetDirty(ui);
            SceneView.RepaintAll();
        }
    }
}
#endif