#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Tilemaps;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.UI;
#endif

namespace GrindAndGlory.Editor
{
    public static class GrindAndGloryDragDropBuilder
    {
        [MenuItem("Grind and Glory/0. Chuyển Đổi Toàn Bộ Sang Kéo Thả (Data SO + Prefabs + Tilemap + UI)", priority = 1)]
        public static void BuildAllMenu()
        {
            string summary = BuildAllDragAndDropAssetsAndScenes();
            Debug.Log(summary);
        }

        public static string BuildAllDragAndDropAssetsAndScenes()
        {
            EnsureFolders();

            // 1. Chuẩn hóa PPU & Pivot cho Sprite Gạch nền, Vật cản và Frame đứng yên của Tướng/Quái
            ConfigureMapAndEntitySprites();

            // 2. Tạo toàn bộ ScriptableObject Data (Assets/Data/ & Assets/Resources/Database/MasterGameDatabase.asset)
            GameDatabaseAsset masterDb = CreateAllScriptableObjects(
                out Dictionary<HeroId, HeroDataAsset> heroAssets,
                out Dictionary<string, MonsterDataAsset> monsterAssets,
                out Dictionary<int, StageDataAsset> stageAssets);

            // 3. Tạo 6 Tile Assets & Bảng cọ vẽ Tile Palette (Assets/Tilemaps/Tiles/ & Assets/Palettes/)
            Dictionary<string, Tile> terrainTiles = CreateTerrainTilesAndPalette();

            // 4. Tạo các Prefab Chướng ngại vật, Vật phẩm rơi, Nhân vật, Quái vật & Boss
            Dictionary<string, GameObject> propPrefabs = CreateObstaclePropPrefabs();
            CreateDropItemPrefabs(masterDb);
            Dictionary<HeroId, GameObject> heroPrefabs = CreateHeroPrefabs(heroAssets);
            Dictionary<string, GameObject> monsterPrefabs = CreateMonsterAndBossPrefabs(monsterAssets);

            // 5. Tạo 3 Bản đồ Màn chơi dưới dạng Prefab chứa Grid + Tilemap_Ground + Tilemap_Path + 20 SceneObstacle Kéo Thả
            GameObject[] stageMapPrefabs = CreateThreeStageMapPrefabs(stageAssets, terrainTiles, propPrefabs);

            // 6. Tạo Prefab Giao diện Canvas chuẩn (Assets/Prefabs/UI/Canvas_GrindAndGloryUI.prefab)
            GameObject uiCanvasPrefab = CreateMasterUICanvasPrefab(masterDb);

            // 7. Lưu lại MasterGameDatabase & tất cả Asset trên ổ đĩa
            EditorUtility.SetDirty(masterDb);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            GameDatabase.SyncFromDatabaseAsset(masterDb);

            // 8. Dựng các Scene kéo thả hoàn chỉnh (MainMenuScene, GameplayScene, SampleScene, GrindAndGlory)
            BuildEditableScenes(masterDb, stageMapPrefabs, heroPrefabs);

            return $"[Grind and Glory Drag & Drop] Đã khởi tạo thành công:\n" +
                   $"- 31 ScriptableObject tại Assets/Data/ & MasterGameDatabase.asset\n" +
                   $"- 6 Tile Assets & 1 Tile Palette tại Assets/Palettes/GrindAndGlory_TerrainPalette.prefab\n" +
                   $"- {heroPrefabs.Count} Hero Prefabs, {monsterPrefabs.Count} Monster/Boss Prefabs, 4 Drop Prefabs, {propPrefabs.Count} Obstacle Prefabs\n" +
                   $"- 3 Stage Map Prefabs (Grid + Tilemap + Vật cản kéo thả) & 1 UI Canvas Prefab\n" +
                   $"- Đã lưu 5 Scene độc lập: MainMenuScene, Stage1_ForestScene, Stage2_CastleScene, Stage3_HellGateScene & GameOverScene!";
        }

        private static void EnsureFolders()
        {
            string[] dirs =
            {
                "Assets/Data",
                "Assets/Data/Heroes",
                "Assets/Data/Weapons",
                "Assets/Data/Passives",
                "Assets/Data/Monsters",
                "Assets/Data/Stages",
                "Assets/Resources/Database",
                "Assets/Tilemaps",
                "Assets/Tilemaps/Tiles",
                "Assets/Palettes",
                "Assets/Prefabs",
                "Assets/Prefabs/Heroes",
                "Assets/Prefabs/Monsters",
                "Assets/Prefabs/Drops",
                "Assets/Prefabs/Obstacles",
                "Assets/Prefabs/Maps",
                "Assets/Prefabs/UI",
                "Assets/Scenes"
            };
            foreach (string d in dirs)
            {
                string full = Path.Combine(Application.dataPath, "..", d);
                Directory.CreateDirectory(full);
            }
            AssetDatabase.Refresh();
        }

