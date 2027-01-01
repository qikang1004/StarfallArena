# Starfall Arena Mobile · 0.5.4

Unity 2022.3.62f3c1 · Android · Landscape · Offline, one player against one AI opponent. The [browser demo](../README.md) has its own rules.

中文设计文档 · [V3 跑步动作与测试包](#v3-runs) · [P0 实测](#p0-android) · [英雄、技能与商店设计手册](docs/GAME_DESIGN.md) · [整局基线、调平记录与原型模板](docs/BALANCE.md) · [下一阶段优化计划](docs/OPTIMIZATION_ROADMAP.md) · [Git 协作任务](docs/agent-collab/README.md)

## Install and play

The test APK is `output/mobile/StarfallArena.apk` (package `com.starfallarena.mobile`, version 0.5.4, version code 10, ARM64, minimum API 23, target API 35). The Android Debug signature is for local testing. Open the file on an Android device or use ADB from the repository root. If several devices are connected, specify the test device with `adb -s SERIAL install -r output/mobile/StarfallArena.apk`.

```powershell
adb devices -l
adb install -r output/mobile/StarfallArena.apk
```

1. Open **选择英雄** below the shop. Pick a portrait to read the passive and abilities. Tap **对手** to cycle through six opponents. The default is 星宝 against 焰角, who uses the Starbud kit. Confirming a selection resets the match, including purchases. Back keeps the original match.
2. Spend the starting 500 gold in **商店**. Shopping pauses the simulation. Move, attack, cast, begin charging or recall to start the clock. Hold the left stick to move while your other thumb aims. Tap an enemy to pursue it or hold the crossed swords to attack.
3. Push any of the three lanes, break a tower to unlock the enemy crystal and destroy the crystal to win. Death sends the hero back to base after seven seconds. **重新开始** and **再来一局** keep both picks. **换人重开** and **更换英雄** reopen selection.

## Skills 2.0

| Hero | What to try |
| --- | --- |
| 星宝 · Starbud | Place W on the path of Q to detonate the anchor. Save anchors for a stronger R finale. At three stacks Q bounces once more. Tap E again to return through the gate. |
| 炽尾 · Ember | Close with E and attack the burning target. Turn during the three Q strikes. Time W against a hero hit to counter. At 100 fury the next skill is stronger. R leaves a burning trail. |
| 澜音 · Tide | Q seeks a nearby enemy hero. Place W to heal allies and slow enemies. E and R pull harder through water. Three stacks empower the next cast. |
| 逐风 · Gale | Land four basic attacks to empower the next shot. Hold Q for up to 1.4 seconds, then release to pierce enemies. Tap W and pick an enemy. Roll with E and attack within four seconds for a second arrow. Tap R and drag on the battlefield to place five volleys. |
| 岩芽 · Moss | Knock enemies back with Q, drag W to place a wall and root with E. R jumps into a stone enclosure. Break a segment to escape. Time out of combat restores health. |
| 夜刃 · Dusk | Aim Q through a target on both passes. W leaves a moving decoy. E swaps with it or dashes and leaves a short-lived shadow for a free swap. R hunts a marked or injured enemy hero. Attack at three marks to exploit the weakness. |

Most skills aim automatically on tap. Drag a directional skill to override the heading, or drag a ground skill to set its centre. A movement flick starts at 24 HUD units, other drags at 18. Continuing past the aim ring keeps the cast active. Release inside the upper-right **×** to cancel. Move back out to resume aiming. Self casts, return jumps and swaps keep their fixed targets.

Gale W and R wait for a second touch after a tap. Tap the same button or **×** to back out, or drag directly from the skill button to aim in one gesture. W speeds up attacks against the marked enemy. R follows that mark while it stays inside the outer ring. The inner ring shows the next impact. E follows the movement stick. With the stick at rest, tap E to roll backwards or flick E to choose a direction.

For Gale W and Dusk R, you can also hold the skill and tap a target with the other finger. Releasing in place checks only that target. If it is out of range, dead or ineligible, the cast costs no mana and starts no cooldown.

## Implementation

- [HeroRoster.cs](Assets/Scripts/Core/HeroRoster.cs) holds the 24 skill configurations. [HeroAbilities.cs](Assets/Scripts/Core/HeroAbilities.cs) validates casts. Six hero executors share [hit and control rules](Assets/Scripts/Core/SkillExecutor.cs), [timed effects](Assets/Scripts/Core/SkillEffects.cs) and [summon and wall handling](Assets/Scripts/Core/Summons.cs). [HeroAI.cs](Assets/Scripts/Core/HeroAI.cs) chooses actions from combat state.
- The simulation runs at 30 Hz. The HUD and 2.5D view read the simulation, including the first collision, moving mark, charge, gate, walls and summon lifetimes. `SkillRaycaster` preserves a flick's origin when a touch begins and ends in one frame. `HeroMotion` animates the paintings. `BattleEffects` draws active effects and brief hit cues through a reusable `SpellMesh`.
- [HeroAtlas.png](Assets/Resources/HeroAtlas.png) contains the project's model renders and portraits. [SkillAtlas.png](Assets/Resources/SkillAtlas.png) holds 30 original icons. Each row follows `HeroId`, with the passive then Q, W, E and R. See the [font license](Assets/Resources/FontLicense.txt) for the Chinese glyph subset.
- Gale’s [grip and arrow anchors](Assets/Scripts/View/GaleRig.cs) follow the painted bow through the draw, release and roll. The [wind effects](Assets/Scripts/View/BattleEffects.Gale.cs) share the combat mesh. The [simulation](Assets/Scripts/Core/GaleSkills.cs) controls the roll, the separate second hit and each rain impact. Each basic attack triggers one draw on launch, even if the enemy parries or both arrows hit.
- The 0.5.2 wind pass adds four original masks in [GaleWind.png](Assets/Art/GaleWind.png), generated by the editable [bake script](Tools/bake_gale_wind.py). [SpellMesh.cs](Assets/Scripts/View/SpellMesh.cs) writes brush UVs into the existing reusable mesh, while [Strokes.shader](Assets/Art/Strokes.shader) samples the masks with premultiplied alpha. The layers have separate jobs: charge flow, projectile body, mark wings, hit flash, and volley landing. They read the simulation's actual charge, mark, projectile and impact events.

## Gemini V2 手绘素材 · 0.5.4 / 10 历史基线

原画来自用户提供的 [GeminiAssets_V2](Assets/Art/GeminiAssets_V2/)，包含七个目录的 41 张 PNG 和额外封面 `Starlit Valley MOBA Battle.png`。未附独立再分发许可。原画仅用于离线处理。为避免 Unity 首次导入时在母图库内添加元数据，本次在排除该目录的工程副本中测试、录制和打包。游戏无需访问母图库。

在仓库根目录用已有的 Python、Pillow 和 NumPy 运行 `python mobile/Tools/bake_gemini_v2.py`。脚本只写入 [Resources](Assets/Resources/)，保留已有导入配置和 GUID。原图按格拆分前清除右下角 80 × 80 内孤立的标记，保留延伸进画面的肩部。透明图按预乘 Alpha 缩放，导入时扩展边缘颜色。独立重烘的 131 张 PNG 与对应元数据逐字节一致。

| Resources 子目录 | 新增 PNG | 运行时用途 |
| --- | ---: | --- |
| [EnvSprites](Assets/Resources/EnvSprites/) | 24 | 岩石、草丛、树木、左右镜像河岸、桥件和水生植物。相同图块共用网格和材质，以 55° 镜头下的根部深度排序。保留原桥面、地表和碰撞。 |
| [UnitSprites](Assets/Resources/UnitSprites/) | 9 | 蓝红远程兵和星潮兽的正、侧、背立绘。近战与远程兵分池复用。首领血条单独抬高，点选范围保持原值。 |
| [StructureParts](Assets/Resources/StructureParts/) | 20 | 两队星锚、中段与可镜像的岩墙端块、两队各四件塔和四件水晶。塔在生命低于一半时更换塔身，摧毁后保留遗迹，水晶破碎时隐藏浮晶与悬环。 |
| [RunCycles](Assets/Resources/RunCycles/) | 36 | 星宝和逐风每个视角各六帧。沿实际位移每 0.34 单位换一帧，停步后恢复待机。逐风蓄力行走时用原弓握点和步态。其余角色沿用原动作。 |
| [VFX](Assets/Resources/VFX/) | 29 | 黑底转亮度透明度的 28 枚独立笔刷和一张 2048 × 1024 图集。弹体、尾迹、爆发和碎片复用战斗网格，沿用模拟事件的时点与范围。 |
| [Portraits](Assets/Resources/Portraits/) | 7 | 圆形头像用于主界面、小地图、选人和结算。红方星宝沿用焰角外观和星宝技能，仍有六组可选技能。 |
| [ShopIcons](Assets/Resources/ShopIcons/) | 5 | 按剑、书、宝石、靴、护符顺序用于商店和已购装备，第六格为空。 |
| [Loading](Assets/Resources/Loading/) | 1 | 首次进入对局时全屏显示封面，保持宽高比并居中裁切，战场就绪后淡出并释放。重开不重复展示。 |

设置 `STARFALL_RECORD=1` 并执行下方构建测试。地图机位在 `output/unit-review/`，两名英雄的三视角录帧在 `output/multiview/runs/`，岩墙和封面在 `output/gemini-v2-integration/`。本次交付将双画幅、连续帧、技能慢放与前后对比汇集在仓库根目录的 `output/gemini-v2-integration/index.html`，可离线打开。

CoreHarness、EditMode 12/12、PlayMode 61/61 通过。下表使用同机位、同一时点的中桥 R 瞄准画面，含 HUD。Unity 编辑器 D3D11 预热三帧后记录五帧，真机帧时间和 GC 尚未测量。

| 画幅 | 绘制调用 | 处理顶点 |
| --- | ---: | ---: |
| 2340 × 1080 | 69 → 100 | 54,128 → 25,820 |
| 1024 × 768 | 65 → 94 | 54,030 → 25,714 |

Android Debug 签名的 ARM64 测试包从 32,975,754 增至 44,453,059 字节。API 36 项目模拟器 `starfall_combat` 覆盖安装后，设备 APK 的 SHA-256 与交付包一致。2340 × 1080 冷启动封面、商店、选角、逐风 Q、暂停和重开通过，暂停两帧逐像素一致。实录与检查记录在 `output/gemini-v2-integration/android/` 和 `verification/`。实机仍需复核团战笔刷叠加、跑停转换、河岸接缝和不同屏幕的封面取景。

## 接入前的对局立绘与遮挡 · 0.5.4 / 10 基线

场景沿用 55° 正交镜头。[ArenaArt](Assets/Scripts/View/ArenaArt.cs) 把原画放在独立的 `Body` 四边形上。根节点仍是模拟位置、血条、点选和脚底阴影的共同锚点。立绘可以原地镜像、呼吸、抬脚、前冲和淡出。逐风翻滚时绕腰部旋转，弓上的蓄力箭由现有战斗特效网格绘制。暂停冻结动作，复活和小兵复用时清除上一次的状态。

| 资产 | 来源、用途与导入 |
| --- | --- |
| [UnitSprites](Assets/Resources/UnitSprites/) | 用户提供的 34 张 512 × 512 RGBA 立绘，含 10 组正面、侧面、背面和 4 张建筑图，仅用于本项目，未附单独再分发许可。Android 使用 ETC2 RGBA8、Clamp、三线性 mip 和 Alpha Is Transparency。 |
| `hero_starbud`、`hero_flamehorn`、`hero_ember`、`hero_gale`、`hero_tide`、`hero_moss`、`hero_dusk` | 六名可选英雄与红方星宝专属焰角外观。其他英雄在两队共用原画，脚环和血条区分阵营。选角和头像沿用 [HeroAtlas](Assets/Resources/HeroAtlas.png)。 |
| `minion_blue`、`minion_red`、`creep_mushroom` | 双方小兵与中立野怪。普通营地和河道首领共用蘑菇图，各自保持原有脚影大小。 |
| `tower_blue`、`tower_red`、`core_blue`、`core_red` | 对局内的防御塔和基地，基座前沿对齐原有投影。独立环境包保留原三维预制体。 |
| [Starfall/Sprite25D](Assets/Art/Starfall_Sprite25D.shader) | 项目原创。使用[共享模板](Assets/Art/Starfall_Sprite25D.mat)，每局每张原画复用一份材质，退出时释放。单通道预乘 Alpha 混合，空像素丢弃，保留深度测试和写入。仅在闪白、强化或淡出时覆盖材质属性。 |
| [UnitFootRings](Assets/Art/RefSupplement/UnitFootRings_1024x1024.png) | 沿用用户提供的脚环与接触影图集、原半径和透明度。蓝红环标队伍，金环标锁定目标与逐风强化射击。 |

[中桥录制](Assets/Tests/PlayMode/TouchMatch.Garden.cs) 固定于对局 1.40 秒，星宝瞄准 R，包含 HUD。对照组使用 `a9713bb` 的原渲染，已含 14 张 Resources 原画。Unity 编辑器 D3D11 单相机预热三帧后，五帧 UnityStats 读数一致。

| 画幅 | Draw Calls | 处理顶点 |
| --- | ---: | ---: |
| 2340 × 1080 | 108 → 68 | 86,802 → 54,128 |
| 1024 × 768 | 106 → 64 | 81,304 → 54,030 |

同配置重建的 Android Debug 签名 ARM64 测试包由 30,900,453 增至 31,064,555 字节。CoreHarness、EditMode 8/8 和 PlayMode 51/51 通过。522 张战斗与动作帧未检出错误洋红。录制输出位于 `output/unit-review/`，包含 `battle-*`、`bridge-*`、`base-*`、`river-*`、`depth/` 和 `motion/`。前后对比图与本次测量记录位于 `output/sprite25d/`。在 API 36 模拟器 `starfall_combat` 上核对了安装包 SHA-256，并验证选角、夜刃 Q、暂停和重开。实体设备的团战帧时间、GC 和连续重开内存尚未测量。

### 中桥立绘与技能分层

七张英雄立绘沿原脚底支点放大 13.3%–17.2%，逐风的弓握点随立绘缩放。血条和头顶标记单独抬高，点选高度不变。两队小兵均保持 1.10 的卡片宽度，红方小兵的三个视角均使用 `_Tint = (1.12, 1, 0.96, 1)`，着色器为亮部保留过渡。

[BattleView](Assets/Scripts/View/BattleView.cs) 让瞄准线和地面范围共用队列 2992，位于脚环 2990 与立绘 2995 之间。[SpellMesh](Assets/Scripts/View/SpellMesh.cs) 的两个子网格共用顶点，受击、挥砍、落星和箭雨保留在 3000。以 `2f39a01` 为基线，同一中桥录制的绘制调用在手机上由 68 增至 69，在平板上由 64 增至 65，顶点数均不变。录制时可对照 `output/unit-review/depth/guide.png` 和 `combat.png` 检查同一条线在两个队列中的遮挡。

### 三视角与八方向

[SpritePose](Assets/Scripts/View/HeroMotion.cs) 按地面方向的归一化 Z 分量选图。初次朝向以 ±0.42 分界，之后从侧面转向背面或正面需要绝对值超过 0.50，回到侧面需要降至 0.34。接近竖直时保留上次左右朝向。瞄准、蓄力和出手优先于走位，停步保留最后朝向。松手时用模拟位置差过滤预测位置回退。

[ArenaArt](Assets/Scripts/View/ArenaArt.cs) 按每张图的脚心生成共享网格。正面沿用原图朝向，`_side` 和 `_back` 均朝右。每个单位只有一个立绘渲染器，切换时复用已加载的材质和网格。逐风的弓握点随当前视角和镜像更新。四张补充图集保留在 `Art/RefSupplement` 供参考，运行时只加载切片。

设置 `STARFALL_RECORD=1` 后运行下方测试命令。[方向测试](Assets/Tests/PlayMode/TouchMatch.Directions.cs) 在 `output/multiview/{Starbud,Gale}/walk` 记录连续移动帧，在 `aim` 记录反向移动中的八方向瞄准，在 `output/multiview/charge` 记录逐风满蓄力的六种画面。中桥相同帧的绘制调用保持长屏 69 次、平板 65 次。

## 中桥与三路战场 · 0.5.4 地图基线

[补充原图](Assets/Art/RefSupplement/) 由用户提供，用于本项目，未附单独再分发许可。沿用 `gpt-image/Vibrant Fantasy MOBA Battlefield.png` 的暖米石路、碧蓝河心、深青岸影与金色桥饰。保留 55° 正交镜头、三路兵线、营地、塔、基地和出生点。只有下表中的两张水面图与两张插片图集随 [地表](Assets/Art/GardenFloor.png) 加载。

| 素材 | 处理与用途 |
| --- | --- |
| 01_ground 初版、v2 | [烘焙脚本](Tools/bake_garden.py) 从初版截取石路和圆形镶嵌，按世界坐标重排。v2 提取草地笔触，路肩由苔藓过渡到泥土。 |
| 02_foliage_canopy、03_riverbank_modules 两版 | 保留原图及 GUID。已移除地表上的树冠与整块河岸贴片。 |
| 04_ground_decal_atlas | 按 4 × 4 切分，取草叶、碎石、泥土和水纹。固定随机种子，贴花避开主路。 |
| ContactShadowAO、PropTrimAtlas | 仅烘焙。四格冷影覆盖桥下、塔脚、石缝与林缘，只乘入 RGB。第三条木纹旋转后按 13 块桥板分别采样，保留金属镶边与原有局部投影。 |
| WaterAlbedo、WaterCausticsMask | [Starfall.shader](Assets/Art/Starfall.shader) 在水域采样可平铺水色与两层错速焦散。仅使用 `_StarfallRiverTime` 驱动，暂停时冻结。Android 使用 1024² ETC2 RGB 和线性 EAC R。 |
| FoliageAtlas、RiverPropsAtlas | [林缘与河岸](Assets/Scripts/View/ArenaArt.River.cs) 按 2048² 原图的可见边界生成 UV。Android 导入为 1024² ETC2 RGBA8。两个缓存网格分别复用 [植被材质](Assets/Resources/GardenFoliage.mat) 和 [河岸材质](Assets/Resources/GardenRiverProps.mat)，共用 [剪裁着色器](Assets/Art/GardenCutout.shader)。低矮地被压到脚下，松树冠按树干位置计算深度。 |

在仓库根目录运行 `python mobile/Tools/bake_garden.py` 可重建地表，沿用 Pillow 和 NumPy。替换原图时先核对裁框、透明间隙及路面采样区，再跑下方测试。源图中路塔位有偏移，整图覆盖会让塔座与模型错位。地表 Alpha 是水面遮罩，63 表示完整流动，255 表示干地。不要勾选 Alpha Is Transparency。

本次 CoreHarness、EditMode 7/7 和 PlayMode 46/46 通过。[MatchRules](Assets/Tests/EditMode/MatchRules.cs) 检查 GUID、上下各 256 像素的边缘扩展、三桥干区、河心、河道营地、运行时引用与导入格式。战场贴图按 APK 内 Texture2D 数据统计，包含 mip，未计 ZIP 二次压缩。

| 项目 | 更新前 | 更新后 |
| --- | ---: | ---: |
| 地表 ETC2 RGBA8 | 5,592,432 B | 5,592,432 B |
| 两张水面贴图 | 0 | 1,398,128 B |
| 两张透明图集 | 0 | 2,796,256 B |
| 战场贴图合计 | 5,592,432 B | 9,786,816 B |
| 调试签名 APK | 26,504,653 B | 28,872,787 B |

本地对比图和落星录制见 `output/bridge-review/final/`。本次测试包沿用 0.5.4 和版本码 10，SHA-256 为 `1DF54B3E4AF7B352A4CAF2AA03B966641D4F9DF8A9F2B17777804A8B76F6D4E6`。

项目模拟器 `starfall_combat`（API 36，2340 × 1080）已覆盖安装，APK 摘要一致。星宝开局、切换夜刃、Q 施法、暂停和重开通过。两张暂停截图逐字节一致，见 `output/bridge-review/device.log`。16∶9、4∶3 和长屏对照图由编辑器生成。实体设备的帧时间、GC 和连续重开内存仍待测。

## Garden and heroes · 0.5.3

The fixed 55° camera looks down on a cool green garden. Warm stone roads cross a turquoise stream at three brass-inlaid bridges. Ivory highlights, deeper blue shadows and stronger weapon silhouettes keep the heroes distinct. The six playable kits and the red Starbud rival retain their collision sizes and combat rules.

| Original project asset | Source and use |
| --- | --- |
| [GardenFloor.png](Assets/Art/GardenFloor.png) | [bake_garden.py](Tools/bake_garden.py) paints a 2048 × 1536 field at 32 pixels per world unit. It extends the edge rows by 256 pixels at each end for a 2048 × 2048 ETC2 RGBA8 texture. The centre maps to world (0, 0) and north points up. RGB stores the terrain. Lower alpha selects moving water. Each painted highlight stays inside the river mask. [Starfall.shader](Assets/Art/Starfall.shader) projects contact shadows onto that same surface. |
| Garden props and summons | [ArenaArt.cs](Assets/Scripts/View/ArenaArt.cs) assembles the map and caches meshes across restarts. [ArenaArt.Heroes.cs](Assets/Scripts/View/ArenaArt.Heroes.cs) builds the anchor, wall and shadow double. The environment kit below supplies bridges and river gardens. |
| [HeroAtlas.png](Assets/Resources/HeroAtlas.png) | [bake_hero_atlas.py](Tools/bake_hero_atlas.py) packs the recorded Unity models into six selection previews and five round portraits. Starbud keeps the original small HUD icon. The rival uses the horned red model in battle. |
| Impact, starfall and slash | [BattleEffects.cs](Assets/Scripts/View/BattleEffects.cs) and [BattleEffects.Fields.cs](Assets/Scripts/View/BattleEffects.Fields.cs) reuse the Gale masks, effect buffer and combat mesh. The bright contact, travelling arc and falling sparks have separate lifetimes. Each landing reads its centre and radius from the simulation. |

The project uses the generated textures directly at build time. To repaint terrain run `python mobile/Tools/bake_garden.py` from the repository root. After recording the PlayMode tests below, run `python mobile/Tools/bake_hero_atlas.py` to refresh the portraits and rebuild the APK. The offline tools use Pillow and NumPy. Preserve the texture metadata and update the painted routes if the lane, camp or bridge coordinates change.

## 星辉峡谷环境资产 · URP 14

在 Unity 的 [Assets/Art/Environment](Assets/Art/Environment/) 中将预制体直接拖入场景。以 Y 为上轴，正面朝 −Z，根节点位于地面中心。晶灯木桥沿 X 轴跨河，桥脚向下延伸，放置时让根节点与通行面等高。预制体只负责显示，不包含碰撞器、战斗脚本或寻路障碍。

| 预制体 ID | 外形与用途 | 每件三角形数 | 用户提供的参考图 |
| --- | --- | ---: | --- |
| BlueTower / RedTower | 单环、金色星扣与下垂旗饰，三路防御塔 | 1,538 | Astral Crystal Tower / Fantasy Crystal Turret |
| BlueCore / RedCore | 双环、翼状底座与四枚副晶，双方基地 | 2,258 | 两款塔图衍生造型 |
| CrystalBridge | 13 块木板、菱形蓝晶嵌饰和四角晶灯 | 1,220 | Ornate Crystal Bridge |
| GardenBush | 折叶、浅黄花与蓝紫花苞，草地边缘 | 610 | Cartoon Garden Bush |
| MossRock | 苔盖、风化石面与小晶簇，野区石组 | 367 | Stylized Mossy Rock |
| CrystalRiverbank | 河沿层石、蓝晶与小叶丛 | 539 | Rocky Riverbank Crystal Showcase |

该组为按委托制作的原创网格与程序绘制的桥面纹样。`gpt-image/` 的 9 张 PNG 去重后有 7 张，战场全景 Vibrant Fantasy MOBA Battlefield 用于对照色区与中路构图。参考原图没有打入资产包，未附单独的再分发许可。沿用 55° 正交镜头、冷色石影、暖金包边和红蓝阵营色。

[晶塔与水晶](Assets/Scripts/View/ArenaArt.Crystals.cs) 和 [桥与植被](Assets/Scripts/View/ArenaArt.Garden.cs) 提供独立网格。对局把静态装饰写入现有分区，塔和基地只保留网格接触阴影，主体由立绘绘制。场景网格共用 [Starfall.mat](Assets/Art/Starfall.mat)。顶点色的 Alpha 值 0 用于地面与阴影，64 用于桥板局部投影，255 用于实体。桥面取自 GardenFloor，换用通用材质会丢失这些效果。桥板依赖模型空间坐标，独立摆放请保留默认的非静态合批设置。

修改生成代码后，在 Unity 的 **Starfall → Environment** 菜单选择 **Rebuild prefabs**，或选择 **Export unitypackage** 重建并导出到 `output/mobile/StarfallEnvironment.unitypackage`。这两个操作会覆盖生成的网格与同名预制体，定制时请先建预制体变体。独立包包含 8 个预制体、8 个网格、共享材质及其着色器、地表与水面贴图依赖。场景中的插片由对局运行时单独生成。目标项目需启用 URP。编辑器工具保留在[本项目](Assets/Editor/GardenAssets.cs)。在已有本项目资产的工程导入前请核对同名资源。

本轮替换了几何荷叶，减少了散落的草叶。含地表的静态网格从 36 增至 38，顶点从 118,734 增至 121,254。统计不含英雄、兵、建筑与技能。开启下方录制后，`output/environment/views/` 含每件模型的 4 个角度。`output/garden/middle-*.png` 是中桥固定机位，`aim-*.png` 是带 HUD 的 R 瞄准画面。分别录制 1280 × 720、1024 × 768 和 1560 × 720，`control/` 提供同帧关闭两个插片网格的对照图。

## Build and checks

Run from the repository root. The script uses the Tuanjie Unity editor at `D:\Program Files\cowork\2022.3.62f3c1\Editor\Unity.exe` and its Android SDK, NDK and OpenJDK modules. Pass `-Editor` to use another installation. Close any other Unity instance using this project.

```powershell
dotnet run --project mobile/CoreHarness/CoreHarness.csproj -c Release
$env:STARFALL_RECORD='1'
powershell.exe -NoProfile -File mobile/build-android.ps1 -Test
Remove-Item Env:STARFALL_RECORD
```

The first command runs only the portable simulation. The build script repeats it, runs EditMode and PlayMode sequentially, builds the APK and checks its signature, alignment, package name and ARM64 ABI. Recording is optional. Reports are in `output/EditMode.xml`, `output/PlayMode.xml` and `output/android-build.log`. Phone and tablet views are in `output/mobile-1560.png`, `output/mobile-1200.png` and `output/gale/hud-*.png`. Recording adds 16 frames per hero under `output/heroes/`, 96 Starbud frames under `output/combat/`, and the posed paintings and 100 Gale combat frames under `output/gale/`. The 0.5.2 pass also records the 100-frame wind sequence, the overlap scene and Android touch states under `output/gale-vfx/`. Local APKs and previews stay out of Git.

Recording also exports the arena, base, river and 140 consecutive close-up frames under `output/garden/`. The seven isolated hero renders are in `output/heroes/`. The water clock stops on pause. The scene tests check shared map and model meshes, all four starfall boundaries on empty ground, and cancellation against a replay without a bow draw. The floor adds one mesh and one compressed texture.

### Original 0.5.3 verification before the environment kit

In 0.5.3 the simulation harness, 4 EditMode tests and 46 PlayMode tests passed. All 12 scripted match records matched 0.5.2. The 432 recorded combat frames cover the six heroes, Gale’s volley and the four starfall impacts. The static scenery uses 36 meshes including the floor, up from 35. The Android package contains 5.33 MiB of ground texture data including all mip levels. An earlier rectangular import used 16 MiB despite the compression setting. [AndroidPackage.cs](Assets/Editor/AndroidPackage.cs) reports the packed size and warns if it reaches the size of an uncompressed RGBA32 image.

Local previews in `output/mobile/` include `Garden-0.5.3.png`, `Garden-map-0.5.3.png`, `Garden-compare-0.5.3.png`, `Garden-heroes-0.5.3.gif` (six heroes at half speed) and `Garden-skills-0.5.3.gif` (Starbud at gameplay speed).

The signed test APK matched the installed package on the API 36 emulator at 2340 × 1080. The checks covered Starbud at launch, the hero menu and two rounds of casting Dusk’s Q, pausing and restarting. The mark counter reached 2/3 and reset to 0/3. Captures are in `output/mobile/Garden-Android-0.5.3.png`. SHA-256 for this build is `C5EC1D97BDA6F552CA7C7794429659348017FB98D76D665AFCA116AC4DF8EBDA`.

## Remaining validation

An API 36 emulator uses ARM64 translation and software graphics. Measure cold start, two-thumb feel, latency, frame times, GC and repeated-restart memory on a physical phone and tablet. A store release needs a separate release signature. Current tests cover offline Android play.

<a id="p0-android"></a>
## 2027-01-01 · P0 移动普攻、商店与落点实测

以 `28d113f` 加当前工作区改动生成本地测试包，沿用 0.5.4 / 10。可在开局买书、关店、移动中点按或按住普攻，随后观察中桥双方的下一击。沿用现有角色、五件装备、价格、技能数值与 AI。三路 AI 仅做[独立实验](docs/agent-collab/06-lanes.md#l1-trial)。

| 项目 | 操作和结果 |
| --- | --- |
| 普攻 | 每 0.1 秒分别用 3、6、12 个等长渲染帧或 1/60、1/60、1/15 秒推进。星宝移动长按在不均匀帧的第三击由 60 步回到 59 步，四组均为 9、33、59、83、107、131 步。站定首击仍为第 7 步。逐风站定和移动首击均为第 3 步。四组目标、伤害、吸收、最终双方血量与位置一致。移动中按下又松开跨不到一步时只尝试一次。 |
| 商店 | 开局买书后剩 80 金币，剑卡保留 350 原价并显示「再得 270 金币」。购买前与扣款时共用核心判断。满栏、限购、差 1 金币、恰好够买、阵亡和重开均有测试。 |
| 落点 | 最后画下一击的地面亮边，敌方另有向内箭纹。星宝 4 次、逐风 5 次逐一核对事件、位置与半径。保留河心蓄力、岸边岩墙、空地、双方互换和取消的长屏与平板画面，共 386 对样本。 |

**画面对照。** 在首击前 5 张采样图中，每张沿星宝预警圈均匀取 360 个方向，比较亮边峰值与内外邻域的加权 RGB 亮度均值。差值大于 50（0–255）的方向占比，长屏蓝方 45.4% → 55.2%、红方 44.3% → 50.5%，平板蓝方 40.8% → 51.6%、红方 39.1% → 45.7%。该指标只衡量局部亮度。编辑器 D3D11 中桥 1.40 秒 R 瞄准对照，长屏均为 100 次绘制、25,820 顶点，平板均为 94 次、25,714 顶点。技能叠加时效果网格最高 3,145 顶点。浏览器截图预览只返回占位符，采用像素、事件和布局断言自查，尚无真人辨识率。

**构建与复测。** 按[独立工程步骤](docs/agent-collab/00-validation.md)排除母图库并同步脚本，以 `STARFALL_RECORD=1` 运行 `powershell.exe -NoProfile -ExecutionPolicy Bypass -File mobile/build-android.ps1 -Test`。Unity 2022.3.62f3c1 的 EditMode 12/12、PlayMode 68/68 通过，构建 0 错误。保留 SDK XML 版本、无图形构建环境探针和两条 META-INF 签名提示。仓库 CoreHarness 另跑双方各三路首塔解锁、12 场双向整局、36 场 AI 放置、240 次死亡复活及[出装复验](docs/BALANCE.md#b1-results)。纯 C# 验证入口不进入游戏包。

**安装。** `output/mobile/StarfallArena.apk` 共 44,453,676 字节，SHA-256 为 `22B3C59A79B9BA876636601F58BAF89187F8C5816BC8E30432281DBB240EE465`。Android Debug v1/v2、4 字节对齐、包名和 ARM64 核验通过。项目模拟器 starfall_combat（API 36、2340 × 1080、x86_64 转译、软件图形）覆盖安装摘要一致。冷启动、开店买书、拒绝买剑、换人重置、逐风 Q、暂停与重开通过。两帧暂停截图逐字节一致，应用进程未检出 Unity 或 AndroidRuntime 错误。双指操作由 PlayMode 覆盖。实体设备帧时间、GC、触控和多次重开内存未测。

本机打开 `output/p0-28d113f/index.html` 可切换画幅、场景和原图。同目录含 `build.log`、`android-final.log`、`verified-frames.txt`、`contrast.txt` 和 `output/` 下的 XML。录帧、安装包与日志均不进入 Git。

<a id="v3-runs"></a>
## 2027-01-01 · V3 英雄跑步动作

在选择英雄时试用炽尾、澜音、岩芽或夜刃。对手选择焰角即可看红方星宝的动作。每种外观都有正面、侧面、背面各六帧。原有星宝、逐风的 36 帧保留。每移动 0.34 个世界单位切换一次姿势，停止后恢复原立绘。逐风蓄力与翻滚仍使用原有专用动作。没有修改伤害、技能、选中范围、AI 或商品。

**来源与复现**　基线 `1b9ffa4`，使用项目提供的 [Gemini V3 原图](Assets/Art/GeminiAssets_V3/README.md)，仅限本项目内部使用。运行 `python -B mobile/Tools/bake_gemini_v3.py` 生成 [90 张切片和对应导入配置](Assets/Resources/RunCycles/)。脚本复用 [V2](Tools/bake_gemini_v2.py) 的透明缩放、对齐和导入模板。[采用清单](docs/agent-collab/05-asset-prompts.md#v3)包括轴心、留白、镜像规则与两项仅作离线对照的候选。V2 和 V3 的 221 张派生图独立重烘均与工作区逐字节一致。

**验收**　按 [QA 独立工程步骤](docs/agent-collab/00-validation.md) 排除两套母图，设置 `STARFALL_RECORD=1` 运行 `powershell.exe -NoProfile -File mobile/build-android.ps1 -Test`。EditMode 12/12、PlayMode 69/69。12 局固定输入的胜负、破塔与结算时间和 P0 一致。36 场 AI 组合、240 次死亡复活和小兵伤害回归通过。

- 七种外观录制 630 张连续帧。新增的 15 组方向各识别到六种姿势。逐组平均投影高度为待机的 97.2% 至 100.9%。另检查 12 张长屏与平板侧跑图、386 张技能画面和八张商店图。中桥同机位绘制调用和顶点保持在长屏 100 / 25,820、平板 94 / 25,714。
- 包内新增纹理为 256 × 256、ETC2 RGBA8、9 级 mip，原 36 帧保留 512 × 512。每种新增外观的 18 张纹理数据合计 1,573,344 字节，进程总内存和真实 GPU 驻留量待测。只为出场外观建立跑步材质，每组共用一个网格。
- 本地调试包 `output/mobile/StarfallArena.apk` 沿用 0.5.4 / 10，46,677,153 字节，比 P0 增加 2,223,477 字节。SHA-256 为 `E9F080CDD5A633CC301A74FBED855AE45B1116D99DDA9EA686C093E58B09957D`。Android Debug v1/v2、对齐、包名、ARM64 通过。构建零错误，保留 SDK XML 和无图形环境探针两条警告，以及签名工具的两项 META-INF 提示。

**模拟器**　API 36 的 `starfall_combat` 使用 x86_64 和 ARM64 转译，2340 × 1080。覆盖安装后核对 APK 摘要。购买法术之书后余额 80，攻击之剑因金币不足被拒绝。切换炽尾后商店恢复初始状态。分段拖动启动对局，Q 进入冷却。两次暂停截图逐字节相同，重开后的选角按钮、摇杆和 Q 区域与开局一致。应用进程未见 Unity 或 AndroidRuntime 错误。首轮两秒滑动未启动对局，日志有跳帧提示，未读到 Unity 图形后端。无法据此推断真机触控或帧率。

**回放**　本地打开 `output/gemini-v3/index.html` 查看三视角、双画幅和模拟器实录，可暂停、调速和逐帧查看。同目录保留 `frames.log`、`gait.log`、`packed.log`、`build.log`、`android-final.log` 及 `output/` 下的测试 XML。按像素、镜像配准、场景和浏览器交互复核。动作观感、两人独立辨识及实体设备上的触控、帧时间、GC 和连续重开内存待测。
