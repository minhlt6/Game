# ⚔️ GRIND AND GLORY — 2D Top-Down Action RPG Survival

> **Đồ án Môn học: Thiết kế và Phát triển Trò chơi**  
> **Trường Đại học Thủy Lợi (TLU) — Khoa Công nghệ Thông tin**  
> **Nhóm thực hiện:** Nhóm 12 — *Pixel Gaming*  
> **Nền tảng & Engine:** Unity 6 (`6000.6.2f1` LTS / URP 2D) • Ngôn ngữ: C# • Hệ điều hành: Windows PC

---

## 📖 1. Giới thiệu Tổng quan & Cốt truyện

**Grind and Glory** là tựa game hành động nhập vai sinh tồn góc nhìn từ trên xuống (**2D Top-Down Action RPG Survival**). Trò chơi lấy bối cảnh tại vùng đất giả tưởng **Astral** — một miền đất từng trù phú và yên bình nhưng nay bị thế lực hắc ám từ Cổng Địa Ngục tràn lên xâm chiếm.

Người chơi sẽ hóa thân thành **1 trong 3 nhà mạo hiểm gia** (**Mercy**, **Inirius**, hoặc **Eni**) lên đường giải cứu vùng đất Astral qua **3 màn chơi (Chapters)** đầy thử thách. Trong mỗi màn chơi:
- Nhân vật di chuyển tự do trên bản đồ 2D có giới hạn biên và chướng ngại vật tự nhiên, tự động ngắm bắn và thi triển vũ khí/kỹ năng tiêu diệt hàng trăm quái vật.
- Thu thập **Hạt Kinh Nghiệm (`energy_capsules`)**, **Vàng (`Gold`)**, **Cầu Sinh Lực (`redball`, `item_egg`)** và **Rương Vũ Khí (`item_box`)**.
- Tích lũy **Số lượng quái tiêu diệt (Kill Count)** để triệu hồi **Mini Boss** giữa màn và **Final Boss (Trùm cuối)** của màn chơi.
- Sử dụng Vàng thu thập được để cường hóa chỉ số vĩnh viễn tại **Thương gia xứ Astral (NPC Merchant)**.

---

## 🦸 2. Hệ thống Nhân vật (3 Anh hùng)

Trước mỗi trận đấu, người chơi chọn **1 nhân vật duy nhất** xuất trận với bộ chỉ số khởi điểm, tốc độ tăng trưởng mỗi cấp và vũ khí chính đặc trưng:

| Nhân vật | Mã Asset | Vai trò | Vũ khí chính khởi đầu | HP | Strength / Magic | Endurance (Giáp) | Speed (Tốc chạy) |
| :--- | :--- | :--- | :--- | :---: | :---: | :---: | :---: |
| **Mercy** | `normal_nuri` | Chiến binh cận chiến / Tầm trung | **Kiếm / Súng Ánh Sáng** (`weapon_00`) | **130** *(+8/cấp)* | **18 STR** *(+2/cấp)* | **12** *(+2/cấp)* | **4.2** *(+0.05/cấp)* |
| **Inirius** | `normal_durun` | Pháp sư nguyên tố Hỏa / Lôi | **Trượng / Súng Nguyên Tố** (`weapon_04`) | **90** *(+5/cấp)* | **25 MAG** *(+2.5/cấp)* | **6** *(+1/cấp)* | **4.5** *(+0.05/cấp)* |
| **Eni** | `normal_mokoji` | Phù thủy kiểm soát Băng giá | **Sách Phép Cổ Đại** (`weapon_06_1`) | **100** *(+6/cấp)* | **16 MAG** *(+1.8/cấp)* | **8** *(+1.5/cấp)* | **4.8** *(+0.08/cấp)* |

---

## 🔫 3. Hệ thống Vũ khí (9 Loại) & Kỹ năng Nội tại (5 Loại)

### 3.1. Cơ chế Cầm Vũ khí & Súng Chiến thuật Tự động
- **Vũ khí chính** được nhân vật cầm trực tiếp trên tay, tự động xoay theo hướng ngắm mục tiêu, có hiệu ứng giật lùi (**Recoil**) và tia lửa đầu nòng (**Muzzle Flash**) khi khai hỏa.
- **Vũ khí phụ dạng Súng (`weapon_02_1`, `weapon_05_4`, `weapon_08`)** khi trang bị sẽ hiển thị bay lơ lửng quanh vai nhân vật như các tháp súng hộ vệ tự động, cùng xoay ngắm và bắn đạn xuyên phá / tia laser / đạn đại bác.