        private static void ConfigureMapAndEntitySprites()
        {
            // Ground & Path tiles: 128x128 @ 64 PPU => 2x2 units exact
            string[] groundPaths =
            {
                "Assets/Resources/Maps/ground_stage_1.png",
                "Assets/Resources/Maps/ground_stage_1_path.png",
                "Assets/Resources/Maps/ground_stage_2.png",
                "Assets/Resources/Maps/ground_stage_2_path.png",
                "Assets/Resources/Maps/ground_stage_3.png",
                "Assets/Resources/Maps/ground_stage_3_path.png"
            };
            foreach (string gp in groundPaths)
            {
                SetSpriteImporterSettings(gp, 64f, new Vector2(0.5f, 0.5f), FilterMode.Point);
            }

            // All map props / obstacles: PPU 64, bottom pivot (0.5, 0.2)
            HashSet<string> allPropPaths = new HashSet<string>();
            for (int s = 1; s <= 3; s++)
            {
                foreach (string p in MapEnvironmentBuilder.GetStagePropSprites(s, true)) allPropPaths.Add($"Assets/Resources/{p}.png");
                foreach (string p in MapEnvironmentBuilder.GetStagePropSprites(s, false)) allPropPaths.Add($"Assets/Resources/{p}.png");
            }
            foreach (string pp in allPropPaths)
            {
                SetSpriteImporterSettings(pp, 64f, new Vector2(0.5f, 0.2f), FilterMode.Point);
            }
            SetSpriteImporterSettings("Assets/Resources/Sprites/obstacle_shadow.png", 32f, new Vector2(0.5f, 0.5f), FilterMode.Bilinear);

            // Hero idle_00 frames (2x HD => 58 * 2 = 116 PPU, pivot 0.5, 0.18)
            foreach (var h in GameDatabase.Heroes)
            {
                string animPath = FindFirstEntityFrameAssetPath(h.AssetFolder);
                if (!string.IsNullOrEmpty(animPath))
                {
                    SetSpriteImporterSettings(animPath, 58f * 2f, new Vector2(0.5f, 0.18f), FilterMode.Trilinear);
                }
            }

            // Monster & Boss idle_00 frames
            foreach (var kv in GameDatabase.Monsters)
            {
                var m = kv.Value;
                float basePpu = m.Category == MonsterCategory.FinalBoss ? 48f : (m.Category == MonsterCategory.MiniBoss ? 56f : 64f);
                string animPath = FindFirstEntityFrameAssetPath(m.PrimaryAnimFolder);
                if (!string.IsNullOrEmpty(animPath))
                {
                    SetSpriteImporterSettings(animPath, basePpu * 2f, new Vector2(0.5f, 0.18f), FilterMode.Trilinear);
                }
            }

            // Drop item sprites & UI white pixel (8x8 @ 8 PPU = đúng 1.0 x 1.0 world unit cho thanh máu Quái & Hero!)
            SetSpriteImporterSettings("Assets/Resources/Sprites/ui_white.png", 8f, new Vector2(0.5f, 0.5f), FilterMode.Point);
            SetSpriteImporterSettings("Assets/Resources/Sprites/item_energy_capsules.png", 96f, new Vector2(0.5f, 0.5f), FilterMode.Trilinear);
            SetSpriteImporterSettings("Assets/Resources/Sprites/item_redball.png", 32f, new Vector2(0.5f, 0.5f), FilterMode.Trilinear);
            SetSpriteImporterSettings("Assets/Resources/Sprites/item_egg.png", 84f, new Vector2(0.5f, 0.5f), FilterMode.Trilinear);
            SetSpriteImporterSettings("Assets/Resources/Sprites/item_box.png", 72f, new Vector2(0.5f, 0.5f), FilterMode.Trilinear);
        }

        private static string FindFirstEntityFrameAssetPath(string folder)
        {
            string[] candidates =
            {
                $"Assets/Resources/Animations/{folder}/idle_00.png",
                $"Assets/Resources/Animations/{folder}/run_00.png",
                $"Assets/Resources/Animations/{folder}/attack_00.png"
            };
            foreach (string c in candidates)
            {
                if (File.Exists(Path.Combine(Application.dataPath, "..", c))) return c;
            }
            return null;
        }

        private static void SetSpriteImporterSettings(string assetPath, float ppu, Vector2 pivot, FilterMode filter)
        {
            if (!File.Exists(Path.Combine(Application.dataPath, "..", assetPath))) return;
            TextureImporter ti = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (ti == null) return;

            bool changed = false;
            if (ti.textureType != TextureImporterType.Sprite) { ti.textureType = TextureImporterType.Sprite; changed = true; }
            if (ti.spriteImportMode != SpriteImportMode.Single) { ti.spriteImportMode = SpriteImportMode.Single; changed = true; }
            if (!Mathf.Approximately(ti.spritePixelsPerUnit, ppu)) { ti.spritePixelsPerUnit = ppu; changed = true; }
            if (ti.filterMode != filter) { ti.filterMode = filter; changed = true; }

            TextureImporterSettings settings = new TextureImporterSettings();
            ti.ReadTextureSettings(settings);
            bool pivotCustom = (pivot - new Vector2(0.5f, 0.5f)).sqrMagnitude > 0.0001f;
            int targetAlign = pivotCustom ? (int)SpriteAlignment.Custom : (int)SpriteAlignment.Center;
            if (settings.spriteAlignment != targetAlign || (settings.spritePivot - pivot).sqrMagnitude > 0.0001f)
            {
                settings.spriteAlignment = targetAlign;
                settings.spritePivot = pivot;
                ti.SetTextureSettings(settings);
                changed = true;
            }

            if (changed)
            {
                ti.SaveAndReimport();
            }
        }

        private static T CreateOrUpdateSO<T>(string assetPath) where T : ScriptableObject
        {
            T existing = AssetDatabase.LoadAssetAtPath<T>(assetPath);
            if (existing != null) return existing;
            T created = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(created, assetPath);
            return created;
        }

        private static GameDatabaseAsset CreateAllScriptableObjects(
            out Dictionary<HeroId, HeroDataAsset> heroMap,
            out Dictionary<string, MonsterDataAsset> monsterMap,
            out Dictionary<int, StageDataAsset> stageMap)
        {
            heroMap = new Dictionary<HeroId, HeroDataAsset>();
            monsterMap = new Dictionary<string, MonsterDataAsset>();
            stageMap = new Dictionary<int, StageDataAsset>();

            GameDatabaseAsset master = CreateOrUpdateSO<GameDatabaseAsset>("Assets/Resources/Database/MasterGameDatabase.asset");
            master.Heroes.Clear();
            master.Weapons.Clear();
            master.PassiveSkills.Clear();
            master.Monsters.Clear();
            master.Stages.Clear();

            // 1. Heroes
            foreach (var h in GameDatabase.Heroes)
            {
                string path = $"Assets/Data/Heroes/Hero_{h.CodeName}.asset";
                HeroDataAsset asset = CreateOrUpdateSO<HeroDataAsset>(path);
                JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(h), asset.Data);
                asset.PortraitSpriteAsset = AssetDatabase.LoadAssetAtPath<Sprite>($"Assets/Resources/{h.PortraitSprite}.png");
                EditorUtility.SetDirty(asset);
                master.Heroes.Add(asset);
                heroMap[h.Id] = asset;
            }

            // 2. Weapons
            foreach (var kv in GameDatabase.Weapons)
            {
                var w = kv.Value;
                string path = $"Assets/Data/Weapons/Weapon_{w.Id}.asset";
                WeaponDataAsset asset = CreateOrUpdateSO<WeaponDataAsset>(path);
                JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(w), asset.Data);
                asset.IconSpriteAsset = AssetDatabase.LoadAssetAtPath<Sprite>($"Assets/Resources/{w.IconSprite}.png");
                EditorUtility.SetDirty(asset);
                master.Weapons.Add(asset);
            }

