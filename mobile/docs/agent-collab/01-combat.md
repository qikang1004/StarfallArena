# C1 · 移动中长按普攻的出手节奏

[分工与提交](README.md) · [公共回归](00-validation.md)　｜　建议分支 `combat/held-attack`

**目标**　让相同的触控指令在不同渲染帧率下产生相同的攻击结果。先证明是否存在差异。现阶段只有代码线索。

## 读写范围

- [AttackButton](../../Assets/Scripts/Input/AttackButton.cs#L10) 在按下时调用一次 [MatchDriver.Attack](../../Assets/Scripts/Input/MatchDriver.cs#L191)。[Advance](../../Assets/Scripts/Input/MatchDriver.cs#L93) 在每个渲染帧读取 Held、选取目标并尝试开火，之后才调用 Step。
- [Step 和 Tick](../../Assets/Scripts/Core/MatchSimulation.cs#L134) 以 30 Hz 处理移动、追击和冷却。[Fire](../../Assets/Scripts/Core/MatchSimulation.cs#L201) 检查攻击间隔、翻滚与蓄力。[现有时钟测试](../../CoreHarness/Program.cs#L189) 不能单独证明客户端长按路径一致。
- 主写新文件 `mobile/Assets/Tests/PlayMode/TouchMatch.HeldAttack.cs` 及其 `.meta`。复现后再改 `MatchDriver.cs` 与 `MatchSimulation.cs`。保留技能、装备、攻击间隔和目标优先级，归还共享文件后通知 S1。

## 最小复现

1. 复用 [双指用例](../../Assets/Tests/PlayMode/TouchMatch.cs#L365) 的输入夹具，禁用自动 Update，手动调 `Advance(dt)`。固定初始位置、指向与目标，先用星宝，再用逐风。对照站定长按、移动中长按、走出射程再返回、目标死亡后重选。保留按下一次即松手和点选追击两个对照。
2. 每段输入在相同模拟边界切换。比较 30、60、120 FPS，以及重复的 `1/60、1/60、1/15` 秒序列，每组共 0.1 秒。各组用相同总时长，切换时拆分跨界帧。固定轴值，并使目标在有效射程内存活足够多次出手。另测逐风蓄力与翻滚期间不偷射。
3. 记录出手时刻的模拟步和目标，命中另记实际掉血、盾吸收与位置。[逐风主箭](../../Assets/Scripts/Core/GaleSkills.cs#L58) 在出手时立即判定，E 后的额外箭另有延迟。被招架依然算一次出手，双箭也只算一次主动出手。必要时加仅测试使用的观测点，不在正式包逐帧写日志。保存首个分歧所在步及可重放的操作表。
4. 如复现，仅将持续攻击意图交由 Core 在固定步消费。保留首击、静止追击、移动取消追击和手动选中语义，避免与已有 Follow 重复开火。接上 [ClearInput](../../Assets/Scripts/Input/MatchDriver.cs#L300)。未复现时交付测试和输入样本即可。

## 完成条件

- [ ] 四种节奏下每次出手的模拟步、目标、命中次数一致。最终双方 HP、位置逐分量差不超过 0.0001。报告首击相对原版的变化。
- [ ] 松手后不再重复提交长按意图，已下达的追击仍按原规则处理。暂停、失焦、死亡、结算和重开后无残留长按。已发射弹体按模拟结果结算。
- [ ] 通过原有双指、取消、同帧快甩与 [QA](00-validation.md) 回归。PR 附各输入组对照表，若行为退步可独立回退实现，保留复现测试。
