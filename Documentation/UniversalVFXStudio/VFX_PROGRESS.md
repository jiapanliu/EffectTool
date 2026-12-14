# Universal VFX Studio · 续接入口

## 2026-12-13 · 独立插件分发

已通过同版本独立工程验收。完整发布包 UniversalVFXStudio.unitypackage 共 248 项，使用工作台“导出完整插件”重新生成。手动编辑不要求安装 MCP 或 JSON。后续入口为实际目标项目的相机和渲染管线适配，未自动更改设置。

## 2026-12-12 · 单特效 UnityPackage 导出完成

现有工作台新增[导出 UnityPackage](VFX_EFFECT_GUIDE.md)，可生成或复用同源 Prefab。三项专项测试和同版本独立 URP 工程六样板导入播放通过，详情见[测试记录](VFX_TEST_REPORT.md)。未改变 Phase 7 的目标平台验收状态。

## 2026-12-12 · Phase 7 部分完成，停止

[最终验收清单](Phase7/Review.md) · [并发实测](Phase7/Performance.md) · [安装与接入](Phase7/Integration.md) · [工作台](VFX_EFFECT_GUIDE.md)

| 项目 | 状态 | 入口 |
|---|---|---|
| 7.1 | 部分完成 | ConcurrencyStage，四组可复验原始数据，未获得 GPU 计时和逐像素过绘 |
| 7.2 | 完成本轮优化 | VFXPool、EventRouter、DynamicGeometry、Lightning。保留每层 MPB 和透明排序 |
| 7.3 | 功能完成，正式预算阻塞 | 三档策略、工作台与 AI 预览、辅助层筛选、距离隐藏及池容量 |
| 7.4 | 当前平台通过，长测未完成 | EditMode 55/55、PlayMode 7/7，Windows Development 构建和运行通过 |
| 7.5 | 部分完成 | 六个样板三档三背景及首尾实拍，High 对照一致。正式相机和人工美术复核未完成 |
| 7.6 | 完成 | 各专项文档、QualityDetail 扩展示例、风险、路线与复跑说明 |

下一次授权后优先在实际目标场景测雷电峰值和 GPU 时间。下方为各阶段历史快照。

## 2026-12-12 · Phase 6 自动化制作闭环通过，停在本阶段

[Codex 操作指南](VFX_AI_GUIDE.md) · [API、JSON 和失败恢复](VFX_AUTOMATION.md) · [三套样板与实拍](Phase6/Review.md) · [测试记录](VFX_TEST_REPORT.md)

6.1 完成九模块与真实资源发现。6.2 实现同源批量编辑、资源产品与隔离预览。6.3 实现文档往返、v0 输入迁移和增量命令。6.4 在现有 Unity MCP 注册并调用 uvfx_query、uvfx_edit。6.5 已通过工具完成焰弧重斩、紫晶护罩和动态游雷，源和 Prefab 位于 [Generated/Automation](../../Assets/UniversalVFXStudio/Generated/Automation)。

EditMode 47/47、PlayMode 6/6。80 份配置逐份验证 JSON 语义。当前不自动进入下一阶段。实际目标相机、手工资产冲突和最终视觉决策仍需人工确认。

## 2026-12-12 · Phase 5 功能验收通过，视觉待人工复核

打开 [ProfessionalStage](../../Assets/UniversalVFXStudio/Samples/ProfessionalStage.unity) 进入播放，或在 Tools → Universal VFX Studio 顶部「样板」选源。六套主样板、HitImpact 和 Shield_Amber 都有 Profile 和 VFXPlayer Prefab。[制作与参数](VFX_EFFECT_GUIDE.md) · [运行调用](VFX_API_REFERENCE.md) · [分项评分与复用统计](Phase5/Review.md) · [16.2 秒实录](Phase5/Playback.mp4)

![主体、锋线或辅助层、合成](Phase5/Layers.png)

5.1 斜斩按 Diagonal Cut 事件取时，空挥与命中分离。5.2 护罩区分正常关闭与破碎。5.3 光波区分演示位移与 target 跟随。5.4 为火焰制作 64 格循环密度图集。5.5 水流用路径两端定位粒子。5.6 雷电使用端点、分叉和动态能量变化。5.7 工作台入口、配置变体、复用与回归已完成。