            // 3. Passives
            foreach (var kv in GameDatabase.PassiveSkills)
            {
                var p = kv.Value;
                string path = $"Assets/Data/Passives/Passive_{p.Id}.asset";
                PassiveSkillDataAsset asset = CreateOrUpdateSO<PassiveSkillDataAsset>(path);
                JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(p), asset.Data);
                asset.IconSpriteAsset = AssetDatabase.LoadAssetAtPath<Sprite>($"Assets/Resources/{p.IconSprite}.png");
                EditorUtility.SetDirty(asset);
                master.PassiveSkills.Add(asset);
            }

            // 4. Monsters & Bosses
            foreach (var kv in GameDatabase.Monsters)
            {
                var m = kv.Value;
                string prefix = m.Category == MonsterCategory.Regular ? "Mob" : "Boss";
                string cleanId = m.Id.StartsWith("boss_") ? m.Id.Substring(5) : m.Id;
                string path = $"Assets/Data/Monsters/{prefix}_{cleanId}.asset";
                MonsterDataAsset asset = CreateOrUpdateSO<MonsterDataAsset>(path);
                JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(m), asset.Data);
                asset.PortraitSpriteAsset = AssetDatabase.LoadAssetAtPath<Sprite>($"Assets/Resources/{m.PortraitSprite}.png");
                EditorUtility.SetDirty(asset);
                master.Monsters.Add(asset);
                monsterMap[m.Id] = asset;
            }

            // 5. Stages
            string[] stageSlug = { "", "Forest", "Castle", "HellGate" };
            float[] initSpawns = { 0f, 1.35f, 1.25f, 1.15f };
            float[] minSpawns = { 0f, 0.58f, 0.52f, 0.48f };
            int[] baseMaxs = { 0, 12, 14, 15 };
            int[] peakMaxs = { 0, 31, 36, 41 };
            foreach (var s in GameDatabase.Stages)
            {
                if (s.InitialSpawnInterval <= 0.05f) s.InitialSpawnInterval = initSpawns[Mathf.Clamp(s.StageNumber, 1, 3)];
                if (s.MinSpawnInterval <= 0.05f) s.MinSpawnInterval = minSpawns[Mathf.Clamp(s.StageNumber, 1, 3)];
                if (s.BaseMaxRegularEnemies <= 0) s.BaseMaxRegularEnemies = baseMaxs[Mathf.Clamp(s.StageNumber, 1, 3)];
                if (s.PeakMaxRegularEnemies <= 0) s.PeakMaxRegularEnemies = peakMaxs[Mathf.Clamp(s.StageNumber, 1, 3)];
                if (s.SpawnRampDurationSeconds <= 10f) s.SpawnRampDurationSeconds = 180f;

                string path = $"Assets/Data/Stages/Stage_{s.StageNumber}_{stageSlug[s.StageNumber]}.asset";
                StageDataAsset asset = CreateOrUpdateSO<StageDataAsset>(path);
                JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(s), asset.Data);
                asset.PreviewSpriteAsset = AssetDatabase.LoadAssetAtPath<Sprite>($"Assets/Resources/{s.PreviewSprite}.png");
                asset.BgmClip = AssetDatabase.LoadAssetAtPath<AudioClip>($"Assets/Resources/{s.BgmTrack}.wav");
                EditorUtility.SetDirty(asset);
                master.Stages.Add(asset);
                stageMap[s.StageNumber] = asset;
            }

            EditorUtility.SetDirty(master);
            AssetDatabase.SaveAssets();
            return master;
        }

        private static Dictionary<string, Tile> CreateTerrainTilesAndPalette()
        {
            Dictionary<string, Tile> tiles = new Dictionary<string, Tile>();

            foreach (var stg in GameDatabase.Stages)
            {
                string gKey = $"S{stg.StageNumber}_Ground";
                string pKey = $"S{stg.StageNumber}_Path";

                Tile gTile = CreateOrUpdateSO<Tile>($"Assets/Tilemaps/Tiles/Tile_Stage{stg.StageNumber}_Ground.asset");
                gTile.sprite = AssetDatabase.LoadAssetAtPath<Sprite>($"Assets/Resources/{stg.GroundSprite}.png");
                gTile.color = stg.AmbientTint;
                gTile.colliderType = Tile.ColliderType.None;
                EditorUtility.SetDirty(gTile);
                tiles[gKey] = gTile;

                Tile pTile = CreateOrUpdateSO<Tile>($"Assets/Tilemaps/Tiles/Tile_Stage{stg.StageNumber}_Path.asset");
                pTile.sprite = AssetDatabase.LoadAssetAtPath<Sprite>($"Assets/Resources/{stg.PathSprite}.png");
                pTile.color = stg.AmbientTint;
                pTile.colliderType = Tile.ColliderType.None;
                EditorUtility.SetDirty(pTile);
                tiles[pKey] = pTile;
            }

            // Create Tile Palette using official GridPaletteUtility.CreateNewPalette
            string palettePath = "Assets/Palettes/GrindAndGlory_TerrainPalette.prefab";
            string savedPalettePath = null;
            if (AssetDatabase.LoadAssetAtPath<GameObject>(palettePath) != null)
            {
                savedPalettePath = palettePath;
            }
            else
            {
                GameObject paletteGo = GridPaletteUtility.CreateNewPalette(
                    "Assets/Palettes",
                    "GrindAndGlory_TerrainPalette",
                    GridLayout.CellLayout.Rectangle,
                    GridPalette.CellSizing.Manual,
                    new Vector3(2f, 2f, 0f),
                    GridLayout.CellSwizzle.XYZ,
                    TransparencySortMode.Default,
                    new Vector3(0f, 0f, 1f));
                if (paletteGo != null) savedPalettePath = AssetDatabase.GetAssetPath(paletteGo);
            }

            if (!string.IsNullOrEmpty(savedPalettePath))
            {
                GameObject contents = PrefabUtility.LoadPrefabContents(savedPalettePath);
                Tilemap palTm = contents.GetComponentInChildren<Tilemap>();
                if (palTm != null)
                {
                    for (int s = 1; s <= 3; s++)
                    {
                        palTm.SetTile(new Vector3Int((s - 1) * 2, 0, 0), tiles[$"S{s}_Ground"]);
                        palTm.SetTile(new Vector3Int((s - 1) * 2 + 1, 0, 0), tiles[$"S{s}_Path"]);
                    }
                }
                PrefabUtility.SaveAsPrefabAsset(contents, savedPalettePath);
                PrefabUtility.UnloadPrefabContents(contents);
            }

            AssetDatabase.SaveAssets();
            return tiles;
        }

        private static Dictionary<string, GameObject> CreateObstaclePropPrefabs()
        {
            Dictionary<string, GameObject> dict = new Dictionary<string, GameObject>();
            HashSet<string> allPropPaths = new HashSet<string>();
            for (int s = 1; s <= 3; s++)
            {
                foreach (string p in MapEnvironmentBuilder.GetStagePropSprites(s, true)) allPropPaths.Add(p);
                foreach (string p in MapEnvironmentBuilder.GetStagePropSprites(s, false)) allPropPaths.Add(p);
            }

            Sprite shadowSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/Sprites/obstacle_shadow.png");
            foreach (string resPath in allPropPaths)
            {
                string shortName = Path.GetFileNameWithoutExtension(resPath);
                string prefabPath = $"Assets/Prefabs/Obstacles/Prop_{shortName}.prefab";

                GameObject go = new GameObject($"Prop_{shortName}");
                Sprite sp = AssetDatabase.LoadAssetAtPath<Sprite>($"Assets/Resources/{resPath}.png");
                SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = sp;
                sr.sortingOrder = 500;

                if (sp != null)
                {
                    if (sp.rect.height > 180f)
                    {
                        go.transform.localScale = Vector3.one * 0.75f;
                    }
                    else if (sp.rect.height <= 150f && sp.rect.width <= 80f)
                    {
                        go.transform.localScale = Vector3.one * 1.25f;
                    }
                }

                GameObject shadowObj = new GameObject("ObstacleShadow");
                shadowObj.transform.SetParent(go.transform, false);
                shadowObj.transform.localPosition = new Vector3(0f, -0.03f, 0f);
                SpriteRenderer shadowSr = shadowObj.AddComponent<SpriteRenderer>();
                shadowSr.sprite = shadowSprite;
                shadowSr.color = Color.white;
                shadowSr.sortingOrder = 498;

                CircleCollider2D col = go.AddComponent<CircleCollider2D>();
                col.radius = 0.72f;

                SceneObstacle so = go.AddComponent<SceneObstacle>();
                so.SetShadowRenderer(shadowSr);
                so.IsBoundaryWall = false;
                so.CollisionRadius = 0.72f;
                so.SyncVisualAndCollider();

                GameObject saved = PrefabUtility.SaveAsPrefabAsset(go, prefabPath);
                UnityEngine.Object.DestroyImmediate(go);
                dict[resPath] = saved;
            }
            return dict;
        }

        private static void CreateDropItemPrefabs(GameDatabaseAsset masterDb)
        {
            masterDb.EnergyCapsulePrefab = BuildSingleDropPrefab("Drop_EnergyCapsule", DropItemType.EnergyCapsule, "Sprites/item_energy_capsules", 0.72f, 2, 10, "energy_capsules", 96f);
            masterDb.RedBallPrefab = BuildSingleDropPrefab("Drop_RedBall", DropItemType.RedBall, "Sprites/item_redball", 0.90f, 0, 0, "", 32f);
            masterDb.ItemEggPrefab = BuildSingleDropPrefab("Drop_ItemEgg", DropItemType.ItemEgg, "Sprites/item_egg", 0.85f, 0, 0, "", 84f);
            masterDb.ItemBoxPrefab = BuildSingleDropPrefab("Drop_ItemBox", DropItemType.ItemBox, "Sprites/item_box", 1.05f, 0, 150, "item_box", 72f);
        }

        private static GameObject BuildSingleDropPrefab(string name, DropItemType type, string spriteRes, float scale, int exp, int gold, string animFolder, float ppu)
        {
            GameObject go = new GameObject(name);
            go.transform.localScale = Vector3.one * scale;
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>($"Assets/Resources/{spriteRes}.png");
            sr.sortingOrder = 495;

            CircleCollider2D trigger = go.AddComponent<CircleCollider2D>();
            trigger.isTrigger = true;
            trigger.radius = 0.45f;

            DropItemController ctrl = go.AddComponent<DropItemController>();
            ctrl.ItemType = type;
            ctrl.ExpValue = exp;
            ctrl.GoldValue = gold;

            if (!string.IsNullOrEmpty(animFolder))
            {
                SpriteAnimator anim = go.AddComponent<SpriteAnimator>();
                anim.EntityFolder = animFolder;
                anim.PixelsPerUnit = ppu;
                anim.FramesPerSecond = 8f;
                anim.CenterPivot = true;
            }

            string path = $"Assets/Prefabs/Drops/{name}.prefab";
            GameObject saved = PrefabUtility.SaveAsPrefabAsset(go, path);
            UnityEngine.Object.DestroyImmediate(go);
            return saved;
        }

        private static Dictionary<HeroId, GameObject> CreateHeroPrefabs(Dictionary<HeroId, HeroDataAsset> heroAssets)
        {
            Dictionary<HeroId, GameObject> result = new Dictionary<HeroId, GameObject>();
            Sprite whiteSp = ResourceCache.GetEditorPersistentSprite("Sprites/ui_white");

            foreach (var h in GameDatabase.Heroes)
            {
                HeroDataAsset dataAsset = heroAssets[h.Id];
                GameObject go = new GameObject($"Hero_{h.CodeName}");

                SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
                string framePath = FindFirstEntityFrameAssetPath(h.AssetFolder);
                if (!string.IsNullOrEmpty(framePath))
                {
                    sr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(framePath);
                }
                sr.sortingOrder = 502;

                CircleCollider2D col = go.AddComponent<CircleCollider2D>();
                col.radius = 0.40f;

                SpriteAnimator anim = go.AddComponent<SpriteAnimator>();
                anim.EntityFolder = h.AssetFolder;
                anim.PixelsPerUnit = 58f;
                anim.FramesPerSecond = 10f;

                go.AddComponent<BattleReadability>();

                // Child 1: PlayerWorldHP
                GameObject hpRoot = new GameObject("PlayerWorldHP");
                hpRoot.transform.SetParent(go.transform, false);
                hpRoot.transform.localPosition = new Vector3(0f, -0.25f, 0f);

                GameObject bg = new GameObject("BG");
                bg.transform.SetParent(hpRoot.transform, false);
                bg.transform.localScale = new Vector3(1.1f, 0.13f, 1f);
                SpriteRenderer bgsr = bg.AddComponent<SpriteRenderer>();
                bgsr.sprite = whiteSp;
                bgsr.color = new Color(0.08f, 0.08f, 0.1f, 0.9f);
                bgsr.sortingOrder = 2500;

                GameObject fill = new GameObject("Fill");
                fill.transform.SetParent(hpRoot.transform, false);
                fill.transform.localScale = new Vector3(1.06f, 0.09f, 1f);
                SpriteRenderer fsr = fill.AddComponent<SpriteRenderer>();
                fsr.sprite = whiteSp;
                fsr.color = new Color(0.2f, 0.95f, 0.35f, 1f);
                fsr.sortingOrder = 2501;

                // Child 1b: Thanh hồi chiêu Dash mảnh dưới thanh máu
                GameObject dashRoot = new GameObject("DashBar");
                dashRoot.transform.SetParent(hpRoot.transform, false);
                dashRoot.transform.localPosition = new Vector3(0f, -0.105f, 0f);
                GameObject dbg = new GameObject("DashBG");
                dbg.transform.SetParent(dashRoot.transform, false);
                dbg.transform.localScale = new Vector3(1.1f, 0.065f, 1f);
                SpriteRenderer dbgsr = dbg.AddComponent<SpriteRenderer>();
                dbgsr.sprite = whiteSp;
                dbgsr.color = new Color(0.05f, 0.08f, 0.14f, 0.85f);
                dbgsr.sortingOrder = 2500;
                GameObject dfill = new GameObject("DashFill");
                dfill.transform.SetParent(dashRoot.transform, false);
                dfill.transform.localScale = new Vector3(1.06f, 0.042f, 1f);
                SpriteRenderer dfsr = dfill.AddComponent<SpriteRenderer>();
                dfsr.sprite = whiteSp;
                dfsr.color = new Color(0.25f, 0.92f, 1f, 1f);
                dfsr.sortingOrder = 2501;

                // Child 2: Preview Held Starting Weapon
                GameObject weaponMount = new GameObject("MountedWeaponsRoot");
                weaponMount.transform.SetParent(go.transform, false);
                GameObject pivotObj = new GameObject($"HeldWeapon_{h.StartingWeaponId}");
                pivotObj.transform.SetParent(weaponMount.transform, false);
                pivotObj.transform.localPosition = new Vector3(0.22f, 0.25f, 0f);
                GameObject innerW = new GameObject("Sprite");
                innerW.transform.SetParent(pivotObj.transform, false);
                innerW.transform.localPosition = new Vector3(0.10f, 0f, 0f);
                SpriteRenderer wsr = innerW.AddComponent<SpriteRenderer>();
                if (GameDatabase.Weapons.TryGetValue(h.StartingWeaponId, out WeaponDefinition wDef))
                {
                    wsr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>($"Assets/Resources/{wDef.IconSprite}.png");
                }
                wsr.sortingOrder = 508;

                PlayerController pc = go.AddComponent<PlayerController>();
                pc.SetInspectorHeroConfig(h.Id, dataAsset, sr, anim, fill.transform);

                string prefabPath = $"Assets/Prefabs/Heroes/Hero_{h.CodeName}.prefab";
                GameObject saved = PrefabUtility.SaveAsPrefabAsset(go, prefabPath);
                UnityEngine.Object.DestroyImmediate(go);

                dataAsset.HeroPrefab = saved;
                EditorUtility.SetDirty(dataAsset);
                result[h.Id] = saved;
            }

            return result;
        }

        private static Dictionary<string, GameObject> CreateMonsterAndBossPrefabs(Dictionary<string, MonsterDataAsset> monsterAssets)
        {
            Dictionary<string, GameObject> result = new Dictionary<string, GameObject>();
            Sprite whiteSp = ResourceCache.GetEditorPersistentSprite("Sprites/ui_white");

            foreach (var kv in GameDatabase.Monsters)
            {
                MonsterDefinition m = kv.Value;
                MonsterDataAsset dataAsset = monsterAssets[m.Id];
                bool isBoss = m.Category != MonsterCategory.Regular;
                string prefix = isBoss ? "Boss" : "Mob";
                string cleanId = m.Id.StartsWith("boss_") ? m.Id.Substring(5) : m.Id;
                string prefabName = $"{prefix}_{cleanId}";

                GameObject go = new GameObject(prefabName);
                SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
                string framePath = FindFirstEntityFrameAssetPath(m.PrimaryAnimFolder);
                if (!string.IsNullOrEmpty(framePath))
                {
                    sr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(framePath);
                }
                sr.sortingOrder = 500;

                CircleCollider2D col = go.AddComponent<CircleCollider2D>();
                col.radius = isBoss ? 0.55f : 0.35f;

                float ppu = m.Category == MonsterCategory.FinalBoss ? 48f : (m.Category == MonsterCategory.MiniBoss ? 56f : 64f);
                SpriteAnimator anim = go.AddComponent<SpriteAnimator>();
                anim.EntityFolder = m.PrimaryAnimFolder;
                anim.PixelsPerUnit = ppu;
                anim.FramesPerSecond = 9f;

                // World HP Bar
                GameObject hpRoot = new GameObject("HPBar");
                hpRoot.transform.SetParent(go.transform, false);
                float yOffset = isBoss ? -0.35f : -0.22f;
                float width = isBoss ? 1.8f : 0.85f;
                float height = isBoss ? 0.16f : 0.10f;
                hpRoot.transform.localPosition = new Vector3(0f, yOffset, 0f);

                GameObject bg = new GameObject("BG");
                bg.transform.SetParent(hpRoot.transform, false);
                bg.transform.localScale = new Vector3(width, height, 1f);
                SpriteRenderer bgsr = bg.AddComponent<SpriteRenderer>();
                bgsr.sprite = whiteSp;
                bgsr.color = new Color(0.1f, 0.1f, 0.12f, 0.85f);
                bgsr.sortingOrder = 2000;

                GameObject fill = new GameObject("Fill");
                fill.transform.SetParent(hpRoot.transform, false);
                fill.transform.localScale = new Vector3(width, height * 0.8f, 1f);
                SpriteRenderer fsr = fill.AddComponent<SpriteRenderer>();
                fsr.sprite = whiteSp;
                fsr.color = isBoss ? new Color(0.95f, 0.2f, 0.25f, 1f) : new Color(0.9f, 0.3f, 0.2f, 0.95f);
                fsr.sortingOrder = 2001;

                EnemyController ec = go.AddComponent<EnemyController>();
                ec.SetInspectorMonsterConfig(dataAsset, m.Id, sr, anim, hpRoot, fill.transform);

                string prefabPath = $"Assets/Prefabs/Monsters/{prefabName}.prefab";
                GameObject saved = PrefabUtility.SaveAsPrefabAsset(go, prefabPath);
                UnityEngine.Object.DestroyImmediate(go);

                dataAsset.MonsterPrefab = saved;
                EditorUtility.SetDirty(dataAsset);
                result[m.Id] = saved;
            }

            return result;
        }

        private static GameObject[] CreateThreeStageMapPrefabs(
            Dictionary<int, StageDataAsset> stageAssets,
            Dictionary<string, Tile> terrainTiles,
            Dictionary<string, GameObject> propPrefabs)
        {
            GameObject[] mapPrefabs = new GameObject[3];
            string[] stageSlug = { "", "Forest", "Castle", "HellGate" };
            Rect bounds = new Rect(-24f, -16f, 48f, 32f);

            for (int s = 1; s <= 3; s++)
            {
                GameObject mapRoot = new GameObject($"Stage_{s}_MapEnvironment");

                // 1. PlayerSpawnPoint (Có thể kéo thả trên Scene để đổi vị trí xuất trận!)
                GameObject spawnPoint = new GameObject("PlayerSpawnPoint");
                spawnPoint.transform.SetParent(mapRoot.transform, false);
                spawnPoint.transform.position = Vector3.zero;

                // 2. Grid + Tilemap_Ground + Tilemap_Path (Vẽ trực tiếp bằng Window > 2D > Tile Palette!)
                GameObject gridObj = new GameObject("Grid");
                gridObj.transform.SetParent(mapRoot.transform, false);
                Grid grid = gridObj.AddComponent<Grid>();
                grid.cellLayout = GridLayout.CellLayout.Rectangle;
                grid.cellSize = new Vector3(2f, 2f, 0f);

                GameObject groundTmObj = new GameObject("Tilemap_Ground");
                groundTmObj.transform.SetParent(gridObj.transform, false);
                Tilemap groundTm = groundTmObj.AddComponent<Tilemap>();
                groundTm.tileAnchor = new Vector3(0.5f, 0.5f, 0f);
                TilemapRenderer groundTr = groundTmObj.AddComponent<TilemapRenderer>();
                groundTr.sortingOrder = -10000;

                GameObject pathTmObj = new GameObject("Tilemap_Path");
                pathTmObj.transform.SetParent(gridObj.transform, false);
                Tilemap pathTm = pathTmObj.AddComponent<Tilemap>();
                pathTm.tileAnchor = new Vector3(0.5f, 0.5f, 0f);
                TilemapRenderer pathTr = pathTmObj.AddComponent<TilemapRenderer>();
                pathTr.sortingOrder = -9995;

                Tile gTile = terrainTiles[$"S{s}_Ground"];
                Tile pTile = terrainTiles[$"S{s}_Path"];

                for (int gx = -15; gx <= 15; gx++)
                {
                    for (int gy = -11; gy <= 11; gy++)
                    {
                        Vector3Int cell = new Vector3Int(gx, gy, 0);
                        groundTm.SetTile(cell, gTile);
                        bool isPath = (Mathf.Abs(gx) <= 1 || Mathf.Abs(gy) <= 1 || (gx * gx + gy * gy <= 9));
                        if (isPath)
                        {
                            pathTm.SetTile(cell, pTile);
                        }
                    }
                }

                // 3. MapBoundaryWalls (Nested Obstacle Prefabs with IsBoundaryWall = true)
                GameObject borderContainer = new GameObject("MapBoundaryWalls");
                borderContainer.transform.SetParent(mapRoot.transform, false);
                string[] borderSprites = MapEnvironmentBuilder.GetStagePropSprites(s, true);
                float minX = bounds.xMin - 1.2f;
                float maxX = bounds.xMax + 1.2f;
                float minY = bounds.yMin - 1.2f;
                float maxY = bounds.yMax + 1.2f;

                int idx = 0;
                for (float x = minX; x <= maxX; x += 2.0f)
                {
                    PlacePropPrefabInstance(borderContainer.transform, propPrefabs[borderSprites[idx++ % borderSprites.Length]], new Vector2(x, maxY), true, $"Border_{x:0}_{maxY:0}");
                    PlacePropPrefabInstance(borderContainer.transform, propPrefabs[borderSprites[idx++ % borderSprites.Length]], new Vector2(x, minY), true, $"Border_{x:0}_{minY:0}");
                }
                for (float y = minY + 2.0f; y <= maxY - 2.0f; y += 2.0f)
                {
                    PlacePropPrefabInstance(borderContainer.transform, propPrefabs[borderSprites[idx++ % borderSprites.Length]], new Vector2(minX, y), true, $"Border_{minX:0}_{y:0}");
                    PlacePropPrefabInstance(borderContainer.transform, propPrefabs[borderSprites[idx++ % borderSprites.Length]], new Vector2(maxX, y), true, $"Border_{maxX:0}_{y:0}");
                }

                // 4. NaturalObstacles (20 Kéo-thả SceneObstacle Prefab instances!)
                GameObject obsContainer = new GameObject("NaturalObstacles");
                obsContainer.transform.SetParent(mapRoot.transform, false);
                string[] propSprites = MapEnvironmentBuilder.GetStagePropSprites(s, false);
                System.Random rng = new System.Random(s * 1337 + 42);
                Vector2[] candidatePositions = MapEnvironmentBuilder.GetDefaultInteriorObstaclePositions();

                for (int i = 0; i < candidatePositions.Length; i++)
                {
                    string spKey = propSprites[rng.Next(propSprites.Length)];
                    PlacePropPrefabInstance(obsContainer.transform, propPrefabs[spKey], candidatePositions[i], false, $"Obstacle_{i:00}");
                }

                string prefabPath = $"Assets/Prefabs/Maps/Map_Stage{s}_{stageSlug[s]}.prefab";
                GameObject savedMap = PrefabUtility.SaveAsPrefabAsset(mapRoot, prefabPath);
                UnityEngine.Object.DestroyImmediate(mapRoot);

                mapPrefabs[s - 1] = savedMap;
                stageAssets[s].StageMapPrefab = savedMap;
                EditorUtility.SetDirty(stageAssets[s]);
            }

            return mapPrefabs;
        }

        private static void PlacePropPrefabInstance(Transform parent, GameObject prefab, Vector2 pos, bool isBoundary, string instanceName)
        {
            GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            inst.name = instanceName;
            inst.transform.position = new Vector3(pos.x, pos.y, 0f);
            SceneObstacle so = inst.GetComponent<SceneObstacle>();
            if (so != null)
            {
                so.IsBoundaryWall = isBoundary;
                if (isBoundary)
                {
                    CircleCollider2D col = inst.GetComponent<CircleCollider2D>();
                    if (col != null) col.enabled = false;
                }
                so.SyncVisualAndCollider();
            }
        }

        private static GameObject CreateMasterUICanvasPrefab(GameDatabaseAsset masterDb)
        {
            GameObject tempHolder = new GameObject("TempUIBuilder");
            GrindAndGloryManager tempMgr = tempHolder.AddComponent<GrindAndGloryManager>();
            GrindAndGloryUI tempUi = tempHolder.AddComponent<GrindAndGloryUI>();
            tempMgr.SetInspectorReferences(masterDb, null, null, null, tempUi, GameFlowState.MainMenu, HeroId.Mercy, 1);
            tempUi.InitializeUI(tempMgr, forceRebuildHierarchy: true);

            GameObject canvasRoot = tempUi.MasterCanvas.gameObject;
            tempUi.MasterCanvas.worldCamera = null;
            string uiPrefabPath = "Assets/Prefabs/UI/Canvas_GrindAndGloryUI.prefab";
            GameObject savedCanvas = PrefabUtility.SaveAsPrefabAsset(canvasRoot, uiPrefabPath);

            UnityEngine.Object.DestroyImmediate(canvasRoot);
            UnityEngine.Object.DestroyImmediate(tempHolder);
            return savedCanvas;
        }

        public static void BuildEditableScenes(
            GameDatabaseAsset masterDb,
            GameObject[] stageMapPrefabs,
            Dictionary<HeroId, GameObject> heroPrefabs)
        {
            // 1. Dọn sạch các Scene trùng lặp / dùng chung cũ để không còn nhầm lẫn!
            string[] obsoleteScenes =
            {
                "Assets/Scenes/GameplayScene.unity",
                "Assets/Scenes/GrindAndGlory.unity",
                "Assets/Scenes/SampleScene.unity"
            };
            foreach (string oldScene in obsoleteScenes)
            {
                if (AssetDatabase.LoadAssetAtPath<SceneAsset>(oldScene) != null || File.Exists(Path.Combine(Application.dataPath, "..", oldScene)))
                {
                    AssetDatabase.DeleteAsset(oldScene);
                }
            }

            // 2. Dựng MainMenuScene.unity (Sạch tuyệt đối: KHÔNG nền bản đồ màn chơi, KHÔNG MapEnvironment, KHÔNG Player!)
            BuildMainMenuOnlyScene(masterDb, "Assets/Scenes/MainMenuScene.unity");

            // 3. Dựng 3 Stage Scene độc lập hoàn toàn (mỗi màn 1 bản đồ Tilemap, vật cản, màu nền & nhân vật đại diện riêng!)
            BuildDedicatedStageScene(masterDb, stageMapPrefabs, heroPrefabs, 1, HeroId.Mercy,
                new Color(0.06f, 0.11f, 0.07f, 1f), "Assets/Scenes/Stage1_ForestScene.unity");
            BuildDedicatedStageScene(masterDb, stageMapPrefabs, heroPrefabs, 2, HeroId.Inirius,
                new Color(0.07f, 0.06f, 0.12f, 1f), "Assets/Scenes/Stage2_CastleScene.unity");
            BuildDedicatedStageScene(masterDb, stageMapPrefabs, heroPrefabs, 3, HeroId.Eni,
                new Color(0.13f, 0.05f, 0.05f, 1f), "Assets/Scenes/Stage3_HellGateScene.unity");

            // 4. Dựng GameOverScene.unity (Sạch tuyệt đối, KHÔNG có nền màn chơi — chỉ chứa màn hình Thất Bại & tổng kết trận)
            BuildGameOverOnlyScene(masterDb, "Assets/Scenes/GameOverScene.unity");

            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene("Assets/Scenes/MainMenuScene.unity", true),
                new EditorBuildSettingsScene("Assets/Scenes/Stage1_ForestScene.unity", true),
                new EditorBuildSettingsScene("Assets/Scenes/Stage2_CastleScene.unity", true),
                new EditorBuildSettingsScene("Assets/Scenes/Stage3_HellGateScene.unity", true),
                new EditorBuildSettingsScene("Assets/Scenes/GameOverScene.unity", true)
            };

            // Mở sẵn GameOverScene để người dùng kiểm tra ngay giao diện màn hình Thất Bại mới tạo!
            EditorSceneManager.OpenScene("Assets/Scenes/GameOverScene.unity");
            AssetDatabase.SaveAssets();
        }

        private static void BuildGameOverOnlyScene(GameDatabaseAsset masterDb, string scenePath)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // 1. Main Camera (Tông tối đỏ thẫm đồng nhất, KHÔNG có map màn chơi phía sau)
            GameObject camObj = new GameObject("Main Camera");
            camObj.tag = "MainCamera";
            Camera cam = camObj.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 5.4f;
            cam.backgroundColor = new Color(0.05f, 0.015f, 0.025f, 1f);
            cam.clearFlags = CameraClearFlags.SolidColor;
            camObj.transform.position = new Vector3(0f, 0f, -10f);
            camObj.AddComponent<AudioListener>();

            // 2. EventSystem
            GameObject esObj = new GameObject("EventSystem");
            esObj.AddComponent<EventSystem>();
