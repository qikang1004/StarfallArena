# V1 · 混战中看清下一击落在哪里

[分工与提交](README.md) · [公共回归](00-validation.md) · [备用笔刷提示词](05-asset-prompts.md)　｜　建议分支 `view/impact-readability`

**目标**　保留现有手绘花园和角色比例。第一眼能看清自己的英雄、血条和敌方危险边缘，第二眼能看出下一次落点。先录制重叠场景，只有读图失败的地方才改。

## 本轮结果

[落点回归](../../Assets/Tests/PlayMode/TouchMatch.Overlap.cs)与[双画幅对照](../../README.md#p0-android)完成。386 对样本仅作自查，两人盲测与真机性能待补。下一击的亮边和敌方内指箭纹共用 [LandingRing](../../Assets/Scripts/View/BattleEffects.Fields.cs#L78)。

## 分镜与对照

每行分别录长屏 2340×1080 与 4∶3 平板 1024×768。固定位置、镜头、模拟步和 HUD，改前后各保留施法前、即将落地、命中、消散四个关键帧及一段连续帧。双方对调一次，避免误把英雄专色当作阵营色。

| 场景 | 需要辨认 | 优先试的改动 |
| --- | --- | --- |
| 中桥兵线，星宝 R 和逐风 R 交叠 | 哪一圈是威胁，下一击中心在哪里 | 星宝保留星形与收束终击，逐风保留风羽和连续落箭。敌方边缘加短缺口或指向纹，降低两圈内部装饰亮度 |
| 河心亮水面上蓄力、移动、松手 | 箭道朝向、锁定环和目标血条 | 给有效边界补窄暗边，缩短高亮拖尾。保持蓄力弓握点 |
| 草地与岸边，岩芽墙、英雄和小兵重叠 | 墙端点、单位脚底与前后关系 | 调整装饰透明度，保留墙轴和根部深度。若根因在环境遮挡，单列机位和对象交给场景任务 |
| 空地施放，另做取消和暂停 | 四次落星、五轮箭雨、取消后零成功效果 | 缩短装饰余辉，保留持续区域和每次落点。暂停冻结在相同阶段 |

## 实施边界

- [BattleView](../../Assets/Scripts/View/BattleView.cs#L319) 处理瞄准，[Constellation](../../Assets/Scripts/View/BattleEffects.Fields.cs#L96) 与 [Volley](../../Assets/Scripts/View/BattleEffects.Gale.cs#L227) 显示持续效果。先调共用网格上的线宽、形状与亮度，每版只改一个因素。复用 [现有笔刷](../../Assets/Scripts/View/BattleEffects.cs#L10) 和材质，不叠新的全屏泛光。
- 地面提示仍在脚环与角色之间，瞬时命中位于角色之上，沿用 [原层级](../../README.md#L95)。实际半径、脉冲和追踪中心读取 [星宝事件](../../Assets/Scripts/Core/StarbudSkills.cs#L90) 与 [逐风事件](../../Assets/Scripts/Core/GaleSkills.cs#L121)。不要从动画结束、帧计数或贴图尺寸推导伤害时间或范围。
- 独立添加 `mobile/Assets/Tests/PlayMode/TouchMatch.Overlap.cs` 和 `.meta`。复用 [空地四落点测试](../../Assets/Tests/PlayMode/TouchMatch.Garden.cs#L108) 与 [笔刷归属测试](../../Assets/Tests/PlayMode/TouchMatch.Gemini.cs#L143)。不修改 Core、输入、HUD 交互、母图或图集。

## 如何判定改善

- [x] 逐次核对落点事件的序号、中心和半径。星宝前三击与中心终击、逐风追踪期间五次落点均对齐，空地也有反馈。无目标拒绝、主动取消、暂停、死亡复活及重开无多余成功反馈。
- [ ] 取八组双画幅对照图，先隐藏文件名与事件标注，请两位未参与调色的人分别指出主角、威胁来源、下一击中心或“无落点”。再对照模拟记录。建议每人至少答对 7/8 组，且不低于旧版。有分歧保留失败图。无人盲测时单列“仅自查”。
- [ ] 血条文字与落点边缘不被装饰持续遮住。按 [QA](00-validation.md) 记录绘制调用、顶点、帧时间与 GC。若效果改善只在静帧上成立或出现明显性能退步，撤回新增装饰并保留对照。
- [x] 实际画面迭代按项目约定每轮执行 `$visual-verdict` 并将 JSON 留在本机 `.omx/state/{scope}/ralph-progress.json`，PR 写清误读点和下一次单项修改。