EditMode 40/40、PlayMode 5/5，77 份配置通过依赖检查。浅底对比、细枝、烟雾和游戏实景适配见[限制](VFX_KNOWN_ISSUES.md)。本次停在 Phase 5。

## 2026-12-12 · Phase 4 当前工程专项通过

打开 [AdvancedStage.unity](../../Assets/UniversalVFXStudio/Samples/AdvancedStage.unity) 播放，或在 Tools → Universal VFX Studio 打开 [Aegis](../../Assets/UniversalVFXStudio/Presets/Advanced/Aegis.asset)，展开右侧「测试事件与端点」。[操作说明](VFX_EFFECT_GUIDE.md) · [工作台实拍](Phase4/Workbench.png) · [测试记录](VFX_TEST_REPORT.md) · [兼容限制](VFX_KNOWN_ISSUES.md)

![六个专项预设](Phase4/Stage.png)

| 切片 | 实现 |
|---|---|
| 4.1 | Shaders/VFX_Distortion 与 Runtime/Rendering/ScreenInputs，按相机选择场景色或降级 |
| 4.2 | VFX_Surface、Family.hlsl 与 Ripple，法线、交界、软粒子、流动、四槽命中 |
| 4.3 | Geometry/Lightning 与 Rendering/Flipbook，动态分支、HDR 核心、三种播放方式 |
| 4.4 | Runtime/Events，时段、事件、表现通知、子实例与停止回收 |
| 4.5 | Editor/StudioEvents、AdvancedPresets、AdvancedVerification 与 Samples/StageInputs，六个真实运行时预设 |

EditMode 35/35、PlayMode 4/4，当前 DX11 编译消息为零。未改全局 Renderer，未安装 VFX Graph。独立 Player、其他设备、性能与成品火焰素材均未签收。旧 Slash_MVP 写盘差异见风险记录。停在 Phase 4，后续阶段需新指令。

## 2026-12-12 · Phase 3 已通过当前工程验收，停止在本阶段

**入口**　Tools → Universal VFX Studio。打开 [WardSweep.asset](../../Assets/UniversalVFXStudio/Presets/WardSweep.asset)，在 0.575 秒与 2.575 秒观察六层组合。对应 [Prefab](../../Assets/UniversalVFXStudio/Generated/WardSweep.prefab) 可以独立于工作台播放。[操作说明](VFX_EFFECT_GUIDE.md) · [工作台实拍](Phase3/Workbench.png) · [测试记录](VFX_TEST_REPORT.md) · [限制](VFX_KNOWN_ISSUES.md)

| 子任务 | 交付 |
|---|---|
| 3.1 | UI Toolkit 分栏与工具条，原生动态 Inspector，稳定选择、命令、分组、启停、静音独奏、注册行为和自定义 Drawer |
| 3.2 | URP PreviewRenderUtility、视角与画幅对照、三种背景、比例人和网格 |
| 3.3 | 120 Hz 时间尺、多轨拖动、局部速度和轮次、曲线渐变、材质向量与发光增益 |
| 3.4 | 七类资源、Unity 标签与检索、拖放和依赖提示、预设组合与生成物来源保护 |
| 3.5 | 预览内几何与发射手柄、取消与撤销、关窗和重载恢复、样板运行复验 |

Phase 1/2 基线复跑 19/19、2/2。Phase 3 最终 EditMode 25/25、PlayMode 3/3，工作台已关闭，起始 LibraryShowcase 场景未变脏。未做独立 Player、正式游戏镜头、移动设备或性能签收。不自动进入下一阶段。

## Phase 2 历史记录


**2026-12-12 · Phase 2 实现已落盘，首轮实拍完成，修正后 Unity 最终验收待复跑。**

入口为 [LibraryShowcase.unity](../../Assets/UniversalVFXStudio/Samples/LibraryShowcase.unity)，六页包含 52 个示例与 8 个粒子预设。第六页右下可用 Power 同步控制材质、运动和粒子。全部共用 Tools → Universal VFX Studio、VFXProfile 和 VFXInstance。