#if ENABLE_INPUT_SYSTEM
            esObj.AddComponent<InputSystemUIInputModule>();
#else
            esObj.AddComponent<StandaloneInputModule>();
#endif

            // 3. GrindAndGlory_GameSystem (chỉ AudioManager + UI + Manager — KHÔNG gắn MapEnvironmentBuilder!)
            GameObject sysObj = new GameObject("GrindAndGlory_GameSystem");
            AudioManager audioMgr = sysObj.AddComponent<AudioManager>();
            GrindAndGloryUI uiComp = sysObj.AddComponent<GrindAndGloryUI>();
            GrindAndGloryManager mgr = sysObj.AddComponent<GrindAndGloryManager>();

            mgr.SetInspectorReferences(masterDb, cam, audioMgr, null, uiComp, GameFlowState.Defeat, HeroId.Mercy, 1);

            // Chỉ tạo DefeatPanel (Game Over) + EventBanner — kéo thả chỉnh sửa trực tiếp trên Scene View!
            uiComp.InitializeUI(mgr, forceRebuildHierarchy: true, scope: UISceneScope.GameOverOnly);
            uiComp.SetEditorActivePanel(GameFlowState.Defeat);
            Canvas.ForceUpdateCanvases();

            EditorUtility.SetDirty(sysObj);
            EditorUtility.SetDirty(uiComp);
            EditorUtility.SetDirty(mgr);

            EditorSceneManager.SaveScene(scene, scenePath);
        }

        private static void BuildMainMenuOnlyScene(GameDatabaseAsset masterDb, string scenePath)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // 1. Main Camera (Nền tối đồng nhất, KHÔNG có map hay đối tượng màn chơi nào phía sau)
            GameObject camObj = new GameObject("Main Camera");
            camObj.tag = "MainCamera";
            Camera cam = camObj.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 5.4f;
            cam.backgroundColor = new Color(0.025f, 0.04f, 0.075f, 1f);
            cam.clearFlags = CameraClearFlags.SolidColor;
            camObj.transform.position = new Vector3(0f, 0f, -10f);
            camObj.AddComponent<AudioListener>();

            // 2. EventSystem
            GameObject esObj = new GameObject("EventSystem");
            esObj.AddComponent<EventSystem>();
