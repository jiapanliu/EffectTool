# Phase 6 · 三个自动化制作实例

实拍来自 Unity Editor 隔离 VFXPreview，分辨率 640×360，120 Hz，默认正交镜头，seed 1729，未开 Bloom。每组前后对比保持镜头和时刻一致。中间帧分别用三种背景验证。图片均为 CapturePreview 的真实 PNG。

流程为 uvfx_query 查询模块、资源和源配置 → uvfx_edit 派生和 SaveEffect 批量更新 → ValidateEffect → CapturePreview → 根据画面再次 SaveEffect 并验证 → 三背景实拍 → ExportJson 与 ExportPrefab。三份源 revision 均为 3，重复导出返回相同引用。未新增专用运行逻辑。JSON 保留原 effectId，可直接 ValidateJson。在同一工程中创建新变体请使用 DuplicateEffect。

### 焰弧重斩 · EmberCrescent

[Profile](../../../Assets/UniversalVFXStudio/Generated/Automation/EmberCrescent.asset) · [Prefab](../../../Assets/UniversalVFXStudio/Generated/Automation/EmberCrescent.prefab) · [JSON](EmberCrescent.json)

| 34 tick | 58 tick | 72 tick |
|---|---|---|
| ![前段](EmberCrescentEarly0.png) | ![主体](EmberCrescentFinal0.png) | ![后段](EmberCrescentLate0.png) |
| 调整前，同中间帧 | 浅底 | 复杂底 |
| ![初版](EmberCrescentBaseline0.png) | ![浅底](EmberCrescentFinal1.png) | ![复杂底](EmberCrescentFinal2.png) |

以 Slash_Professional 为源。去掉无真实双锚输入的拖尾，保留弧带、命中子特效与余烬。固定 zoom 0.88，focus (0, 0.71, 0)。初版主带红色过满，Width 从 1.13 调到 1.02，ArcAngle 从 202° 收到 196°，压低红色和残影，拉开火星轨迹。短弧预备、黄白锋线和余烬分明。浅底外圈较淡。这是火色弧带和火星，无燃烧流体模拟。拍摄为空挥，PlayMode 另测命中。

### 紫晶护罩 · AmethystWard

[Profile](../../../Assets/UniversalVFXStudio/Generated/Automation/AmethystWard.asset) · [Prefab](../../../Assets/UniversalVFXStudio/Generated/Automation/AmethystWard.prefab) · [JSON](AmethystWard.json)

| 70 tick | 96 tick | 138 tick |
|---|---|---|
| ![前段](AmethystWardEarly0.png) | ![主体](AmethystWardFinal0.png) | ![后段](AmethystWardLate0.png) |
| 调整前，同中间帧 | 浅底 | 复杂底 |
| ![初版](AmethystWardBaseline0.png) | ![浅底](AmethystWardFinal1.png) | ![复杂底](AmethystWardFinal2.png) |

以 Shield_Professional 为源。Radius 1.42，zoom 1.12，70 tick 在 (−0.46, 0.21, −1.28) 注入 OnHit。初版命中环过曝，HitStrength 从 1.45 降至 0.86，环宽从 0.107 收到 0.061，传播速度调至 2.33，游光从 34 减到 25。亮点向环形扩散，后段仅剩边缘。浅底六角面与粒子偏弱。

### 游雷双端点 · StormCircuit

[Profile](../../../Assets/UniversalVFXStudio/Generated/Automation/StormCircuit.asset) · [Prefab](../../../Assets/UniversalVFXStudio/Generated/Automation/StormCircuit.prefab) · [JSON](StormCircuit.json)

| 12 tick | 48 tick | 94 tick |
|---|---|---|
| ![前段](StormCircuitEarly0.png) | ![主体](StormCircuitFinal0.png) | ![后段](StormCircuitLate0.png) |
| 调整前，同中间帧 | 浅底 | 复杂底 |
| ![初版](StormCircuitBaseline0.png) | ![浅底](StormCircuitFinal1.png) | ![复杂底](StormCircuitFinal2.png) |

以 Lightning_Professional 为源。zoom 1.13，from (−2.84, 0.52, 0)，to (2.65, −0.70, 0)，终点按预览时钟上下移动。路径 seed 319、更新率 23 Hz。首轮转折密且细枝断续。频率从 12 降到 7.65，NoiseAmplitude 从 0.68 降到 0.48，Width 调到 0.355，细分增至 128。主脉更连贯，浅底细枝对比仍弱，12 tick 下方一条分支超出画面。宿主需给 VFXPlayer 绑定实时端点。

[操作指南](../VFX_AI_GUIDE.md) · [测试与限制](../VFX_TEST_REPORT.md)