| 子任务 | 实际路径与结果 |
|---|---|
| 2.1 | Runtime/Geometry，16 种形状、六种顺序修改器、MeshAudit、静态租约和动态缓冲 |
| 2.2 | VFXPath、DynamicGeometry 与 WeaponTrail，弧长和截面、双点历史、动态端点与控制点 |
| 2.3 | Shaders 与 Editor/VFXShaderGUI，四个 URP 家族、公共 Includes、三种混合和外部属性 |
| 2.4 | Content/Library、Presets/Library、Editor/LibraryAssets，程序纹理、网格、Shuriken 预设 |
| 2.5 | Runtime/Motion 与 VFXInstance，13 种运动步骤、参数覆盖、多层映射和冲突检查 |

MCP 在展示场景进入 Play Mode 后连续掉线，最后的停止和恢复场景未确认。五个程序集独立编译通过，首轮渲染和后续改动分别记录在[测试报告](VFX_TEST_REPORT.md)。恢复后先执行报告中的两个程序集和三背景复查，再判定 Phase 2。未进入 Phase 3。

## Phase 1 历史记录 · 2026-12-11

入口为 Tools → Universal VFX Studio。模块根目录为 Assets/UniversalVFXStudio。打开 [MVP 样板](../../Assets/UniversalVFXStudio/Samples/MVP.unity)，进入播放模式，R 重播挥砍，空格开关护罩。

| 子任务 | 实际成果 |
|---|---|
| 1.1 | 五个独立程序集、稳定 ID、Profile、Layer、模块注册与编辑命令 |
| 1.2 | VFXInstance、VFXPlayer、120 Hz 手动或引擎时钟、一次与循环播放、参数覆写与包络 |
| 1.3 | Arc、Ring、Sphere、Ribbon、网格租约、URP Shader、三种效果材质和五张程序纹理 |
| 1.4 | Shuriken、统一工作台、Undo、独立预览、保存与 Prefab 生成 |
| 1.5 | Presets 与 Generated 下的 Slash_MVP、Shield_MVP，Samples/MVP.unity。EditMode 10/10，PlayMode 1/1 |

[制作指南](VFX_EFFECT_GUIDE.md) · [接口](VFX_API_REFERENCE.md) · [模块](VFX_MODULE_REGISTRY.md) · [Shader](VFX_SHADER_REFERENCE.md) · [资源](VFX_RESOURCE_LIBRARY.md) · [测试](VFX_TEST_REPORT.md) · [限制](VFX_KNOWN_ISSUES.md)

后续先复跑两个测试程序集，再按用户给出的范围选首个子任务。未做独立 Player 构建、性能验收、正式战斗镜头适配或成品美术。不要据此自动开启下一阶段。

## Phase 0 历史记录

| 项目 | 结果 | 依据 |
|---|---|---|
| 0.1 工程审计 | 已核对版本、程序集、平台、管线、相机、资产、现有实现及风险 | [工程基线](VFX_AUDIT.md) |
| 0.2 MCP 审计 | 已枚举工具和资源，实测只读查询、临时预览、渲染回读及回收 | [测试 P0-01 至 P0-10](VFX_TEST_REPORT.md) |
| 0.3 架构与数据流 | 已确定唯一配置源、模块写入权、实例隔离、时间和命令契约 | [架构设计](VFX_ARCHITECTURE.md) |
| 0.4 技术路线 | 已选独立模块、程序集依赖、最小 Shader / Mesh / Shuriken / 工作台路径 | [样板分步门槛](VFX_ROADMAP.md) |
| 0.5 文档与验收 | 已建立[模块规范](../../AGENTS.md)、审计、架构、路线、进度、[风险](VFX_KNOWN_ISSUES.md)及测试记录 | 本目录与根目录 AGENTS.md |

**本轮交付范围**　新增说明文档。原 .agent、Assets、LocalPackages、Packages、ProjectSettings 和原根文件保留。未新增系统代码、工作台、Shader、测试程序集、Prefab、样板场景或预设。无待清理的探针文件。

**待确认**　没有 Git 基线，未见正式游戏相机与战斗平面。原斩击 Shader 有两条编译器警告，未修改。Console 查询无错误或警告。测试发现仅有根节点，未跑项目套件或 Player。以上均已在本阶段记录，不阻止架构验收。