#if ENABLE_INPUT_SYSTEM
            esObj.AddComponent<InputSystemUIInputModule>();
#else
            esObj.AddComponent<StandaloneInputModule>();
#endif

            // 3. GrindAndGlory_GameSystem (chỉ AudioManager + UI + Manager — KHÔNG gắn MapEnvironmentBuilder!)
            GameObject sysObj = new GameObject("GrindAndGlory_GameSystem");
            AudioManager audioMgr = sysObj.AddComponent<AudioManager>();
            GrindAndGloryUI uiComp = sysObj.AddComponent<GrindAndGloryUI>();
            GrindAndGloryManager mgr = sysObj.AddComponent<GrindAndGloryManager>();

            mgr.SetInspectorReferences(masterDb, cam, audioMgr, null, uiComp, GameFlowState.MainMenu, HeroId.Mercy, 1);

            // Chỉ tạo 3 Panel Menu (MainMenuPanel, PreGameSetupPanel, MerchantShopPanel) + EventBanner
            uiComp.InitializeUI(mgr, forceRebuildHierarchy: true, scope: UISceneScope.MenuOnly);
            uiComp.SetEditorActivePanel(GameFlowState.MainMenu);
            Canvas.ForceUpdateCanvases();

            EditorUtility.SetDirty(sysObj);
            EditorUtility.SetDirty(uiComp);
            EditorUtility.SetDirty(mgr);

            EditorSceneManager.SaveScene(scene, scenePath);
        }

        private static void BuildDedicatedStageScene(
            GameDatabaseAsset masterDb,
            GameObject[] stageMapPrefabs,
            Dictionary<HeroId, GameObject> heroPrefabs,
            int stageNumber,
            HeroId defaultHero,
            Color cameraBgColor,
            string scenePath)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // 1. Main Camera riêng theo tông màu của từng màn chơi
            GameObject camObj = new GameObject("Main Camera");
            camObj.tag = "MainCamera";
            Camera cam = camObj.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 8.2f;
            cam.backgroundColor = cameraBgColor;
            cam.clearFlags = CameraClearFlags.SolidColor;
            camObj.transform.position = new Vector3(0f, 0f, -10f);
            camObj.AddComponent<AudioListener>();

            // 2. EventSystem (đặt ra ngoài rìa bản đồ để icon Gizmo không đè lên Nhân vật tại (0,0))
            GameObject esObj = new GameObject("EventSystem");
            esObj.transform.position = new Vector3(-35f, 25f, 0f);
            esObj.AddComponent<EventSystem>();