| Mã ID | Tên Vũ khí | Phân loại | Sát thương cơ bản | Hồi chiêu | Cơ chế & Hiệu ứng nâng cấp (Tối đa Lv.5) |
| :--- | :--- | :--- | :---: | :---: | :--- |
| `weapon_00` | **Kiếm Ánh Sáng** | Vũ khí chính (Mercy) | **38** | `1.25s` | Chém quét bán nguyệt + kiếm khí ánh sáng 35% DMG (+14% DMG, +10% tầm/cấp). |
| `weapon_04` | **Trượng Nguyên Tố** | Vũ khí chính (Inirius) | **44** | `1.50s` | Bắn cầu lửa nguyên tố gây **Bỏng lửa (Burn)** (+14% DMG, Lv3 & Lv5 thêm tia lửa, tối đa 3 tia). |
| `weapon_06_1` | **Sách Phép Cổ Đại** | Vũ khí chính (Eni) | **34** | `1.15s` | Bắn tia ma thuật băng giá gây **Làm chậm** (+14% DMG, +7% làm chậm/cấp, tối đa 50%). |
| `weapon_02_1` | **Súng Tiểu Liên / Rìu Chiến** | Vũ khí phụ (Vật lý) | **42** | `2.20s` | Phóng loạt đạn/rìu xuyên thấu đám đông (+14% DMG, Lv3 & Lv5 thêm rìu, tối đa 3). |
| `weapon_05_4` | **Súng Laser / Phi Tiêu** | Vũ khí phụ (Vật lý) | **26** | `0.85s` | Bắn liên thanh tia tốc độ cao (+14% DMG, Lv2 & Lv4 thêm phi tiêu, tối đa 3). |
| `weapon_08` | **Đại Pháo Phán Quyết** | Vũ khí phụ (Vật lý) | **56** | `2.70s` | Chém sóng xung kích đẩy lùi + đạn pháo 40% DMG (+14% DMG, -0.15s CD/cấp). |
| `hurricane` | **Cuồng Phong** | Vũ khí phụ (Phép) | **36** | `3.00s` | Phóng lốc xoáy 2 tầng cuốn quái vật vào tâm và gây sát thương liên tục (+14% DMG, +15% bán kính/cấp). |
| `thunderbolt` | **Thiên Lôi** | Vũ khí phụ (Phép) | **52** | `2.50s` | Giáng cột sét lớn xuống mục tiêu (+14% DMG, Lv3 & Lv5 thêm tia sét, tối đa 3). |
| `awaken_aura` | **Hào Quang Thức Tỉnh** | Vũ khí phụ (Phép) | **20** | `0.60s` | Vòng cổ ngữ xoay quanh chân đốt kẻ địch áp sát (+14% DMG, +12% bán kính/cấp). |

### 3.2. Năm Kỹ năng Nội tại (Passive Skills — Tối đa Lv.2)
1. **Cường Lực (`cuong_luc`)**: Tăng **+12%** (Lv.1) / **+24%** (Lv.2) tổng sát thương đầu ra cho mọi vũ khí.
2. **Thần Tốc (`than_toc`)**: Tăng **+10%** (Lv.1) / **+20%** (Lv.2) tốc độ di chuyển và tốc độ bắn.
3. **Giáp Cứng (`giap_cung`)**: Cộng thêm **+5** (Lv.1) / **+10** (Lv.2) chỉ số Endurance (Giáp).
4. **Hồi Phục (`hoi_phuc`)**: Hút sinh lực chiến đấu — cứ tiêu diệt đủ **12 quái vật** hồi **4%** (Lv.1) / **8%** (Lv.2) HP tối đa.
5. **Từ Trường (`tu_truong`)**: Tăng **+30%** (Lv.1) / **+60%** (Lv.2) bán kính hút vật phẩm rơi và hạt EXP.

---

## 📐 4. Công thức Toán học & Nhịp độ Sinh Quái theo Level

