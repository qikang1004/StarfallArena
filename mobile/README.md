# Starfall Arena Mobile · 0.5.4

Unity 2022.3.62f3c1 · Android · Landscape · Offline, one player against one AI opponent. The [browser demo](../README.md) has its own rules.

中文设计文档 · [英雄、技能与商店设计手册](docs/GAME_DESIGN.md) · [整局基线、调平记录与原型模板](docs/BALANCE.md)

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
- The simulation runs at 30 Hz. The HUD and 3D view read the simulation, including the first collision, moving mark, charge, gate, walls and summon lifetimes. `SkillRaycaster` preserves a flick's origin when a touch begins and ends in one frame. `HeroMotion` animates the models. `BattleEffects` draws active effects and brief hit cues through a reusable `SpellMesh`.
- [HeroAtlas.png](Assets/Resources/HeroAtlas.png) contains the project's model renders and portraits. [SkillAtlas.png](Assets/Resources/SkillAtlas.png) holds 30 original icons. Each row follows `HeroId`, with the passive then Q, W, E and R. See the [font license](Assets/Resources/FontLicense.txt) for the Chinese glyph subset.
- Gale's [procedural meshes](Assets/Scripts/View/ArenaArt.Gale.cs), [bow rig](Assets/Scripts/View/GaleRig.cs), five icons and synthesized combat cues are original project assets. The [wind effects](Assets/Scripts/View/BattleEffects.Gale.cs) share the combat mesh. The [simulation](Assets/Scripts/Core/GaleSkills.cs) controls the roll, the separate second hit and each rain impact. Each basic attack triggers one draw on launch, even if the enemy parries or both arrows hit.
- The 0.5.2 wind pass adds four original masks in [GaleWind.png](Assets/Art/GaleWind.png), generated by the editable [bake script](Tools/bake_gale_wind.py). [SpellMesh.cs](Assets/Scripts/View/SpellMesh.cs) writes brush UVs into the existing reusable mesh, while [Strokes.shader](Assets/Art/Strokes.shader) samples the masks with premultiplied alpha. The layers have separate jobs: charge flow, projectile body, mark wings, hit flash, and volley landing. They read the simulation's actual charge, mark, projectile and impact events.

## 英雄、小兵、野怪与河面 · 0.5.4 / 10

沿用 `gpt-image/Vibrant Fantasy MOBA Battlefield.png` 的 55° 俯视构图和冷暖配色。与开工时的 `ecb1e2e` 相比，新增 1 个透明着色器和 1 份共享材质，运行时多引用 1 张已有的 1024² RGBA 图集。单位和脚底贴花合计使用 2 个着色器、3 份材质。未改关节、动作触发、模拟或碰撞。

| 资产 | 来源与用途 |
| --- | --- |
| [角色图集](Assets/Art/RefSupplement/) | 用户提供的 HeroesMain 与 HeroesAndMinions 用于取色和核对轮廓，两图不入包。[ArenaArt](Assets/Scripts/View/ArenaArt.cs) 把星芒杖和尖刺杖并入原手臂网格，调整小兵头兜、金边、冷暖刃口、红旗和蘑菇帽。[其他英雄](Assets/Scripts/View/ArenaArt.Heroes.cs) 与[逐风](Assets/Scripts/View/ArenaArt.Gale.cs) 沿用原关节与动作。 |
| [Starfall/Unit](Assets/Art/Starfall_Unit.shader) | 项目原创。六名英雄、焰角、小兵和野怪复用[冷色](Assets/Art/Starfall_Unit.mat)与[暖色](Assets/Art/Starfall_Unit_Red.mat)材质。反向外壳宽度 1.45 px，薄片跳过扩展。主通道加强暖光和冷青阴影，深色布料的高光弱于金属和亮刃。保留受击闪白。 |
| [脚底贴花](Assets/Resources/UnitFootRings.mat) | 用户提供的 [UnitFootRings](Assets/Art/RefSupplement/UnitFootRings_1024x1024.png) 按 2 × 2 分格，Android 使用 ETC2 RGBA8、Clamp 和 mip。四个缓存四边形共用[透明着色器](Assets/Art/UnitFootRings.shader)。蓝红环标队伍，金环标锁定目标与逐风强化射击，右下角阴影用于英雄、小兵和野怪。技能范围仍由 [BattleView](Assets/Scripts/View/BattleView.cs) 读取模拟参数。 |
| [HeroAtlas](Assets/Resources/HeroAtlas.png) | 录制后运行 `python mobile/Tools/bake_hero_atlas.py` 重烘六张选角预览及五张头像。保留原 GUID。 |
| [河面](Assets/Art/Starfall.shader) | 收窄岸边白沫和高亮焦散，微压河心水色。地表、Alpha 遮罩、地形材质和暂停时钟保持原状。 |

