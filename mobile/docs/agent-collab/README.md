# 星辉峡谷 · Git 协作任务

[主计划](../OPTIMIZATION_ROADMAP.md) · [项目约定](../../../AGENTS.md) · [验证与交付](00-validation.md) · [素材提示词](05-asset-prompts.md)

每张卡可以单独分给一个 agent。下表按依赖排序，分支名是建议值。任务进度以各自的 PR 为准，避免所有人同时编辑这个索引。读代码和跑对照可并行，涉及同一文件的修改按下表交接。

| 卡片 | 建议分支 | 主要写入范围 | 开始和合入顺序 |
| --- | --- | --- | --- |
| [QA · 取基线和集成验收](00-validation.md) | `qa/mobile-baseline` | 本地录制与 PR 验证记录，集成人维护移动版说明 | 第一批，先在基线提交取样，最后用合并结果复测 |
| [C1 · 走位普攻](01-combat.md) | `combat/held-attack` | `Input/MatchDriver.cs`、必要时 `Core/MatchSimulation.cs`、独立 PlayMode 测试 | 第一批，先复现。C1 交还共享文件后 S1 再改同一文件 |
| [S1 · 商店购买状态](02-shop.md) | `shop/purchase-state` | `Core/Units.cs`、`UI/MatchPanels.cs`、独立商店测试 | 第一批可先写用例和界面。若需改 `MatchSimulation.cs`，先同步 C1 的结果 |
| [V1 · 团战可读性](03-visual.md) | `view/impact-readability` | `View/BattleEffects*.cs`、`View/BattleView.cs`、独立截图测试 | 第一批，QA 保存对照后改表现，可独立提交 |
| [B1 · 出装与节奏](04-balance.md) | `balance/openings` | `mobile/CoreHarness/OpeningTrials.cs`、`mobile/docs/BALANCE.md` | 可先在固定基线复现实验。C1、S1 合入后重新跑一轮，单独报告差异 |
| [A1 · 跑步验收](05-asset-prompts.md#v3) | `art/hero-runs-v3` | `Tools/bake_gemini_v3.py`、`RunCycles/`、`View/ArenaArt.cs`、导入与跑步测试 | 已有五套新增动作。按 QA 清单复核真机，候选笔刷和盾牌独立评审 |
| [L1 · AI 三路推进](06-lanes.md#split-push) | `ai/lane-choice` | [分推测试](../../CoreHarness/SplitPushTrials.cs)，候选策略只在独立工作树改 `Core/LaneAI.cs` | 已复测 108 组。保留主线 AI，下一项核查红兵进塔和选路的时机 |

表中 `Core/`、`Input/`、`UI/`、`View/` 均在 [mobile/Assets/Scripts/](../../Assets/Scripts/) 下。新文件名为建议值。每位执行者只领取一张卡，先读对应的限制与验收。

## 直接发给 agent

把示例里的编号、路径、分支替换成上表同一行。优先把完整文档提交到共享基线，确保另一台机器能从 Git 读到这些文件。

```text
在星辉峡谷 Unity Android 项目执行 C1。先读根目录 AGENTS.md、
mobile/docs/OPTIMIZATION_ROADMAP.md 和 mobile/docs/agent-collab/01-combat.md。
在独立工作树的 combat/held-attack 分支工作，先报告基线 SHA 和复现结果。
按卡片边界修改并验证，保留其他人的改动。若需要共享文件，先在 PR 里标出依赖。
提交说明列出改动、简化、实测与未测、证据和回退方式。不要合入主分支或发布安装包。
```

复核现有动作时可以直接发送下段。

```text
按 mobile/docs/agent-collab/05-asset-prompts.md 的 V3 清单复核 A1。
检查五种新增外观三视角跑停、转向、施法和焰角镜像，优先看夜刃武器与焰角首尾衔接。
记录设备、问题外观、方向、帧号及对照，未测项留空。保留母图，不混入装备或笔刷改动。
```

## 用独立工作树领取任务

在仓库根目录使用 PowerShell。示例假定文档已进入远端 main。若文档在规划分支，把 `$base` 换成包含任务卡和已合入前置改动的远端分支或提交。已有同名本地分支时去掉 `-b`，把最后一个参数换成该分支名。

```powershell
git fetch origin
$base = 'origin/main'
git show "${base}:mobile/docs/agent-collab/01-combat.md"
git worktree add -b combat/held-attack ../starfall-c1 $base
Set-Location ../starfall-c1
git status --short --branch
git rev-parse HEAD
```

每张卡使用不同目录和分支。若 agent 在不同机器上，各自在自己的克隆里开分支即可。需要同步前置 PR 时先提交本卡改动并检查工作区，按仓库习惯合入最新共享基线。不要覆盖别人的分支历史。

## 文件归属和交付

- 同一个 PR 内先加能复现的测试，再提交最小改动。C1 若没有复现，可以只交测试和记录。测试、素材接入、数值调整各自可单独回退。
- `mobile/CoreHarness/Program.cs` 的入口由集成人串行维护。新增专项测试使用独立类，PR 中提供调用语句和实跑证据。集成人在合并前把入口接好并验证它确实执行。不能把未调用的测试算作通过。
- Unity 用例优先新增 `mobile/Assets/Tests/PlayMode/TouchMatch.<主题>.cs` 局部类，随新文件提交对应的 `.meta`。原有 GUID、母图库与现有脚本保持不变。不要顺手提交场景、版本、项目设置或换行差异。
- `mobile/README.md`、`mobile/docs/GAME_DESIGN.md`、发包配置和公共测试入口由集成人维护。碰到写入范围重叠，在 PR 注明所需符号与依赖提交，不复制一套规则绕过冲突。
- 各自分支提交前运行 `git diff --check`，逐项暂存后运行 `git diff --cached --check` 和 `git diff --cached --stat`。使用 [Lore 提交规范](../../../AGENTS.md)，首行说明原因，正文说明约束，尾部按实填写 `Tested:` 与 `Not-tested:` 等字段。
- 截图、视频、测量日志、APK、密钥、Unity 缓存不入库。PR 附可分享的对比图或访问受控的证据地址，并把关键数值写进正文。其他人无法通过 Git 访问本机的 `output/`。可复用的正式资产与来源按 A1 管理。

## PR 描述模板

```markdown
### 目标与范围
- 卡号 / 基线 SHA / 依赖 PR / 改动文件 / 删除或复用的逻辑

### 对照
- 操作步骤 / 改前结果 / 改后结果 / 是否满足卡片标准
- CoreHarness、EditMode、PlayMode、包体检查的命令与真实结果
- 设备、分辨率、构建类型、数据和可访问证据

### 风险与回退
- 未测项及原因 / 涉及的共享文件 / 回退哪个提交 / 回退后如何复核
```

集成人在合并后的同一提交按 [QA 清单](00-validation.md) 重跑。若单卡通过而合并后失败，先在各个合入点复跑失败用例，再单独回退引起差异的提交，保留其他已通过的任务。