- **Công thức Sát thương Vũ khí:**
  $$\text{Damage} = (\text{WeaponBase} + \text{HeroAttack} \times 0.80) \times \big(1 + 0.14 \times (\text{WeaponLevel} - 1)\big) \times \text{Hệ số Cường Lực}$$
- **Công thức Sát thương Nhân vật nhận vào (có sàn xuyên giáp 30%):**
  $$\text{DamageTaken} = \max\left(1,\; \text{MonsterStrength} \times 0.30,\; \text{MonsterStrength} - \text{EffectiveEndurance} \times 0.55\right)$$
- **Nhịp độ Sinh Quái & Giảm Sát thương/Giáp Quái Đầu Trận theo `CurrentLevel`:**
  - Ở `Lv.1 – Lv.4`: tần suất sinh quái giãn thưa (`1.55s – 1.82s`), giới hạn sân thấp (`6 – 14` con) và quái được giảm mạnh Sát thương (`-45% → -10%`), Giáp (`-80% → -15%`) và Máu (`-28% → -4%`) trên cả 3 màn. Từ `Lv.5+` trở đi đạt `100%+` và tăng tốc theo cấp nhân vật.
- **Mốc Kinh nghiệm (EXP) Lên cấp:**
  - **Level 1 → 5:** `45 EXP / cấp` (Tích lũy: `45, 90, 135, 180, 225`)
  - **Level 5 → 10:** `95 EXP / cấp` (Tích lũy: `320, 415, 510, 605, 700`)
  - **Level 10 → 15:** `160 EXP / cấp` (Tích lũy: `860, 1020, 1180, 1340, 1500`)
  - **Level 15 → 30:** `250 EXP / cấp` (Tích lũy: `1750 .. 5250`)

---

## 🗺️ 5. Ba Màn chơi (Stages) & Hệ thống Quái vật / Boss

Mỗi màn chơi có bản đồ riêng, hệ thống chướng ngại vật tự nhiên, quái thường, **Mini Boss** và **Final Boss** (có cơ chế **Giáp Boss**, **Triệu hồi Cận vệ** và **Cuồng Nộ Enrage < 50% HP**):

| Màn chơi | Tên Bản đồ | Quái thường (Loại 1) | Mini Boss (Loại 2) | Final Boss (Loại 3 — Mục tiêu Thắng) |
| :---: | :--- | :--- | :--- | :--- |
| **Màn 1** | **Khu Rừng Astral** (`chapter_1`) | Slime, Goblin, Wild Boar | **Goblin Boss / Tree Monster** *(Mốc: **100 Kills**)* | **Golem (`mr_rock`)** *(Mốc: **250 Kills**)* |
| **Màn 2** | **Lâu Đài Bóng Tối** (`chapter_5`) | Skeleton, Vampire Bat, Gargoyle | **Bone Gargoyle / Crimson** *(Mốc: **150 Kills**)* | **Grim Reaper (`dark_murderer`)** *(Mốc: **350 Kills**)* |
| **Màn 3** | **Cổng Địa Ngục** (`chapter_7`) | Gargoyle, Lava Slime & Demon Skull | **Guardian of Fire / Drake** *(Mốc: **200 Kills**)* | **Herald of Death (`kaiser_demon`)** *(Mốc: **500 Kills**)* |

---

## 🎮 6. Bảng Điều khiển & Phím tắt (Controls)

| Phím / Thao tác | Chức năng trong Game |
| :--- | :--- |
| **`W`, `A`, `S`, `D`** hoặc **Phím Mũi Tên** | Di chuyển nhân vật 8 hướng. |
| **Di chuyển Chuột (`Mouse Cursor`)** | **Ngắm bắn 360°**: Xoay súng trên tay & súng phụ quanh vai bắn thẳng về vị trí Tâm ngắm chuột (Crosshair). |
| **`Space`** hoặc **`Left Shift`** | **Lướt né (Dash)**: Tăng tốc tức thời, miễn nhiễm sát thương trong lúc lướt và xóa hiệu ứng Bỏng/Chảy máu. |
| **`T`** | Chuyển đổi 3 chế độ ngắm: **Ngắm theo Chuột (Mouse Aim)** $\rightarrow$ **Tự động khóa quái (Auto-Aim)** $\rightarrow$ **Bắn theo hướng đi**. |
| **Con lăn chuột (`Scroll Up / Down`)** | Thu phóng góc nhìn Camera toàn cảnh xa / gần (`5.5` ↔ `11.5`, mặc định `8.2`). |
| **`1`, `2`, `3`** hoặc **Click Chuột Trái** | Chọn nhanh Thẻ bài nâng cấp khi nhân vật Lên cấp (Level Up). |
| **`R`** hoặc **`Esc`** | Mở bảng **Tạm dừng & Cài đặt (Pause / Settings / Công cụ Test nhanh)**. |
| **`F1`** | **Phím tắt Demo/Chấm điểm nhanh**: Mở khóa toàn bộ 3 Màn chơi, hồi đầy HP và cộng ngay **+5,000 Gold**. |