[中桥实录](Assets/Tests/PlayMode/TouchMatch.Garden.cs) 在 Unity 2022.3.62f3c1 编辑器中固定到对局 1.40 秒、星宝瞄准 R，包含 HUD。相机每帧手动绘制一次，预热三帧后读取五帧 UnityStats，读数一致。新增绘制包括野怪描边与独立接触影。下表为编辑器单相机数据，顶点含额外通道。

| 画幅 | Draw Calls | 处理顶点 |
| --- | ---: | ---: |
| 2340 × 1080 | 96 → 108 | 79,376 → 86,802 |
| 1024 × 768 | 94 → 106 | 73,878 → 81,304 |

CoreHarness、EditMode 7/7 与 PlayMode 49/49 通过。432 张连续帧均未检出错误洋红。长屏桥北、桥南两个固定水域的亮度第 95 百分位分别从 136 降至 133、138 降至 133。完整录制写入 `output/unit-review/battle-*.png`，本轮对照图、角色预览和统计保存在 `output/unit-look/`。

Android Debug 签名的 ARM64 测试包从 28,888,389 增至 29,604,248 字节，SHA-256 为 `F0C891C852F0A9FE4E44121A344A7934DAA2BA0F77E29681511DE7C22FAFF529`。项目模拟器 `starfall_combat`（API 36，2340 × 1080）安装摘要一致，已验证选角、夜刃 Q、暂停和重开。两张暂停截图逐字节一致，9 张截图没有错误洋红。记录见 `output/unit-look/device.log`。尚未在实体设备测量帧时间、GC 及连续重开内存。

## 中桥与三路战场 · 0.5.4 地图基线

[补充原图](Assets/Art/RefSupplement/) 由用户提供，用于本项目，未附单独再分发许可。沿用 `gpt-image/Vibrant Fantasy MOBA Battlefield.png` 的暖米石路、碧蓝河心、深青岸影与金色桥饰。保留 55° 正交镜头、三路兵线、营地、塔、基地和出生点。只有下表中的两张水面图与两张插片图集随 [地表](Assets/Art/GardenFloor.png) 加载。

| 素材 | 处理与用途 |
| --- | --- |
| 01_ground 初版、v2 | [烘焙脚本](Tools/bake_garden.py) 从初版截取石路和圆形镶嵌，按世界坐标重排。v2 提取草地笔触，路肩由苔藓过渡到泥土。 |
| 02_foliage_canopy、03_riverbank_modules 两版 | 保留原图及 GUID。已移除地表上的树冠与整块河岸贴片。 |
| 04_ground_decal_atlas | 按 4 × 4 切分，取草叶、碎石、泥土和水纹。固定随机种子，贴花避开主路。 |
| ContactShadowAO、PropTrimAtlas | 仅烘焙。四格冷影覆盖桥下、塔脚、石缝与林缘，只乘入 RGB。第三条木纹旋转后按 13 块桥板分别采样，保留金属镶边与原有局部投影。 |
| WaterAlbedo、WaterCausticsMask | [Starfall.shader](Assets/Art/Starfall.shader) 在水域采样可平铺水色与两层错速焦散。仅使用 `_StarfallRiverTime` 驱动，暂停时冻结。Android 使用 1024² ETC2 RGB 和线性 EAC R。 |
| FoliageAtlas、RiverPropsAtlas | [林缘与河岸](Assets/Scripts/View/ArenaArt.River.cs) 按 2048² 原图的可见边界生成 UV。Android 导入为 1024² ETC2 RGBA8。两个缓存网格分别复用 [植被材质](Assets/Resources/GardenFoliage.mat) 和 [河岸材质](Assets/Resources/GardenRiverProps.mat)，共用 [剪裁着色器](Assets/Art/GardenCutout.shader)。沿镜头方向限制深度，给单位和技能圈留出前景。 |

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

The fixed 55° camera looks down on a cool green garden. Warm stone roads cross a turquoise stream at three brass-inlaid bridges. Ivory highlights, deeper blue shadows and stronger weapon silhouettes keep the heroes distinct. The six playable kits and the red Starbud rival retain their original rigs, collision sizes and combat rules.

