# GeminiAssets_V3 · 英雄三视角奔跑与单项候选母库

本目录独立于 `mobile/Assets/Art/GeminiAssets_V2/`，用于归档按 `mobile/docs/agent-collab/05-asset-prompts.md` 生成的 17 张原图母板（避免触发 `mobile/Tools/bake_gemini_v2.py` 对 `GeminiAssets_V2` 的 36 帧固定数量校验）。逐帧双底检视图与循环预览 GIF 保留在本机 `output/art-review/`（不入库）。

- **生成工具**：Gemini 图像生成（`image_gen:generate_image`）
- **生成日期**：2026-12-31
- **使用范围**：仅限《星辉峡谷》（Starfall Arena）本项目内部开发与接入使用，不作对外再分发。

## 目录与文件清单

### `01_HeroRunCycles/`（15 张母图，共 90 帧）
全部为 `2496 × 1664` 真透明 RGBA PNG，3 列 × 2 行等分（单格 `832 × 832`，分格线零越界）：

- **炽尾 (`ember`)**：`hero_ember_run.png`、`hero_ember_side_run.png`、`hero_ember_back_run.png`
- **澜音 (`tide`)**：`hero_tide_run.png`、`hero_tide_side_run.png`、`hero_tide_back_run.png`
- **岩芽 (`moss`)**：`hero_moss_run.png`、`hero_moss_side_run.png`、`hero_moss_back_run.png`
- **夜刃 (`dusk`)**：`hero_dusk_run.png`、`hero_dusk_side_run.png`、`hero_dusk_back_run.png`
- **焰角 (`flamehorn`)**：`hero_flamehorn_run.png`、`hero_flamehorn_side_run.png`、`hero_flamehorn_back_run.png`

### `02_VFXCandidates/`（1 张）
- `gale_impact_v01.png`：`1024 × 1024` 纯黑底 RGB PNG，四周留黑边 `10.2%`，中心留暗部避免遮挡血条，用于替代 `VFX_gale_2` 评估。

### `03_ShopIconCandidates/`（1 张）
- `shield_v01.png`：`832 × 832` 真透明 RGBA PNG，主体居中占高 `82%`，防御装备方向探索图标（未占用 `Shop_Items_5`）。