---

## 📂 7. Cấu trúc Thư mục Dự án (Kiến trúc Kéo Thả — Drag & Drop)

```text
Game/
├── Assets/
│   ├── Data/                              # 33 ScriptableObjects chỉnh sửa trực tiếp trên Inspector (+ MasterGameDatabase = 34 tệp)
│   │   ├── Heroes/                        # Hero_Mercy.asset, Hero_Inirius.asset, Hero_Eni.asset
│   │   ├── Weapons/                       # 9 WeaponDataAsset (.asset)
│   │   ├── Passives/                      # 5 PassiveSkillDataAsset (.asset)
│   │   ├── Monsters/                      # 13 MonsterDataAsset (7 Quái thường, 3 Mini Boss, 3 Final Boss)
│   │   └── Stages/                        # 3 StageDataAsset (cấu hình màn chơi, nhịp sinh quái, phần thưởng)
│   ├── Prefabs/                           # Hệ thống 72 Prefabs kéo thả 100% trực tiếp vào Scene View / Inspector
│   │   ├── Heroes/                        # Hero_Mercy, Hero_Inirius, Hero_Eni (kèm 4 điểm gắn súng WeaponMount_0..3, Tâm ngắm, Hào quang)
│   │   ├── Monsters/                      # 7 Mob_*.prefab & 6 Boss_*.prefab (kèm HPBar, FreezingVFX, BurnVFX kéo thả)
│   │   ├── Drops/                         # Drop_EnergyCapsule, Drop_RedBall, Drop_ItemEgg, Drop_ItemBox
│   │   ├── Obstacles/                     # 34 Prop_*.prefab (gắn sẵn SceneObstacle + CircleCollider2D + Y-Sort + ObstacleShadow)
│   │   ├── Maps/                          # Map_Stage1_Forest, Map_Stage2_Castle, Map_Stage3_HellGate (Grid + Tilemap)
│   │   ├── UI/                            # 10 UI & World-UI Prefabs (Canvas_MenuUI, Canvas_GameplayUI, Canvas_GameOverUI, Canvas_GrindAndGloryUI, UI_WeaponSlot, UI_PassiveSlot, UI_OffscreenIndicator, UI_EventSystem, World_FloatingTextPopup, World_MouseCrosshair)
│   │   └── VFX/                           # 5 VFX Prefabs (VFX_BossSkillZone, VFX_CombatProjectile, VFX_CombatAoEEffect, VFX_DashEcho, World_MountedWeaponsRoot)
│   ├── Tilemaps/                          # 6 Tile Assets nền đất & đường mòn của 3 Màn chơi
│   ├── Palettes/                          # GrindAndGlory_TerrainPalette.prefab (vẽ bản đồ bằng Window > 2D > Tile Palette)
│   ├── Editor/
│   │   └── GrindAndGloryEditorSetup.cs       # Menu tiện ích Editor, Inspector chuyển nhanh Panel, 20 Test Cases & Build .EXE
│   ├── Scripts/
│   │   ├── Data/                          # 6 lớp định nghĩa ScriptableObject & GameDatabaseAsset
│   │   ├── GameDatabase.cs                # Cơ sở dữ liệu đồng bộ từ MasterGameDatabase.asset & Công thức toán học
│   │   ├── SaveSystem.cs                  # Lưu trữ tiến độ JSON (save_data.json) đồng bộ 2 chiều với PlayerPrefs
│   │   ├── ResourceCache.cs               # Bộ nạp tài nguyên Smooth HD & liên kết Sprite Asset gốc trên Editor
│   │   ├── SpriteAnimator.cs              # Component hoạt ảnh khung hình gắn trên Prefab Nhân vật / Quái / Boss
│   │   ├── AudioManager.cs                # Component quản lý 2 AudioSource kéo thả (BGM & SFX) trên Scene
│   │   ├── AudioAndInput.cs               # Input đa nền tảng (New Input System + Legacy fallback)
│   │   ├── SceneObstacle.cs               # Component vật cản tự động Y-Sorting, đồng bộ Collider & hiển thị Gizmo
│   │   ├── MapEnvironmentBuilder.cs       # Quản lý Prefab Bản đồ Tilemap 3 màn & giữ nguyên bố cục kéo thả trên Scene
│   │   ├── CombatProjectile.cs            # Component đạn đạo, cầu lửa, lốc xoáy 2 lớp (gắn trên VFX_CombatProjectile.prefab)
│   │   ├── CombatAoEEffect.cs             # Component tia lửa, vệt chém, sấm sét, chấn động (gắn trên VFX_CombatAoEEffect.prefab)
│   │   ├── BattleReadability.cs           # Quản lý bóng đổ GroundShadow & sinh Prefab dư ảnh Lướt né
│   │   ├── DashEchoFade.cs                # Component dư ảnh mờ dần khi Lướt né (gắn trên VFX_DashEcho.prefab)
│   │   ├── EnemyController.cs             # Component AI Quái vật/Boss (hỗ trợ cả Spawner lẫn kéo thả tay vào Scene)
│   │   ├── BossSkillZone.cs               # Vòng cảnh báo đỏ Telegraph AoE (gắn trên VFX_BossSkillZone.prefab)
│   │   ├── DropItemController.cs          # Component Vật phẩm rơi (hút nam châm, nhặt EXP/Máu/Rương)
│   │   ├── CombatAndEntities.cs           # Định nghĩa phân loại vật phẩm rơi (DropItemType)
│   │   ├── FloatingTextPopup.cs           # Chữ nổi sát thương / trạng thái (gắn trên World_FloatingTextPopup.prefab)
│   │   ├── PlayerController.cs            # Điều khiển nhân vật, 4 khớp gắn súng kéo thả WeaponMount_0..3 & Lên cấp
│   │   ├── EquipmentSlotUI.cs             # Component ô Vũ khí / Kỹ năng Nội tại kéo thả trên HUD (UI_WeaponSlot / UI_PassiveSlot)
│   │   ├── OffscreenIndicatorItem.cs      # Component từng mũi tên chỉ báo (gắn trên UI_OffscreenIndicator.prefab)
│   │   ├── OffscreenIndicatorHUD.cs       # Quản lý các mũi tên chỉ báo Boss & Rương Vũ Khí đặt sẵn trên GameplayHUDPanel
│   │   ├── GrindAndGloryManager.cs        # Quản lý vòng đời trận đấu, Camera toàn cảnh, nhịp sinh quái & gọi Boss
│   │   └── GrindAndGloryUI.cs             # Bộ điều khiển uGUI kéo thả thuần túy 100% (Persistent OnClick, Image Filled, Slot Prefabs)
│   ├── Resources/
│   │   ├── Database/                      # MasterGameDatabase.asset
│   │   ├── Animations/                    # Chuỗi frame hoạt ảnh Smooth HD của 3 Anh hùng, Quái vật, Boss, NPC
│   │   ├── Sprites/                       # Icon Vũ khí, Kỹ năng, Hiệu ứng đạn/chiêu thức (VFX), Banner & Background
│   │   ├── Maps/                          # Gạch nền bản đồ và chướng ngại vật tự nhiên của 3 Màn chơi
│   │   └── Audio/                         # 5 bản nhạc nền (BGM) và 16 hiệu ứng âm thanh chiến đấu (SFX)
│   └── Scenes/
│       ├── MainMenuScene.unity            # Scene Menu chính, Chọn Tướng / Màn chơi & Cửa hàng (không có nền màn chơi)
│       ├── Stage1_ForestScene.unity       # Scene riêng Màn 1: Khu Rừng Astral (Tilemap, Vật cản rừng, Mercy & HUD)
│       ├── Stage2_CastleScene.unity       # Scene riêng Màn 2: Lâu Đài Bóng Tối (Tilemap, Vật cản lâu đài, Inirius & HUD)
│       ├── Stage3_HellGateScene.unity     # Scene riêng Màn 3: Cổng Địa Ngục (Tilemap, Vật cản dung nham, Eni & HUD)
│       └── GameOverScene.unity            # Scene riêng Thất Bại (Game Over): Tổng kết sát thương, Chơi lại / Thương gia / Menu
├── ProjectSettings/                       # Cấu hình dự án Unity 6 (URP 2D)
└── Packages/                              # Cấu hình gói thư viện Unity
```

