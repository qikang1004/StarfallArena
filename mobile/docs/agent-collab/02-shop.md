# S1 · 购买之前就知道能否买、还差多少

[分工与提交](README.md) · [公共回归](00-validation.md) · [B1 出装试验](04-balance.md)　｜　建议分支 `shop/purchase-state`

**目标**　沿用五张商品卡、六个装备位和点一次购买。打开商店时能判断可购、差额、鞋子限购和满栏，购买后立即更新余额和相关卡片。首轮不增商品，不改属性、价格、开局资金和暂停方式。

## 本轮结果

已在 [ShopTrials](../../CoreHarness/ShopTrials.cs) 和 [双画幅 PlayMode 用例](../../Assets/Tests/PlayMode/TouchMatch.ShopState.cs) 覆盖下方场景。价格常驻，差额使用现有字库显示「再得 270 金币」。模拟器已复查买书、拒绝买剑与换人重置，详见[实测记录](../../README.md#p0-android)。

## 原有问题与写入范围

[价格和结算锁](../../Assets/Scripts/Core/MatchSimulation.cs#L83)、[背包与扣款](../../Assets/Scripts/Core/Units.cs#L227)、[界面购买与刷新](../../Assets/Scripts/UI/MatchPanels.cs#L93) 原先分散在三处。界面当前只按余额给价格着色，点击后再推断失败原因。优先写 `Units.cs`、`MatchPanels.cs` 和独立商店测试。需要改 `MatchSimulation.cs` 时等 C1 交接。

## 实施建议

1. 先在 [Progression](../../CoreHarness/Program.cs#L150) 的场景基础上新增独立 `mobile/CoreHarness/ShopTrials.cs`，覆盖下表。入口按 [协作约定](README.md) 交接。对可购与拒绝分支都保存调用前后的背包、金币、HP、MP、移速、攻击与法强。
2. 给核心增加无副作用的购买状态查询，含结果和缺少金币数。查询、实际扣款共用判断，购买时重新校验。结算与无效商品优先拒绝，正常商品保留“满栏 → 金币不足 → 鞋子限购”的原提示顺序。界面按结果显示文字，不再根据余额猜测原因。
3. 利用 [现有卡片和底栏](../../Assets/Scripts/UI/MatchPanels.cs#L53)。可购时保留价格，余额不足时显示“差 270”，限购显示“已购一双”，满栏显示“装备栏已满”。保留原价可查，卡面挤不下时将共用解释放到底栏。避免只用红绿区分。买完一次刷新全部五卡和六个槽位，不新增每帧计算。
4. 新建 `mobile/Assets/Tests/PlayMode/TouchMatch.ShopState.cs` 及 `.meta`，参考 [TouchShoppingAndUpgrades](../../Assets/Tests/PlayMode/TouchMatch.cs#L394)。长屏与 4∶3 截取开局、购后、限购和满栏，检查 [中文字体子集](../../README.md#L41) 无缺字、按钮热区与安全区。

## 验收示例

| 前置与操作 | 结果 |
| --- | --- |
| 开局 500 买书 | 法强 +70、余 80、占 1 格。350 的剑差 270。时钟仍为 0 |
| 419 和 420 分别尝试买书 | 前者差 1 且全部属性不变，后者恰好成功、余额 0 |
| 已有一双鞋，余额 240 或 260 | 前者差 20，后者显示限购，两次均不重复加速 |
| 同一次暂停连续买鞋与护符 | 500 − 260 − 220 = 20，背包两格。单击一次只有一笔交易 |
| 满六格且余额不足 | 满栏优先，不能添加第七件，金币与属性不变 |
| 阵亡时有足够金币买宝石 | 生命上限 +360，仍然阵亡。结算后再买一律拒绝 |
| 普通重开和换人重开 | 500 金币、空背包、无旧状态。对局中开店暂停，关闭后恢复 |

**后续选择**　B1 结果能解释英雄差异后，再做一行可忽略的开局建议。剑强化普攻、书提升法强、宝石偏生存、鞋与护符兼顾移速和法力。用 [现有五枚图标](../../Assets/Scripts/UI/MatchPanels.cs#L20)，不自动扣钱，不新增推荐弹窗。若后续试第六种商品，先处理 [索引 5 当前应为空](../../Assets/Tests/EditMode/MatchRules.cs#L76) 和 [脚本只切五格](../../Tools/bake_gemini_v2.py#L133) 两处约束，背包第六格本身已存在。