| Original project asset | Source and use |
| --- | --- |
| [GardenFloor.png](Assets/Art/GardenFloor.png) | [bake_garden.py](Tools/bake_garden.py) paints a 2048 × 1536 field at 32 pixels per world unit. It extends the edge rows by 256 pixels at each end for a 2048 × 2048 ETC2 RGBA8 texture. The centre maps to world (0, 0) and north points up. RGB stores the terrain. Lower alpha selects moving water. Each painted highlight stays inside the river mask. [Starfall.shader](Assets/Art/Starfall.shader) projects contact shadows onto that same surface. |
| Garden props and heroes | [ArenaArt.cs](Assets/Scripts/View/ArenaArt.cs) assembles the map and caches meshes across restarts. [ArenaArt.Heroes.cs](Assets/Scripts/View/ArenaArt.Heroes.cs) and [ArenaArt.Gale.cs](Assets/Scripts/View/ArenaArt.Gale.cs) generate the faces and equipment. The environment kit below supplies structures, bridges and river gardens. |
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

[晶塔与水晶](Assets/Scripts/View/ArenaArt.Crystals.cs) 和 [桥与植被](Assets/Scripts/View/ArenaArt.Garden.cs) 同时生成独立网格和对局模型。对局把静态装饰写入现有分区，塔和基地按阵营复用模型并额外投射接触阴影。全部共用 [Starfall.mat](Assets/Art/Starfall.mat)。顶点色的 Alpha 值 0 用于地面与阴影，64 用于桥板局部投影，255 用于实体。桥面取自 GardenFloor，换用通用材质会丢失这些效果。桥板依赖模型空间坐标，独立摆放请保留默认的非静态合批设置。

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

The first command runs only the portable simulation. The build script repeats it, runs EditMode and PlayMode sequentially, builds the APK and checks its signature, alignment, package name and ARM64 ABI. Recording is optional. Reports are in `output/EditMode.xml`, `output/PlayMode.xml` and `output/android-build.log`. Phone and tablet views are in `output/mobile-1560.png`, `output/mobile-1200.png` and `output/gale/hud-*.png`. Recording adds 16 frames per hero under `output/heroes/`, 96 Starbud frames under `output/combat/`, and the posed meshes and 100 Gale combat frames under `output/gale/`. The 0.5.2 pass also records the 100-frame wind sequence, the overlap scene and Android touch states under `output/gale-vfx/`. Local APKs and previews stay out of Git.

Recording also exports the arena, base, river and 140 consecutive close-up frames under `output/garden/`. The seven isolated hero renders are in `output/heroes/`. The water clock stops on pause. The scene tests check shared map and model meshes, all four starfall boundaries on empty ground, and cancellation against a replay without a bow draw. The floor adds one mesh and one compressed texture.

### Original 0.5.3 verification before the environment kit

In 0.5.3 the simulation harness, 4 EditMode tests and 46 PlayMode tests passed. All 12 scripted match records matched 0.5.2. The 432 recorded combat frames cover the six heroes, Gale’s volley and the four starfall impacts. The static scenery uses 36 meshes including the floor, up from 35. The Android package contains 5.33 MiB of ground texture data including all mip levels. An earlier rectangular import used 16 MiB despite the compression setting. [AndroidPackage.cs](Assets/Editor/AndroidPackage.cs) reports the packed size and warns if it reaches the size of an uncompressed RGBA32 image.

Local previews in `output/mobile/` include `Garden-0.5.3.png`, `Garden-map-0.5.3.png`, `Garden-compare-0.5.3.png`, `Garden-heroes-0.5.3.gif` (six heroes at half speed) and `Garden-skills-0.5.3.gif` (Starbud at gameplay speed).

The signed test APK matched the installed package on the API 36 emulator at 2340 × 1080. The checks covered Starbud at launch, the hero menu and two rounds of casting Dusk’s Q, pausing and restarting. The mark counter reached 2/3 and reset to 0/3. Captures are in `output/mobile/Garden-Android-0.5.3.png`. SHA-256 for this build is `C5EC1D97BDA6F552CA7C7794429659348017FB98D76D665AFCA116AC4DF8EBDA`.

## Remaining validation

An API 36 emulator uses ARM64 translation and software graphics. Measure cold start, two-thumb feel, latency, frame times, GC and repeated-restart memory on a physical phone and tablet. A store release needs a separate release signature. Current tests cover offline Android play.