---

## 🚀 8. Hướng dẫn Mở, Kéo Thả Thiết Kế & Chạy Game trong Unity Editor

1. **Mở Dự án**:
   - Mở **Unity Hub** $\rightarrow$ bấm **Add** $\rightarrow$ chọn thư mục gốc của dự án `Game` $\rightarrow$ mở bằng phiên bản **Unity `6000.6.2f1`** (hoặc Unity 6 LTS tương đương).
2. **Thiết kế Kéo Thả Trực quan (Drag & Drop Workflow)**:
   - **Vẽ Bản đồ bằng Cọ Tilemap**: Mở từng Scene màn chơi riêng (`Stage1_ForestScene`, `Stage2_CastleScene`, hoặc `Stage3_HellGateScene`), vào menu **`Window` $\rightarrow$ `2D` $\rightarrow$ `Tile Palette`**, chọn bảng màu `GrindAndGlory_TerrainPalette` để tô/xóa gạch nền (`Tilemap_Ground`) hoặc đường mòn (`Tilemap_Path`).
   - **Kéo thả Cây cối / Đá tảng / Chướng ngại vật**: Mở thư mục `Assets/Prefabs/Obstacles/`, kéo bất kỳ `Prop_*.prefab` nào thả vào `ObstaclesContainer` trên từng Stage Scene (hoặc dùng `Ctrl+D` nhân bản, phím `W` di chuyển, `Delete` xóa). Vật cản tự động tính thứ tự che khuất trước/sau nhân vật (`Y-Sorting`) và vòng va chạm xanh lá!
   - **Kéo thả Quái vật / Boss / Vật phẩm để Test**: Mở `Assets/Prefabs/Monsters/` hoặc `Assets/Prefabs/Drops/`, kéo thả thẳng `Mob_*.prefab` / `Boss_*.prefab` vào `Stage1_ForestScene` / `Stage2_CastleScene` / `Stage3_HellGateScene` rồi bấm **Play (▶)** — game giữ nguyên vị trí quái bạn vừa đặt!
   - **Chỉnh sửa Giao diện UI**: Mở `Canvas_GrindAndGloryUI` trong cửa sổ **Hierarchy**, bật/tắt từng `Panel_*` (hoặc chọn `GrindAndGlory_GameSystem` bấm các nút xem trước trên **Inspector**) để kéo thả vị trí Nút bấm, Thanh máu, Cỡ chữ, Màu sắc.
   - **Chỉnh sửa Chỉ số Cân bằng Game**: Click vào các file `.asset` trong `Assets/Data/Heroes`, `Weapons`, `Monsters`, `Stages` để đổi trực tiếp Máu, Sát thương, Tốc chạy, Hồi chiêu ngay trên **Inspector** mà không cần sửa code.
3. **Thiết lập khung hình Game sắc nét nhất**:
   - Trong tab **Game**, chọn tỷ lệ khung hình **`Full HD (1920x1080)`** (hoặc `Free Aspect`) và để thanh trượt **`Scale = 1x`**.
4. **Chạy Kiểm thử Tự động (20 Test Cases) hoặc Xuất file `.EXE`**:
   - Vào menu **`Grind and Glory` $\rightarrow$ `1. Chạy Kiểm thử Tự động 20 Test Cases`** để xuất báo cáo kiểm thử ra file `TestResults_Summary.txt`.
   - Vào menu **`Grind and Glory` $\rightarrow$ `3. Đóng gói File Chạy .EXE (Build Windows Standalone)`** để đóng gói bộ cài đặt độc lập tại thư mục `Build_Windows/GrindAndGlory.exe`.
