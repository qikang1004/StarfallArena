# QA · 先取对照，最后验收整局

[任务索引](README.md) · [移动版构建说明](../../README.md#L172) · [构建脚本](../../build-android.ps1#L25)

**任务**　基线与候选提交各取一次同条件样本。QA 负责记录与复测，规则、美术和版本号由相应任务处理。无设备时先完成可执行的检查，将真机项标为未测。

## 怎样复现

1. 记录提交 SHA、Unity 版本、构建类型、设备型号、系统、分辨率、刷新率和画质。固定英雄、对手、路线与施法顺序。旧版记录只作历史参考。
2. 规则改动先在仓库根目录执行 `dotnet run --project mobile/CoreHarness/CoreHarness.csproj -c Release`。检查 [MinionBalance](../../CoreHarness/Program.cs#L289)、[FullMatch](../../CoreHarness/Program.cs#L250) 与 [Stress](../../CoreHarness/Program.cs#L577) 的实际结果。六英雄共 12 场双向回归，另有 36 场 AI 放置回归，逐组确认。
3. 移动版交付按下面的命令串行跑测试与构建。[V2](../../Assets/Art/GeminiAssets_V2/) 和 [V3](../../Assets/Art/GeminiAssets_V3/) 母图仅作离线处理。下方从已提交版本生成独立副本，避免 Unity 写入母图目录。验证本地改动时，把修改的脚本、派生资源和对应元数据一并同步进副本，注明基线和差异。

```powershell
$rev = git rev-parse HEAD
$run = Join-Path $env:TEMP ("starfall-" + [guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $run | Out-Null
$zip = Join-Path $run 'mobile.zip'
git archive --format=zip -0 --output=$zip $rev -- mobile ':(exclude)mobile/Assets/Art/GeminiAssets_V2/**' ':(exclude)mobile/Assets/Art/GeminiAssets_V3/**'
if ($LASTEXITCODE -ne 0) { throw '导出提交失败' }
Expand-Archive -LiteralPath $zip -DestinationPath $run -ErrorAction Stop
$oldRecord = $env:STARFALL_RECORD
Push-Location $run
try {
    $env:STARFALL_RECORD = '1'
    powershell.exe -NoProfile -File mobile/build-android.ps1 -Test
    if ($LASTEXITCODE -ne 0) { throw '检查 output 下的测试与构建日志' }
    Write-Output "$rev  $run\output"
} finally {
    $env:STARFALL_RECORD = $oldRecord
    Pop-Location
}
```

已有不含母图库的独立验证副本时，可直接在其根目录设置 `$env:STARFALL_RECORD='1'` 并运行 `powershell.exe -NoProfile -File mobile/build-android.ps1 -Test`。编辑器路径不同时使用脚本的 `-Editor` 参数。同一 Unity 项目一次只跑一个测试或构建进程。编辑器、Android 模块与包缓存需在本机可用。

**输出检查**　在实际运行目录查看 `output/EditMode.xml`、`output/PlayMode.xml`、`output/android-build.log` 与 `output/mobile/StarfallArena.apk`。核对所有测试均运行通过、警告变化、签名类型、对齐、包名 `com.starfallarena.mobile`、版本和 ARM64。记录 APK 字节数和 SHA-256。调试签名只用于测试。复核后按需清理自己创建的临时副本。

## 一局验收路线

| 环节 | 操作 | 应看到的结果 |
| --- | --- | --- |
| 开局 | 开商店，买书，关店，先取消一次瞄准，再推摇杆 | 500 → 80，装备一格。购物与取消不启动时钟，首次移动启动 |
| 对线 | 左手持续移动，右手普攻、拖 Q、滑入取消区再移出并松开。另做一次在取消区松开 | 触点独立，恢复瞄准后正常施放，取消无消耗、冷却或成功特效 |
| 中断 | 长按中暂停、切后台，阵亡再复活，重新进入商店 | 输入释放，暂停时画面与模拟冻结，复活无旧操作，购装不复活 |
| 推塔 | 分别选择上中下路，破坏其中一塔后攻击水晶 | 保护只在破塔时解除，水晶摧毁后战局锁定，胜负与统计正确 |
| 再来一局 | 原英雄重开，再换人重开，另跑放置局 | 不残留装备、召唤物、标记、特效或指令。主动推进与 AI 进攻均可结算 |

## 画面与帧时间

- **编辑器**　复用 [RecordMiddleLaneBattle](../../Assets/Tests/PlayMode/TouchMatch.Garden.cs#L14)。对局 1.40 秒、星宝 R 瞄准、含 HUD，长屏 2340×1080 和平板 1024×768。保留 `output/unit-review/battle-*.png`，预热三帧后记录五帧绘制调用与顶点数。另按各卡补充连续帧，单截图不能证明时序。
- **模拟器**　检查实际安装包、冷启动、商店、换人、触控和暂停恢复。记录图形后端与是否转译。单点操作不能代替双指测试。
- **真机**　长屏手机与 4∶3 平板分别取样。同机固定画质、刷新率和温度区间，预热一局，关闭录帧后在中桥兵线重叠、双方交替施法场景采集 3 × 60 秒，短局补跑并剔除加载和暂停。记录每段帧时间 P50/P95、超过 33.3 ms 的帧占比、GC 分配及回收次数。性能采样若需开发构建，单列并保持对照一致。在第 1／5／10 次重开后相同稳定机位记录进程内存，连续上升时复跑并查驻留对象。
- **判断**　目标 60 FPS，建议以 P95 ≤ 16.7 ms 作为本轮目标。若未达到或候选三段中至少两段 P95 比基线高出 10% 以上，保留原始结果并排查瓶颈，再决定是否接受新增表现。10% 为提议的排查阈值。设备或采样工具不足时写“未测”，不可填 0。

| 提交 / 环境 | 设备与画幅 | 场景 / 轮次 | P50 / P95 毫秒 | 慢帧占比 | GC 字节/帧、回收次数 | 重开内存 MiB | 包体字节 | 证据与未测项 |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 28d113f + P0 / Unity D3D11 | 2340×1080、1024×768 | 中桥 1.40 秒，预热 3 帧后取 5 帧 | 未测 | 未测 | 未测 | 未测 | — | 绘制调用 100、94，和基线相同 |
| 28d113f + P0 / 调试签名 | API 36 模拟器，2340×1080 | 冷启动、购买、换人、施法、暂停与重开 | 未测 | 未测 | 未测 | 未测 | 44,453,676 | [实测与签名](../../README.md#p0-android)，APK 摘要一致 |
| 1b9ffa4 + A1 / Unity D3D11 | 2340×1080、1024×768 | 630 张连续帧，12 张侧跑图，中桥同机位各 5 帧 | 未测 | 未测 | 未测 | 未测 | 46,677,153 | [V3 实测与打包](../../README.md#v3-runs)，绘制调用仍为 100、94 |
| 1b9ffa4 + A1 / Android Debug | API 36 模拟器，2340×1080，ARM64 转译 | 买书、拒绝买剑、切换炽尾、分段拖动、Q、暂停和重开 | 未测 | 未测 | 未测 | 46,677,153 | [安装与复测](../../README.md#v3-runs)，两次暂停截图一致。首次短滑未触发，日志有跳帧提示 |
| 实体手机与平板 | 待接入 | 各 3 × 60 秒 | 未测 | 未测 | 未测 | 未测 | — | 未连接实体设备 |
