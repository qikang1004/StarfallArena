# 星辉峡谷 Android 0.5.4 · A1 跑步动作与 L1 分推复验

## 当前总目标与验收标准

2027 年 1 月 1 日，基于 `1b9ffa4` 把用户提供的五套 V3 三视角跑步动作接入横屏 Android 单机版。以七种外观每个方向六帧可见、镜像和脚底正确、停止回待机、暂停冻结、双画幅和整局回归通过为验收目标。见[移动版说明](mobile/README.md#v3-runs)和[采用清单](mobile/docs/agent-collab/05-asset-prompts.md#v3)。并在独立副本对比两版 AI 在自然兵线中的反应。各节以 V3 和 L1 分推复验为最新，P0 和更早结果留作对照。

## 已完成改动清单

### V3 跑步动作

- `mobile/Tools/bake_gemini_v3.py` 的 RUNS、frames、bake 按每张母图固定比例和中轴。复用 `mobile/Tools/bake_gemini_v2.py` 的 align、save、meta，写入 `mobile/Assets/Resources/RunCycles/` 下 ember、tide、moss、dusk、flamehorn 共 90 张 PNG 和 90 份 .meta。原 36 帧与两套母图未改。
- `mobile/Assets/Scripts/View/ArenaArt.cs` 的 Painting、RunningFrames 为出场英雄共享跑步网格，运动与待机沿用同一朝向。V3 网格与离线留白系数均为 1.2。未修改模拟规则、输入、商店、AI 与 VFX 图集。
- `mobile/Assets/Tests/EditMode/MatchRules.cs` 核对源图和 Android 压缩。PlayMode 的 `TouchMatch.Gemini.cs` 录制七种外观跑停及双画幅，验证红方焰角暂停和网格复用。`TouchMatch.Directions.cs` 用静止瞄准检查材质共享，移动中检查施法优先级。
- `mobile/README.md`、`mobile/docs/OPTIMIZATION_ROADMAP.md` 和 `mobile/docs/agent-collab/` 里的 README、00、05 同步采用状态、素材限制、测试与协作方案。
- `mobile/CoreHarness/Program.cs` 增加可选入口 `--split-push`，`mobile/CoreHarness/SplitPushTrials.cs` 的 Run、Trial、Decide 记录分推目标、命中、兵线、首塔与结算。见 [L1 分推记录](mobile/docs/agent-collab/06-lanes.md#split-push)。测试工具在 Unity 构建完成后补充，不打入 APK。

### P0 与 B1

- `mobile/Assets/Scripts/Core/MatchSimulation.cs` 的 Step 在每个 30 Hz 步处理长按和一次短按。`mobile/Assets/Scripts/Input/AttackButton.cs` 与 `MatchDriver.cs` 保存和消费触摸意图。原有追击、冷却及中断规则保留。
- `mobile/Assets/Scripts/Core/Units.cs`、`MatchSimulation.cs` 和 `mobile/Assets/Scripts/UI/MatchPanels.cs` 通过 PurchaseStatus 和 GetPurchaseStatus 共用购买判断，卡片预告可购、差额、限购和满栏。
- `mobile/Assets/Scripts/View/BattleEffects.Fields.cs` 的 LiveFields 和 LandingRing 复用地面网格突出下一击，`BattleEffects.Gale.cs` 去掉重复画边。未改伤害、英雄数值、装备价格或原画。
- `mobile/Assets/Tests/PlayMode/TouchMatch.HeldAttack.cs`、`TouchMatch.ShopState.cs`、`TouchMatch.Overlap.cs` 及对应 .meta 增加 7 项测试。`mobile/CoreHarness/Program.cs` 接入 CrystalProtection、`ShopTrials.cs` 及按参数运行的 `OpeningTrials.cs`。
- `mobile/README.md`、`mobile/docs/GAME_DESIGN.md`、`BALANCE.md`、`OPTIMIZATION_ROADMAP.md` 与 `agent-collab/` 下 00 至 04、06 任务卡记录验收和试验。三路 AI 仅在 `output/p0-28d113f/lane-lab/` 中测试，未合入游戏。工作区未提交或推送。

### Gemini V2

- `mobile/Tools/bake_gemini_v2.py` 的 bake、clear_corner、align、brush 和 meta 处理只读母图。新增 `mobile/Assets/Resources/` 下 EnvSprites 24、UnitSprites 9、StructureParts 20、RunCycles 36、VFX 29（含图集）、Portraits 7、ShopIcons 5、Loading 1，共 131 张 PNG 和对应导入配置。具体目录及用途见 `mobile/README.md`。
- `mobile/Assets/Scripts/View/` 下 ArenaArt.cs、ArenaArt.Garden.cs、ArenaArt.River.cs、ArenaArt.Structures.cs、BattleView.cs、HeroMotion.cs 处理根部深度、地表接触影、三视角远程兵与星潮兽、建筑受损和遗迹、星锚、岩墙、位移驱动的六帧跑步。PositionWall 保留实际墙轴和端块镜像，蓄力行走保留弓握点。
- 同目录 BattleEffects.cs、BattleEffects.Fields.cs、BattleEffects.Gale.cs、SpellMesh.cs 与 `mobile/Assets/Art/Strokes.mat`、`Strokes.shader`、`mobile/Assets/Editor/BuildMobilePrototype.cs` 把 28 枚亮度转透明度的笔刷合并到原有效果网格，保持旧判定时点。
- `mobile/Assets/Scripts/Input/MatchDriver.cs` 和 `mobile/Assets/Scripts/UI/` 下 CircularPortrait.cs、HeroSelection.cs、HudKit.cs、MatchPanels.cs、MobileHud.cs、UnitLabel.cs 接入首次加载封面、圆形头像、商店装备及首领血条。保留点选范围，红方星宝使用焰角外观。
- `mobile/Assets/Tests/EditMode/MatchRules.cs` 及 `mobile/Assets/Tests/PlayMode/` 下 TouchMatch.cs、TouchMatch.Directions.cs、TouchMatch.Garden.cs、TouchMatch.Gemini.cs 覆盖导入、遮挡、朝向、跑步、墙段、建筑、笔刷、头像和商店。所有新增 Unity 源文件带 .meta。

### 2.5D 立绘

- `mobile/Assets/Art/Starfall_Sprite25D.shader`、同名材质与元数据，`mobile/Assets/Resources/UnitSprites.meta` 和 14 份 PNG 导入元数据。原图未改。Unity 同时为已有参考图 `mobile/Assets/Art/RefSupplement/CoreAndTowers_2048x2048.png` 生成元数据，参考图未入包。
- `mobile/Assets/Scripts/View/ArenaArt.cs` 的 Painting、CreateHero、CreateModel 和 Dispose 负责底部锚点、贴图材质复用与释放。`ArenaArt.Heroes.cs` 和 `ArenaArt.Gale.cs` 保留召唤物和环境所需几何。`ArenaArt.River.cs` 与 `mobile/Assets/Art/GardenCutout.shader` 让松树冠使用树干深度。
- 同目录 `HeroMotion.cs`、`BattleView.cs` 处理转向、步伐、前冲、闪白、缩小淡出和回收。`GaleRig.cs`、`BattleEffects.Gale.cs` 将蓄力箭挂到绘制的弓上。
- `mobile/Assets/Scenes/Main.unity`、`mobile/Assets/Editor/BuildMobilePrototype.cs`、`mobile/Assets/Scripts/Input/MatchDriver.cs` 仅调整显示用材质引用和释放。`mobile/Assets/Tests/EditMode/MatchRules.cs`、`mobile/Assets/Tests/PlayMode/TouchMatch.cs` 与 `TouchMatch.Garden.cs` 校验导入、画面、动作和真实遮挡。说明见 `mobile/README.md`。

### 0.5.4 角色、野怪与四格贴花

- `mobile/Assets/Art/Starfall_Unit.shader` 区分哑光和亮刃，保留双通道与闪白。`Starfall.shader` 仅微调河心和边缘亮度。新增 `mobile/Assets/Art/UnitFootRings.shader`、`mobile/Assets/Resources/UnitFootRings.mat` 及对应 .meta，更新 `mobile/Assets/Art/RefSupplement/UnitFootRings_1024x1024.png.meta` 的 Android ETC2 RGBA8、透明和边界设置，保留原图和 GUID。
- `mobile/Assets/Scripts/View/ArenaArt.cs` 的 CreateModel、FootDecal、Card、Wand、Minion 和 Mushroom 接入野怪材质、共享四格网格、武器、小旗及蘑菇造型。`ArenaArt.Heroes.cs` 与 `ArenaArt.Gale.cs` 校准其余五位角色用色。`BattleView.cs` 的 Rings、Highlight 与 EmpoweredRing 读取现有目标和强化状态。重烘 `mobile/Assets/Resources/HeroAtlas.png`。
- `mobile/Assets/Tests/EditMode/MatchRules.cs` 校验五个运行时素材，`mobile/Assets/Tests/PlayMode/TouchMatch.Garden.cs` 增加四格像素与小兵野怪双通道验证，`TouchMatch.cs` 校验金环及网格复用。`mobile/README.md` 更新来源与交付数据。

### 0.5.4 角色和河面（此前基线）

- `mobile/Assets/Art/Starfall_Unit.shader` 的 Outline 和 Unit 分别使用 SRPDefaultUnlit 与 UniversalForward。新增 `Starfall_Unit.mat`、`Starfall_Unit_Red.mat`，保留三项资产及 RefSupplement 下 HeroesMain、HeroesAndMinions、UnitFootRings 三张原图的 .meta。原图未打入 APK。`Starfall.shader` 仅调整水面颜色、焦散与泡沫。
- `mobile/Assets/Scripts/View/ArenaArt.cs` 的 Batch、FootRing、PlaceContactShadow、CreateHero、Minion 生成描边权重、红蓝配色及缓存几何。`BattleView.cs` 的 Rings 移动渐变环，金色锁定圈独立。`mobile/Assets/Scripts/Input/MatchDriver.cs` 仅增加材质引用。`mobile/Assets/Editor/BuildMobilePrototype.cs` 和 `mobile/Assets/Scenes/Main.unity` 持久化引用。
- `mobile/Assets/Tests/EditMode/MatchRules.cs` 检查通道和材质。`mobile/Assets/Tests/PlayMode/TouchMatch.cs` 检查录制像素、受击闪白与清理。`TouchMatch.Garden.cs` 检查单位与环境材质边界，RecordMiddleLaneBattle 导出双画幅和单次相机统计。`mobile/Assets/Resources/HeroAtlas.png` 重烘六张全身像及五张头像。`mobile/README.md` 记录来源、开销及验证。

### 0.5.4 中桥及两岸

- `mobile/Tools/bake_garden.py` 的 terrain、scatter、contact_shadows、bridge 重烘 `mobile/Assets/Art/GardenFloor.png`。移除扁平树冠和整块河岸，叠加冷影与逐板木纹，保留原地表导入配置。
- `mobile/Assets/Art/Starfall.shader` 和 `Starfall.mat` 接入水色与双层焦散。`GardenCutout.shader` 供 `mobile/Assets/Resources/GardenFoliage.mat`、`GardenRiverProps.mat` 共用。保留新增资产和 RefSupplement 六张原图的 .meta。
- `mobile/Assets/Scripts/View/ArenaArt.cs` 的 Batch.Card、Place 和 `ArenaArt.River.cs` 的 BridgeGarden、RiverBend、ForestEdge 缓存两张静态网格。`mobile/Assets/Editor/BuildMobilePrototype.cs` 和 `GardenAssets.cs` 同步水面依赖。
- `mobile/Assets/Tests/EditMode/MatchRules.cs` 检查导入、地表扩展与依赖清单。`mobile/Assets/Tests/PlayMode/TouchMatch.Garden.cs` 录制三种画幅和同帧关闭插片对照。`mobile/README.md` 记录来源、体积和验证范围。

### 0.5.4 手绘地图（此前基线）

- `mobile/Tools/bake_garden.py` 的 terrain、paving、platform、gardens 和 scatter 重排两版地面、v2 树冠与河岸、4×4 贴花，生成 `mobile/Assets/Art/GardenFloor.png`。保留原有地表 GUID、材质与着色器。`mobile/Assets/Art/RefSupplement.meta` 和目录内七个 PNG 的 .meta 由 Unity 首次导入生成。7 张原图均未改动，初版树冠和河岸作为备选。
- `mobile/Assets/Scripts/View/ArenaArt.cs` 的 Landscape.Garden 减少与手绘林缘重复的立体装饰。`mobile/Assets/Tests/EditMode/MatchRules.cs` 的 GardenPaintKeepsCrossingsDryAndRiverOpen 验证干桥、河心、营地和场景依赖。未改变模拟、输入、技能和网页。
- `mobile/Assets/Editor/BuildMobilePrototype.cs`、`mobile/ProjectSettings/ProjectSettings.asset` 同步 0.5.4 / 10。`mobile/README.md` 更新素材来源、重建和验证说明。未增加依赖。

### 0.5.3 星辉花园

- `mobile/Tools/bake_garden.py` 生成 `mobile/Assets/Art/GardenFloor.png` 及配套导入配置 `GardenFloor.png.meta`。地面烘焙草丛笔触、浅滩、石板、木桥与平台。水面遮罩写入 Alpha，整笔高光仅画在完整水域。原始 2048×1536 画面上下各延展 256 像素，避免 Android 回退为 RGBA32。`mobile/Assets/Art/Starfall.mat` 绑定该图，`Starfall.shader` 的 Garden 方法按世界坐标采样地表、投影阴影与流水，角色使用暖光、冷阴影。
- `mobile/Assets/Scripts/View/ArenaArt.cs` 的 CreateMap、Landscape、Fortress、Shadow、StarEye 等更新地表、桥灯、叶丛、塔翼和星宝、焰角。`ArenaArt.Heroes.cs` 与 `ArenaArt.Gale.cs` 更新装备、头冠与武器，保留动作和关节。`BattleView.cs` 用 Render 的 dt 推进全场统一水纹，暂停冻结。
- 同目录 `BattleEffects.cs`、`BattleEffects.Gale.cs` 和 `BattleEffects.Fields.cs` 共用 Glow 与 Flash，调整冲击、扇形斩、星弹和落星。Starfall 的每次落点和半径仍来自实际事件。
- `mobile/Assets/Tests/PlayMode/TouchMatch.cs` 新增 HeroPortraitsReuseBattleMeshes 和取消对照。`TouchMatch.Garden.cs` 及其 `.meta` 新增地图复用、冻结与四次空地落星边界测试。`mobile/Tools/bake_hero_atlas.py` 更新 `mobile/Assets/Resources/HeroAtlas.png` 的 6 张全身像和 5 张头像。
- `mobile/Assets/Editor/BuildMobilePrototype.cs` 和 `mobile/ProjectSettings/ProjectSettings.asset` 更新为 0.5.3 / 9。`mobile/Assets/Tests/EditMode/MatchRules.cs` 新增 GardenFloorKeepsWaterMaskAndAndroidCompression 检查材质、地表、遮罩和 ETC2 导入设置。`mobile/Assets/Editor/AndroidPackage.cs` 读取构建报告，输出地表占用并检测未压缩回退。`mobile/README.md` 记录素材来源、更新方式与交付范围。未改模拟、输入、音频、网页规则，没有新增运行时依赖。


### 0.5.2 逐风特效样板

- `View/SpellMesh.cs` 增加可复用 UV 通道、四格笔刷图集采样和连续三点流线。现有纯几何效果继续使用原路径，逐风只在特效需要时采样纹理。
- `View/BattleEffects.Gale.cs` 将蓄力、箭体、风标、翻滚、箭雨、命中和终场风暴拆成独立层。每层读取真实模拟状态或 `CombatHit`，取消不会留下蓄力效果，招架不会伪造命中。
- `Art/Strokes.shader`、`Art/Strokes.mat` 和 `Art/GaleWind.png` 使用移动端友好的预乘透明和 512×512 线性 RGB 掩码。`Tools/bake_gale_wind.py` 是图集的可编辑来源，不依赖外部素材或新增包。
- `Assets/Editor/BuildMobilePrototype.cs`、`ProjectSettings/ProjectSettings.asset` 更新为 0.5.2 / 8。`mobile/README.md`、`mobile/docs/BALANCE.md` 和 `mobile/docs/GAME_DESIGN.md` 已记录资源、事件映射、验证和剩余风险。


相对路径以仓库根目录为准。下列 Core、Input、UI、View 目录均在 `mobile/Assets/Scripts/` 下。保留原工作区未提交文件及 Unity 的 .meta，未引入依赖，未修改网页游戏逻辑，未创建 Git 提交。

### 0.5.1 逐风

- `View/ArenaArt.cs`、`ArenaArt.Heroes.cs`、`ArenaArt.Gale.cs`、`GaleRig.cs`、`HeroMotion.cs` 生成分部件网格和反曲弓。两段弓弦与拉弓手共用箭尾位置，按步速、蓄力和真实翻滚进度驱动动作。
- `Core/GaleSkills.cs`、`HeroAbilities.cs`、`HeroRoster.cs`、`MatchSimulation.cs`、`SkillEffects.cs`、`Summons.cs`、`Units.cs` 管理风势与强化、穿透去重、风标时长与离场清理、逐步翻滚、独立第二箭和五次落箭。终场风暴包含在第五轮伤害中。
- `Input/BattleTap.cs`、`MatchDriver.cs`、`MobileInputRouter.cs` 处理 W 和 R 点选、战场拖动、取消及摇杆优先翻滚。`UI/HeroSelection.cs`、`MatchPanels.cs`、`MobileHud.cs`、`UnitLabel.cs` 显示指引、强化及倒计时，给头顶标记留出位置。`mobile/Assets/Resources/HeroAtlas.png` 和 `SkillAtlas.png` 仅改逐风的两个模型渲染格和五枚技能图标。
- `View/BattleEffects.cs`、`BattleEffects.Fields.cs`、`BattleEffects.Gale.cs`、`BattleView.cs` 复用战斗网格和短效池。本轮修正 `BattleEffects.Cue`、`BattleView.Impact` 和 `HeroMotion.Attack`，由主箭出手触发一次动作，成功招架不漏动作，第二箭命中不再重复拉弓。
- `mobile/CoreHarness/Program.cs`、`mobile/Assets/Tests/PlayMode/TouchMatch.cs` 覆盖技能、输入、模型和录帧。本轮增加 `GaleDrawsWhenAMarkedEnemyParries` 并扩展 `GaleDisplaysEmpoweredShotUntilTheNextAttack`。版本配置见 `mobile/Assets/Editor/BuildMobilePrototype.cs`、`mobile/ProjectSettings/ProjectSettings.asset`，文档见 `mobile/README.md` 和 `mobile/docs/`。

### 0.5.0 历史改动

- `Core/HeroRoster.cs` 中的 `SkillSpec` 配置瞄准、蓝耗、冷却、射程和成长。`Core/HeroAbilities.cs` 中的 `Cast`、`FindTarget`、`CastLimit`、`Blocked`、`ClearSkills` 负责校验、一次性消费和清理。`Core/SkillExecutor.cs`、`Core/SkillEffects.cs` 和 `Core/Summons.cs` 共用命中、控制、定时效果池和召唤物生命周期。墙段端点按圆形检测，破坏环墙一段后能从缺口走出。
- `Core/StarbudSkills.cs` 星标弹射、回门和星座，`Core/EmberSkills.cs` 三连斩、招架和火径，`Core/TideSkills.cs` 追踪、治疗和牵引，`Core/GaleSkills.cs` 蓄力、标记、双箭和箭雨，`Core/MossSkills.cs` 击退、石墙、禁锢和环墙，`Core/DuskSkills.cs` 往返飞刃、分身换位及延迟猎杀。
- `Core/Units.cs`、`Core/MatchSimulation.cs`、`Core/LaneAI.cs`、`Core/HeroAI.cs` 处理状态、伤害、兵线与六套对手决策。默认焰角使用星宝技能。招架成功也可阻止同一次命中附带的灼烧、牵引、禁锢或击退。
- `Input/MobileInputRouter.cs`、`Input/MatchDriver.cs`、`Input/AbilityButton.cs`、`Input/VirtualJoystick.cs`、`Input/SkillRaycaster.cs` 支持双指、同帧快甩、地面瞄准、蓄力、回门和锁定。本次续接简化 `PickTarget`，记录实际点中的单位，在 `Resolve` 校验。按住夜刃 R 点野怪、按住逐风 W 点射程外或已失效目标时，松手不再改打其他单位。
- `UI/HeroSelection.cs`、`UI/MobileHud.cs`、`UI/HudKit.cs`、`UI/MatchPanels.cs`、`UI/UnitLabel.cs` 提供双方选角、瞄准提示、技能与被动状态。`View/ArenaArt.cs`、`View/ArenaArt.Heroes.cs`、`View/HeroMotion.cs`、`View/BattleView.cs`、`View/BattleEffects.cs`、`View/BattleEffects.Fields.cs`、`View/SpellMesh.cs` 负责角色、动作、首撞提示、范围圈及持续效果。逐风 R 外圈用于跟踪风标，小圈表示每轮实际落点。
- `mobile/Assets/Resources/HeroAtlas.png`、`mobile/Assets/Resources/SkillAtlas.png`、`mobile/Assets/Art/StarfallSC.ttf` 包含模型预览、30 枚原创技能图标和字体子集。`mobile/Assets/Scenes/Main.unity`、`mobile/Assets/Editor/BuildMobilePrototype.cs`、`mobile/ProjectSettings/ProjectSettings.asset` 同步场景、输入及版本 0.5.0 / 6。
- `mobile/CoreHarness/Program.cs`、`mobile/Assets/Tests/EditMode/MatchRules.cs`、`mobile/Assets/Tests/PlayMode/TouchMatch.cs` 覆盖模拟、场景与手势。本次增加 `InvalidExplicitLockDoesNotSpendOnAnotherEnemy`，同时验证下一次轻点可恢复自动选敌。说明见 [项目入口](README.md)、[移动版说明](mobile/README.md)、[设计手册](mobile/docs/GAME_DESIGN.md)和[平衡及测试记录](mobile/docs/BALANCE.md)。

## 已运行验证与真实结果

### V3 跑步动作

- `output/gemini-v3/before.xml` 接入前 0/3，炽尾侧跑报 `Expected: 6 / But was: 0`，焰角两个用例仍读取待机图。接入后 3 项通过。独立重烘 V3 的 90 张与 V2 的 131 张 PNG 逐字节相同，导入文本一致，396 个 GUID 唯一。V3 下 18 个原始文件摘要不变。CoreHarness Release 警告视为错误构建、dotnet format analyzers 和 git diff --check 通过。
- 两个母库均排除的独立副本 `output/gemini-v3/mobile/` 使用 `STARFALL_RECORD=1`，在副本根目录运行 `powershell.exe -NoProfile -File mobile/build-android.ps1 -Test`，退出码 0。12 局和 P0 相同，36 场 AI、240 次死亡复活通过。EditMode 12/12、PlayMode 69/69。构建零错误，保留 SDK XML、无图形探针和两项 META-INF 提示。Unity 编辑器启动扫描 Android 目标时有一次 `Cannot process request because the process (33768) has exited`，后续测试与打包完成。
- `output/gemini-v3/index.html` 可切换角色、逐帧播放和查看两种画幅。630 张连续帧中，V3 的 15 组各识别出 6 个姿势。另查 12 张侧跑全图、386 张技能图、8 张商店图。头像隔离测试的 7 张洋红底图片与 P0 完全一致。工具只能返回截图占位符，采用像素、投影、场景断言和浏览器交互复核。
- `output/mobile/StarfallArena.apk` 为 Android Debug v1/v2 测试包，0.5.4 / 10，ARM64、包名和 zipalign 通过，46,677,153 字节，SHA-256 `E9F080CDD5A633CC301A74FBED855AE45B1116D99DDA9EA686C093E58B09957D`。实包 90 张 ETC2 RGBA8、256²、9 级 mip，原 36 张保留 512²。API 36 项目模拟器 starfall_combat 覆盖安装后摘要一致。再次核对工作区和构建副本 650 份 Unity 源码、测试、资源和元数据，全部一致。
- 2340 × 1080 模拟器完成冷启动、买书、拒绝买剑、换人重置、炽尾移动和 Q、暂停、重开。首次两秒滑动后开局按钮仍可见，`device.py` 报 `AssertionError`。同进程分段执行按下、移动、抬起后对局启动，Q 区域变化，暂停两图逐字节一致，重开后按钮、摇杆和 Q 与开局相同。未发现 Unity 或 AndroidRuntime 错误。存在跳帧，Unity 图形后端未报告。两轮记录见 `output/gemini-v3/android-final.log`。
- Playwright 复测七种外观、两种画幅和回绕。岩芽、夜刃及焰角原速和半速录帧检查通过。增加模拟器实录后旧脚本把六张缩略图也当作帧表，曾报 `page.waitForFunction: Timeout 30000ms exceeded`。改为分组核对三张帧表及六张缩略图后通过。390、1024、1280 像素宽均无横向溢出，控制台无报错。见 `output/playwright/gemini-v3/verified-*.log`。

### L1 分推复验

- 两版各运行 `dotnet run --project mobile/CoreHarness/CoreHarness.csproj -c Release -- --split-push`，每组内部复跑两次，108 组结果与第一轮 300 秒记录一致。两版默认回归、`--openings`、Release 警告视为错误和分析器均通过。主线 8 组、候选 7 组超过 300 秒，延长后全部结算，逐组胜方未变。上路 0/36、下路 4/36 场观察到候选 AI 对蓝方边塔造成伤害，四次首次命中均发生在玩家抵达下路之前。主线未应用候选策略。

### P0 与 B1

- `dotnet run --project mobile/CoreHarness/CoreHarness.csproj -c Release` 和追加 `-- --openings` 均通过。双方各三路首塔解锁、12 场双向整局、36 场 AI 放置、240 次死亡复活、三类兵线伤害和 24 种开局通过。Release 构建零警告，分析器通过。B1 的标准与变体取样见 [平衡记录](mobile/docs/BALANCE.md#b1-results)。
- 在排除母图库的独立副本设置 STARFALL_RECORD=1，执行 `powershell.exe -NoProfile -ExecutionPolicy Bypass -File mobile/build-android.ps1 -Test`。已核对 120 份 Unity 脚本、测试、编辑器文件及元数据与工作区一致。EditMode 12/12、PlayMode 68/68，构建 0 错误。后补的 CrystalProtection 仅在仓库纯 C# 工程执行。旧版星宝移动第三击有第 59／60 步偏差，短按曾报 `Expected: 1 / But was: 0`，当前回放均通过。
- [安装与检查记录](mobile/README.md#p0-android)列出签名、摘要、警告与未测项。测试包为 `output/mobile/StarfallArena.apk`，本机对照页为 `output/p0-28d113f/index.html`。386 对战场图、8 张商店图、16 张模拟器截图，长屏和平板切换、慢放、逐帧通过，浏览器控制台无错误。模拟器安装摘要匹配，买书、拒绝买剑、换人、逐风 Q、暂停、重开通过。原图预览只返回占位符，本次依据像素、事件及界面结构自查。

### Gemini V2

- 独立重烘 131 张 PNG 和对应 .meta 与交付文件逐字节相同。42 张原画和 GardenFloor.png 的 SHA-256 与开工记录一致。303 个 GUID 唯一，已有 .meta 未改动。Release 构建 0 错误 0 警告，dotnet format analyzers 和 git diff --check 通过。
- 仅在排除母图库的工程副本上设置 STARFALL_RECORD=1，运行 `powershell.exe -NoProfile -ExecutionPolicy Bypass -File output/gemini-v2-work/check.ps1 -name complete2 -mode Full`，内部执行 mobile/build-android.ps1 -Test。工作区与副本 297 个变更的 Assets 文件逐字节一致。CoreHarness、EditMode 12/12、PlayMode 61/61 通过，未检出 Missing Sprite/Texture、编译或着色器错误。
- 交付入口 `output/gemini-v2-integration/index.html`，含 10 组同机位双画幅对比、180 张跑步帧、196 张技能帧及慢放。中桥编辑器绘制调用长屏 69 → 100、平板 65 → 94，处理顶点 54,128 → 25,820 和 54,030 → 25,714。两组各五帧统计一致，见 verification/before.log 和 PlayMode.log。
- `output/mobile/StarfallArena.apk` 为 0.5.4 / 10，44,453,059 字节，SHA-256 `AF0B6E618D3E7BFBD1A85C3EA3B922C60F74A2DEA3208CFD435048066A9C9DDB`。Android Debug v1/v2、zipalign、包名、ARM64 通过。构建 0 错误，1 条 SDK XML 版本警告，签名工具另提示两项 META-INF 元数据。API 36 项目模拟器覆盖安装摘要一致，冷启动封面、商店、选角、逐风 Q、暂停和重开通过。12 张设备截图在 android/，验证见 verification/device-final.log。暂停两帧完全相同，进程未检出 Unity 或 AndroidRuntime 错误。

### 2.5D 立绘

`dotnet run --project mobile/CoreHarness/CoreHarness.csproj -c Release` 通过。设置 `$env:STARFALL_RECORD='1'` 后运行 `powershell.exe -NoProfile -ExecutionPolicy Bypass -File mobile/build-android.ps1 -Test`，EditMode 8/8、PlayMode 51/51，构建零错误。两条 Unity 警告与基线相同，涉及 SDK XML 版本与无图形构建的环境探针。调试签名、对齐、包名和 ARM64 均通过。APK 30,900,453 → 31,064,555 字节，SHA-256 `826096038518ee83c058ee38c3c55f12cdcf8ea0938c14f14fc1c64d40a23223`。

编辑器 1.40 秒中桥五帧 Draw Call 稳定，2340 × 1080 为 108 → 68，1024 × 768 为 106 → 64。522 张动作与战斗帧未检出错误洋红。证据保存在 `output/sprite25d/`。模拟器 API 36 已核对安装摘要，首次固定等待选角截图过早，按画面变化复测后选角、夜刃 Q、暂停、重开通过，详见 `recheck.log`。

### 0.5.4 角色、野怪与四格贴花，2026 年 12 月 30 日

- `dotnet run --project mobile/CoreHarness/CoreHarness.csproj -c Release`、Release 构建、format analyzers、git diff --check 通过，119 个 GUID 唯一。设置 `STARFALL_RECORD=1` 后运行 `powershell.exe -NoProfile -ExecutionPolicy Bypass -File mobile/build-android.ps1 -Test`，EditMode 7/7、PlayMode 49/49。录制后运行 `python mobile/Tools/bake_hero_atlas.py`，与入包图集摘要一致。
- 对照开工时 `ecb1e2e`，1.40 秒中桥 R 瞄准画面的编辑器绘制次数长屏 96 → 108，平板 94 → 106。432 张连续帧、双画幅及模拟器 9 张截图未检出错误洋红。对照图和统计见 `output/unit-look/`。
- `output/mobile/StarfallArena.apk` 为 29,604,248 字节，增加 715,859 字节，SHA-256 `F0C891C852F0A9FE4E44121A344A7934DAA2BA0F77E29681511DE7C22FAFF529`。Android Debug v1/v2、对齐、包名及 ARM64 通过。构建零错误，沿用 SDK XML 与无图形环境探针两条警告。API 36 项目模拟器安装摘要一致，选角、夜刃 Q、暂停及重开通过，暂停两帧相同。

### 0.5.4 角色和河面，2026 年 12 月 30 日（此前基线）

- `dotnet run --project mobile/CoreHarness/CoreHarness.csproj -c Release` 通过，六名英雄各自放置失败、主动推进获胜。Release 构建、format analyzers、git diff --check 通过。地表、导入配置、Starfall.mat 与模拟代码未改动，117 个资源 GUID 唯一。
- 设置 `STARFALL_RECORD=1` 后执行 `powershell.exe -NoProfile -ExecutionPolicy Bypass -File mobile/build-android.ps1 -Test`，EditMode 7/7、PlayMode 47/47。332 张连续帧未检出错误洋红。重录后运行 `python mobile/Tools/bake_hero_atlas.py`，最终录帧再次烘焙与入包图集 SHA-256 一致。
- 在旧提交 `7545444` 的独立副本和本轮工程中以 1.40 秒的 R 瞄准帧对照。长屏 2340×1080 为 68 → 96 次绘制、71,797 → 79,376 顶点。平板 1024×768 为 66 → 94、66,299 → 73,878。两者均为编辑器带 HUD 统计。见 `output/unit-review/final/`、`output/unit-review/reference-single.log`、`output/PlayMode.log`。
- `output/mobile/StarfallArena.apk` 为 0.5.4 / 10、28,888,389 字节，SHA-256 `794AEBDC4629085113C891AF9751C318959C72395707F7B6A9228EFB232F9611`。Android Debug v1/v2、对齐、包名和 ARM64 通过。构建零错误，警告涉及 SDK XML 和无图形模式下的环境探针，签名工具另提示两个 META-INF 条目。项目模拟器 starfall_combat 安装摘要一致，开局及流水截图检出两队描边。详见 `output/unit-review/device.log`。

- 模拟器 API 36，2340×1080。星宝开局、切夜刃、Q、暂停和重开通过，两张暂停截图 SHA-256 一致。九张截图没有检出洋红错误色。应用进程 Unity:E、AndroidRuntime:E 日志为空，见 `output/unit-review/android/` 和 `output/unit-review/device.log`。清理旧版临时工程的递归删除请求被自动策略拦截，约 2.1 GB 的本地副本仍在 `output/unit-review/baseline/mobile/`。

### 0.5.4 中桥及两岸，2026 年 12 月 30 日

- `python mobile/Tools/bake_garden.py` 重烘一致。`dotnet run --project mobile/CoreHarness/CoreHarness.csproj -c Release` 通过。设置 `STARFALL_RECORD=1` 后执行 `powershell.exe -NoProfile -File mobile/build-android.ps1 -Test`，EditMode 7/7、PlayMode 46/46，Android 构建 0 错误。保留原有 SDK XML 版本、无图形构建探针提示。
- `output/bridge-review/final/` 有两种比例的中桥与瞄准对比图、全图、动图和同帧差异统计。地图 38 个静态网格、121,254 个顶点。战场 Texture2D 数据 9,786,816 字节。调试包 28,872,787 字节，签名、对齐、包名与 ARM64 检查通过。API 36 模拟器安装摘要匹配，施法、暂停、重开通过。

### 0.5.4 手绘地图（此前基线），2026 年 12 月 30 日

- 初版合成使部分河心受岸石与树影遮罩影响。移动河岸并把阴影改为只写颜色之后，三桥干区与河心 2 单位宽流动区通过连续检查。运行 `python mobile/Tools/bake_garden.py`，用临时目录独立复算得到逐字节相同的文件。101 个资源 GUID 无重复，CoreHarness Release 构建零警告、dotnet format analyzers 和 git diff --check 通过。
- 设 STARFALL_RECORD=1，运行 `powershell.exe -NoProfile -ExecutionPolicy Bypass -File mobile/build-android.ps1 -Test` 退出码 0。CoreHarness 通过，EditMode 6/6、PlayMode 46/46，432 张技能帧相邻均变化，7 个地图视角无错误洋红色。使用像素、色区、轮廓和场景断言，原彩预览工具只返回占位符。地图 36 个静态网格，顶点 133,815 → 118,734。见 `output/supplement/build.log`、`frames.log`、`verification.log` 和 `publish.log`。
- `output/mobile/StarfallArena.apk` 与 `StarfallArena-0.5.4.apk` 均为 26,504,653 字节，SHA-256 `98B378B4C4BA924091C7F44E4C0393258180B60D46F3F1E076C0A9BFFC884358`。Android Debug v1/v2 签名，对齐、包名、ARM64 检查通过。SDK XML、无图形模式环境探针及两项 META-INF 提示仍在。地表 ETC2 RGBA8，12 级 mip，5,592,432 字节，未打入补图原件。预览在 `output/mobile/Garden-*-0.5.4.*`。

- API 36 项目模拟器 `starfall_combat`，2340 × 1080。首次安装遇到 `PackageManagerInternal.freeStorage ... on a null object reference`，重启后 ADB 离线。仅冷启动该实例，保留用户数据并等待包服务和桌面稳定，覆盖安装后 APK 摘要一致。星宝开局、选角、夜刃 Q、暂停冻结和重开均通过。两次暂停截图战场像素差为 0，重开后开局按钮和技能区均匹配。进程无 Unity 或 AndroidRuntime 错误。见 `output/supplement/device.log` 和 `output/supplement/android/`。

### 0.5.3 视觉回归，2026 年 12 月 28 日

- 开启 STARFALL_RECORD 后执行 `powershell.exe -NoProfile -ExecutionPolicy Bypass -File mobile/build-android.ps1 -Test`，最终退出码 0。CoreHarness 通过，12 场固定输入记录与 0.5.2 一致。EditMode 4/4 和 PlayMode 46/46 通过。Release 分析器构建零警告，72 个 Unity GUID 唯一，图集和地表可重复生成。
- 第一次全测 45/46，GaleFeatherLayersFollowChargeAndClearOnCancel 报 `Expected: 0 / But was: 54`。敌方攻击也复用笔刷。改为满蓄后立即取消检查零残留，再按相同时间比对无蓄力回放完整 UV 流。两项均通过。首轮记录见 `output/garden/first/PlayMode.xml`。
- 静态地图由 179,307 顶点、35 批降至 105,343 顶点、36 批。增加 1 个独立地表，顶点减少 41.2%。432 张技能帧相邻均有变化，32 张其他战场与界面图无洋红错误。第 27、53、81、107 帧有四轮落星。证据见 `output/garden/check.log`、`output/garden/brief.md` 和 `output/mobile/Garden-*.png`、`Garden-skills-0.5.3.gif`。
- 复核早期地表时发现手绘水纹有 363 个像素画到干地，修正后 3,946 个高光像素均未落在干地，三座桥保持全干。首次导入测试在 `android.overridden` 上报 `Expected: True / But was: False`。设置 Android ETC2 后 2048×1536 仍以 RGBA32 打包。补齐正方形后原始画面逐像素不变，最终包内实测格式 47、12 级 mip、5,592,432 字节，含序列化开销为 5,592,560 字节。见 `output/garden/shore.log`、`output/garden/packed.log` 及 `output/android-build.log`。地表和图集已分别复算，逐字节一致。
- `output/mobile/StarfallArena.apk` 26,038,651 字节，SHA-256 `C5EC1D97BDA6F552CA7C7794429659348017FB98D76D665AFCA116AC4DF8EBDA`。Android Debug v1/v2、对齐、包名 com.starfallarena.mobile 和 ARM64 通过。构建零错误，保留 SDK XML 和无图形构建时无法更新环境探针两条警告。签名工具对两项 META-INF 元数据提出警告。模拟器验证另见 `output/garden/android.log`。
- API 36 项目模拟器 `starfall_combat`，2340×1080。已安装包 SHA-256 与交付包一致。星宝开局、夜刃选角与 Q 施法、暂停、重开通过。首次重开校验报 `RuntimeError: restart not confirmed`，截图识别发现作为基准的夜刃截图仍是选角界面。用已进入战场的开局按钮与 Q 图标核对，两次重开均匹配，两次暂停各自的截图字节相同，两次施法后影印均达 2/3，重开归零。当前进程无 Unity 或 AndroidRuntime 错误。原始误报在 `output/garden/first/device-timing.log`，复测在 `output/garden/confirm.log` 和 `output/garden/android-ocr.log`。
- 交付预览在 `output/mobile/` 下的 `Garden-0.5.3.png`、`Garden-map-0.5.3.png`、`Garden-compare-0.5.3.png`、`Garden-Android-0.5.3.png`、`Garden-heroes-0.5.3.png` 和同名英雄动图，以及 `Garden-skills-0.5.3.gif`。按截图像素、轮廓、文字识别和场景断言核对。逐帧与资源检查记录在 `output/garden/delivery.log` 和 `output/garden/check.log`。


### 0.5.2 最终验证，2026 年 12 月 28 日

- `powershell.exe -NoProfile -ExecutionPolicy Bypass -File mobile/build-android.ps1 -Test` 退出码 0。CoreHarness、EditMode 3/3、PlayMode 43/43、Android 签名和 ARM64 检查通过。`dotnet build` 零警告，分析器、空白检查和资源 GUID 检查通过。
- 逐风 100 帧均有变化，平均相邻帧差 5.997，未出现洋红色材质错误。手机和平板状态 12/12，重叠场景 2/2。蓄力、箭体、风标、翻滚、箭雨、命中和终场风暴均读取真实状态或命中事件，取消与招架没有伪造残留。
- `output/mobile/StarfallArena.apk` 为 24,485,791 字节，SHA-256 `B58C3C4921F3519A3CB8DE1F3A16CFB60DB7149F6E2ADA9CB4787795DCAF6391`。包名 `com.starfallarena.mobile`，版本码 8，ARM64，最低 API 23，目标 35。Android Debug v1/v2、对齐、包名和 ABI 通过，保留两项 META-INF 元数据签名警告。
- API 36 模拟器 2340×1080 完成逐风选角、W 点选与取消、E 翻滚、双箭、Q 满蓄、R 拖放、落箭、暂停和重开。实体手机和平板的帧时间、GC、触控延迟和连续重开内存趋势仍待测。

### 0.5.1 最终验证，2026 年 12 月 28 日

- 动作修复前的 `output/gale/shot-before.xml` 为 4/6，两项失败为 `The second impact must not restart the draw` 和 `A parried shot still leaves the bow`。修复后设置 `STARFALL_RECORD=1`，执行 `powershell.exe -NoProfile -ExecutionPolicy Bypass -File mobile/build-android.ps1 -Test` 退出码 0。CoreHarness、EditMode 3/3 和 PlayMode 41/41 通过。12 场固定输入的破塔时间、比分和结算时间与改动前一致，36 场 AI 和 240 次死亡复活通过。C# Release 构建零警告，分析器和 Git 空白检查通过。
- 逐风战斗 100 帧均已更新，99 对相邻画面有变化，复用同一网格，顶点峰值 2535。手机和平板各四种状态。70 个唯一资源 GUID，471 个字体映射。基于轮廓、颜色、OCR 和场景断言复核。原型链接未能加载图片，按文字要求制作，无法确认与原画的一致程度。
- `output/mobile/StarfallArena.apk` 与 `StarfallArena-0.5.1.apk` 均为 24,154,187 字节，SHA-256 `15F207EE001319EEEF9BB3684AC8C3A96906D3872A20DE9F1090BFCC8DED09F4`。包名 `com.starfallarena.mobile`，版本码 7，ARM64，最低 API 23，目标 35。Android Debug v1/v2 和对齐通过。构建 0 错误、1 条 SDK XML 警告，签名工具提示两项 META-INF 元数据未受 JAR 签名保护。详见 `output/gale/final-build.log` 和 `output/android-build.log`。
- API 36 模拟器 2340×1080。安装摘要一致，首次 W、E 后 ADB 中断，恢复后重启测试应用，选角、W 点选和取消、E 翻滚接普攻、双箭消耗、风势从 0/4 到 1/4、Q 满蓄松手、R 战场拖放、四次暂停重开均通过，最终进程无 Unity 或 AndroidRuntime 错误。证据在 `output/gale/final-retry.log`、`final-checks.log`、`final-ocr.log` 与 `final/`。预览为 `output/mobile/Gale-0.5.1.png`、`Gale-0.5.1.gif` 和 `Gale-Android-0.5.1.png`。

### 0.5.0 历史验证，旧包摘要仅供对照

- 2026 年 12 月 27 日，设置进程变量 `STARFALL_RECORD=1` 后在根目录执行 `powershell.exe -NoProfile -ExecutionPolicy Bypass -File mobile/build-android.ps1 -Test`，退出码 0。该脚本先运行 `dotnet run --project mobile/CoreHarness/CoreHarness.csproj -c Release`。24 技能、6 被动、6 场主动蓝胜、6 场放置红胜、36 场 AI 组合和 240 次死亡复活均通过。兵对英雄 5 秒 15 次累计 188.5 伤害，兵对兵和兵对塔断言通过。场次和用时见平衡记录。
- Unity EditMode 3/3，PlayMode 34/34。双指、同帧快甩、全技能取消、失焦、暂停、重开、换人和结算见 `output/EditMode.xml`、`output/PlayMode.xml`。修复前夜刃误锁回归在 `output/v2/lock-before.xml`，报错 `Expected: null / But was: <Starfall.Mobile.Core.MobileHero>`，修复后通过。之前的失败用例在 `output/v2/aim-expanded.xml` 和 `output/v2/gap-before.log`。
- 录制 1560×720 长屏和 1200×900 平板截图，六名英雄各 16 帧，另有星宝战斗 96 帧，相邻帧均有变化。编辑器预览为 `output/mobile/Skills-0.5.0.png` 和 `output/mobile/Skills-0.5.0.gif`，动图为慢放。66 个资源 GUID 唯一，471 个字体映射，未发现脚本中缺失的非 ASCII 字符。
- `dotnet build mobile/CoreHarness/CoreHarness.csproj -c Release --no-restore -warnaserror`、`dotnet format analyzers mobile/CoreHarness/CoreHarness.csproj --verify-no-changes --no-restore --severity warn` 和 `git -c core.safecrlf=false diff --check` 通过。
- 最终包 `output/mobile/StarfallArena.apk`，24,101,339 字节，SHA-256 `11EC65DED3750417D2A511FDA05F058EFF6E029BF56DB1D1F88A1DB7B1868EAC`。包名 `com.starfallarena.mobile`，ARM64，最低 API 23，目标 35。Android Debug 调试签名 v1/v2、zipalign、aapt 检查通过。构建 0 错误、1 条 SDK XML 兼容警告，签名工具另提示两项 META-INF 元数据不受 JAR 签名保护。见 `output/v2/check-locked.log` 与 `output/android-build.log`。
- 最终包安装到 `starfall_combat`（Android API 36，2340×1080 横屏）后，设备上的 APK 摘要一致。首次尝试星宝 R 等待画面超时。仅重启项目测试实例，保留数据，随后完整复测通过。ADB 单指注入核对全部 24 个主动技能的施法提示及冷却，含星宝 W 取消与 E 回门、逐风 Q 满蓄、岩芽 W 拖墙、夜刃 W 接 E。逐一切换、暂停并重开，六个角色技能区域与各自的开局截图一致。本轮进程的 Unity:E、AndroidRuntime:E 日志为空。原图在 `output/v2/final/`，记录在 `output/v2/final-run.log`、`output/v2/final-checks.log` 与 `output/v2/final-ocr.log`。双指及无效点选回归由 Unity PlayMode 覆盖。

## 未完成事项与下一步第一条指令

### V3 之后

1. 自动化检查已完成。真人复核时打开 `output/gemini-v3/index.html`，重点看岩芽背面起伏、夜刃持刃侧留白和焰角正面第 6 到第 1 帧。当前 17 张素材均已交付，无需重复索要。
2. 有实体机时先执行 `adb devices -l` 核对设备，再按 [QA](mobile/docs/agent-collab/00-validation.md) 采集帧时间、GC 和第 1／5／10 次重开内存。双人读图测试尚未进行。
3. 若继续 AI，先读 [L1 分推复验](mobile/docs/agent-collab/06-lanes.md#split-push)。用 `--split-push` 记录红兵进入蓝方边塔射程、阵亡和 AI 选敌的步号，评估提前识别兵线的可行性。实际数据见 `output/gemini-v3/lane-trial/*-full.csv`。

### Gemini V2

本次代码、构建和自动验收已完成。继续美术验收时，先打开 `output/gemini-v2-integration/index.html` 核对封面取景、河岸接缝、跑停切换和技能重叠。当前预览工具只返回图像占位符，已用场景断言、像素与投影核对。后续有实体设备时运行 `adb devices -l`，再测团战帧时间、GC 分配和连续重开内存。

### 2.5D 立绘

本次开发与自动化验收已完成。若继续做设备验收，先运行 `adb devices -l` 确认目标实体设备，再测团战帧时间、GC 与连续重开内存。实录对比见 `output/sprite25d/battle-2340.png` 和 `battle-1024.png`。

角色、野怪、四格贴花和河面已完成，双画幅与 Android 模拟器验收通过。后续有实体测试机时先核对 `output/unit-look/device.log` 与 `adb devices -l`，优先测量野怪描边和接触影增加的绘制开销。

1. 如继续设备验收，先执行 `git status --short` 和 `adb devices -l`。本次仅检测到两台模拟器。有明确的授权测试机时，执行 `adb -s <序列号> install -r output/mobile/StarfallArena.apk`，记录设备型号、系统和刷新率。
2. 用实体手机及 4∶3 平板补测双指走位、快甩、按住点选无效目标、逐风蓄力中断、星宝二次回门、夜刃换位、失焦及反复重开。实测冷启动、延迟、团战帧时间、GC 和内存趋势。模拟器截图与模拟层对象清理不能证明真机 60 FPS 或长期无泄漏。
3. 后续如需调平，先查阅设计手册和历史基线。在固定输入之外增加按英雄定位操作的对照。已有 12 局胜负回归不能推算玩家胜率。

## 关键约束与已排雷结论

### V3 跑步动作

- `output/gemini-v3/` 内有 before.apk、build.log、rebake-final.log、frames.log、packed.log、android-final.log 及验证副本。协作包 `starfall-1b9ffa4.zip` 分开提供 A1、L1 测试和文档补丁，optional 下的策略补丁仅限独立试验。原图只限本项目内部使用。不要将 V3 母图放入 V2 的目录。运行 `python -B mobile/Tools/bake_gemini_v3.py` 可单独复算。
- 逐风笔刷在普通命中和箭雨间共用，V3 中心透明度变化大，先保留原效果。盾牌没有商品定义，不占用 Shop_Items_5。两项见本地预览页的离线对照。测试包、预览、辅助脚本和补丁均不提交。

### P0 与 B1

- `output/p0-28d113f/` 内的 `build.log`、`verified-frames.txt`、`android-final.log` 和 `lane-lab/final-*.log` 是本次证据。设备包服务异常时只冷启动已核对名称的 starfall_combat，保留数据。首轮脚本因图形日志 grep 无匹配而退出，改为读取当前进程日志并单独检查错误，复测通过。头像隔离测试特意用洋红背景，与战场分开检查。
- 同一版本号存在多次本地构建，按 SHA-256 区分。本次包以 `22B3C59A` 开头。保留 Git 忽略的旧包副本 `output/p0-28d113f/before/StarfallArena.apk`，勿把补丁、日志或包体放入 Unity 资源目录。

### Gemini V2

- 不要让 Unity 向原始 `mobile/Assets/Art/GeminiAssets_V2/` 写 .meta。隔离工程、缓存、辅助脚本和打包结果在被 Git 忽略的 output/ 中。所有对照和日志以 `output/gemini-v2-integration/verification/` 为准。原图与 GardenFloor 不参与覆盖写入。
- 逐风回归最初报 `Walking at full draw must retain a stride`，蓄力时让程序步态跟随原握点解决。岩墙首测为 `horizontal gap at -0.80`，出生点旁的岸岩会遮挡墙体。现在三个方向均在同一开阔路面与无墙同帧作差，每个方向测 51 个截面。树、灌木、桥柱的前后遮挡另行测试。Portrait 测试使用洋红底作隔离，塔状态对照须用 multiview/tower-0、2、3 的实景截图。
- 上次会话中断留下隔离工程锁。确认无 Unity 进程并独占检查锁后保留旧缓存再重跑。模拟器遇到系统应用无响应和 ADB 离线，仅冷启动经核实的 starfall_combat，保留数据。未操作其他实例。未进行商店签名。

### 2.5D 立绘

保持 `GardenFloor.png` 及其 GUID、ETC2 RGBA8 和水面遮罩不变。位置 (5.69, 5.95) 在松树前、实体灌木后，验证树冠时须将两者分层。不要用旧网格描边色或实体弓骨骼判断立绘是否正常。测试包沿用 0.5.4 / 10，输出目录不入库。

- 角色和河面沿用 0.5.4 / 10。两个无 LightMode 标签的通道会导致只画深色外壳。修复前像素测试报 `Blue Hero missing lit surface`。编辑器返回的标签名会转大写，测试按大小写无关匹配。统计时关闭相机自动渲染，每帧只发一次绘制请求，否则读数会翻倍。旧版独立工程在 Git 忽略的 `output/unit-review/baseline/`，完整对照图在 `output/unit-review/final/`。不要提交输出、临时文件或 APK。

- 中桥及两岸沿用 0.5.4 / 10。场景使用两张水面纹理和两张透明图集，单位另外引用 UnitFootRings。HeroesMain 和 HeroesAndMinions 仅作参考。ContactShadowAO、PropTrimAtlas 和 04 只用于烘焙。不要恢复旧的零引用断言。插片深度按 55° 正交视角处理，调整镜头后需重新检验三路、祭坛和技能圈。

- 0.5.4 的原画用途与采样区域见 `mobile/README.md` 和烘焙脚本。源图的中路塔心、桥与对局坐标不重合。树冠外框交叠，必须沿透明间隙切分。合成时地表 Alpha 是流水强度，阴影和水纹只能改 RGB。上版独立环境资源包属于 0.5.3，本轮交付是游戏 APK。

- 单局只有一个战场。全局着色器变量 `_StarfallRiverTime` 同步地面与影子，开局由 Render(0) 重置。若将来做同时多战场预览，需隔离时钟。改动地图坐标时同步地表烘焙。地表中心覆盖 64×48 世界单位，南北各延展 8 单位后着色器按 64×64 采样。近照由同一套运行时网格生成，更新模型后先录制再运行 `python mobile/Tools/bake_hero_atlas.py`，保留原 GUID。

- 项目模拟器在仓库的 `output/avd`。启动前在根目录设置进程变量 `$env:ANDROID_AVD_HOME=(Resolve-Path output/avd).Path`，否则会报 `Unknown AVD name [starfall_combat]`。先检查是否已运行。使用 `adb -s emulator-5556 shell getprop ro.boot.qemu.avd_name` 核对名称，等待包服务可用。保留应用数据。
- 0.5.2 的逐风轻点 W、R 后等第二次触摸，右上角按钮显示“点击取消”。特效取消与招架只保留真实事件对应的短尾，不用动画回调判定伤害。两根手指的联动用 Unity PlayMode 验证。

- Unity 路径 `D:/Program Files/cowork/2022.3.62f3c1/Editor/Unity.exe`，ADB 位于 `D:/data/android/sdk/platform-tools/`。同一工程串行运行 Unity 测试和打包。编辑器退出可能重启 ADB 服务，待设备重新上线再验证安装包。
- 仅使用已核对名称及包服务的测试实例 `starfall_combat`，不要操作其他实例。ARM64 转译与软件渲染可能使冷启动和帧显示明显变慢。安装成功或进程前台都不足以证明施法成功，应比对实际画面。
- 方向位移 24、其他手势 18 个 HUD 单位起算，远拖不取消。松手在 × 区内才主动取消。保留同帧触摸起点、手选失败不改自动选敌及死亡失焦清理测试。所有战斗结算由 30 Hz 模拟推进。
- 当前包供本地测试，未做商店签名、联网或 iOS 验收。保留既有资源 GUID 和工作区改动。不要提交密钥、录帧、APK、缓存和 `output/` 下的本机辅助脚本。