#if ENABLE_INPUT_SYSTEM
            esObj.AddComponent<InputSystemUIInputModule>();
#else
            esObj.AddComponent<StandaloneInputModule>();
#endif

            // 3. Bản đồ Prefab riêng của đúng Stage này (Grid + Tilemap + 20 SceneObstacle kéo thả độc lập)
            int idx = Mathf.Clamp(stageNumber - 1, 0, stageMapPrefabs.Length - 1);
            GameObject mapInst = (GameObject)PrefabUtility.InstantiatePrefab(stageMapPrefabs[idx]);
            mapInst.name = $"Stage_{stageNumber}_MapEnvironment";
            mapInst.transform.position = Vector3.zero;
            Transform spawnPt = mapInst.transform.Find("PlayerSpawnPoint");

            // 4. Đặt sẵn Hero Prefab tại PlayerSpawnPoint để dễ chỉnh sửa & bấm Play test ngay trên từng Stage!
            if (heroPrefabs.TryGetValue(defaultHero, out GameObject heroPrefab))
            {
                GameObject playerInst = (GameObject)PrefabUtility.InstantiatePrefab(heroPrefab);
                playerInst.name = $"Player_{defaultHero}";
                playerInst.transform.position = spawnPt != null ? spawnPt.position : Vector3.zero;
            }

            // 5. GrindAndGlory_GameSystem riêng của Stage này (đặt ngoài rìa bản đồ để Gizmo AudioSource không đè lên Nhân vật)
            GameObject sysObj = new GameObject("GrindAndGlory_GameSystem");
            sysObj.transform.position = new Vector3(-35f, 24f, 0f);
            AudioManager audioMgr = sysObj.AddComponent<AudioManager>();
            MapEnvironmentBuilder mapBuilder = sysObj.AddComponent<MapEnvironmentBuilder>();
            mapBuilder.SetStageMapPrefabs(stageMapPrefabs);
            mapBuilder.BindSceneMapInstance(mapInst, stageNumber, spawnPt);

            GrindAndGloryUI uiComp = sysObj.AddComponent<GrindAndGloryUI>();
            GrindAndGloryManager mgr = sysObj.AddComponent<GrindAndGloryManager>();

            mgr.SetInspectorReferences(masterDb, cam, audioMgr, mapBuilder, uiComp, GameFlowState.Playing, defaultHero, stageNumber);

            // Chỉ tạo 4 Panel chiến đấu (HUD, LevelUp, Pause, Victory) + EventBanner — không lẫn UI Menu/GameOver!
            uiComp.InitializeUI(mgr, forceRebuildHierarchy: true, scope: UISceneScope.GameplayOnly);
            uiComp.SetEditorActivePanel(GameFlowState.Playing);
            Canvas.ForceUpdateCanvases();

            EditorUtility.SetDirty(sysObj);
            EditorUtility.SetDirty(uiComp);
            EditorUtility.SetDirty(mgr);
            EditorUtility.SetDirty(mapBuilder);

            EditorSceneManager.SaveScene(scene, scenePath);
        }
    }
}
#endif
