# Universal VFX Studio · 资源目录

## 2026-12-13 · 独立插件分发

专业展示场景改用 Content/Professional/StageSwing.anim 和 StageLighting.asset。通过 Unity API 按工程既有挥动的 Z 轴时间、角度和切线制作，保留 0.30、0.50 秒事件。Volume 使用 Bloom 和 Neutral，两份原 DiagonalSlash 资源均未移动。项目内部使用，外部分发仍须核实来源许可。

## Phase 7 · 构建引用和内存

[并发场景](../../Assets/UniversalVFXStudio/Samples/ConcurrencyStage.unity) 直接引用 Generated 的六个 VFXPlayer Prefab，由 Prefab 引用 Profile，沿材质、纹理、子特效进入专用构建。沿用 Phase 5 原创资源与原导入参数，未新增外部图、材质或模型。Editor DX11 中九张 Professional 贴图均为 RGB24。Profiler.GetRuntimeMemorySizeLong 对 Plume64 返回 29,360,808 B，三张 512² 各 2,447,355 B，五张 256² 各 612,347 B。该 Editor 对象读数不能当作 Player 显存。若目标设备内存受限，优先做 Plume64 压缩、色带和跨帧衔接的 A/B 实测。

测试留档位于 Documentation/UniversalVFXStudio/Phase7。生成的 Player 仅供测试，构建目录不属于素材库。禁止自动清理按用户命名的资源。

## Phase 6 · 发现与生成物

ListAvailableResources 首次列出 142 项，含 77 个源配置。id 使用 AssetDatabase GUID 与 local file ID，标签沿用 Unity labels，路径用于展示或过滤。新交付物为 [3 个源和 3 个宿主](../../Assets/UniversalVFXStudio/Generated/Automation)，均复用工程 Phase 5 原创样板及其已有引用。未导入第三方资源。生成命令的网格、线性纹理与材质只在测试时创建，已清理。截图与可交换文档见 [Phase6](Phase6/Review.md)。

## Phase 5 · Content/Professional

[目录](../../Assets/UniversalVFXStudio/Content/Professional) 新增 9 张原创程序贴图和 5 份材质。Editor/ProfessionalPresets.Map 和各分部类保存生成公式。PNG 采用 RGB24 线性数据、Bilinear、无压缩，导入后不可读。除图集外使用 Mipmaps。

| 纹理 | 尺寸与寻址 | 用途 |
|---|---|---|
| Edge、Wake | 256² Clamp | 外缘权重、双点前端柔化 |
| Silk | 512² Repeat | 弧面和拖尾的周期纤维 |
| Plume64 | 2048² Clamp，无 Mipmaps | 8×8，左上开始，每帧 256²，32 fps，周期相位、侧舌、卷曲和密度侵蚀 |
| Incandescence、Lagoon | 256² Clamp | 火焰温度色带、水纹深浅色带 |
| Whitecaps、Eddy | 512² Repeat | 断续白沫、连续弯曲水纹 |
| Banks | 256² Clamp | 柔化水体两端与两侧 |

Jet、Jade、Cinder、Brook、Ion 分别服务弧带、护罩、火焰、水体、雷电，使用现有家族。复用原 Content、Library、内置 Primitive、Samples/Contour、项目 DiagonalSlash/Animations/Diagonal Cut.anim 和 Art/Preview Post Processing.asset。未下载外部美术或新增包。原项目资源仅在工程内引用，未核实独立转售或再分发许可。自制火焰用于风格化表现，写实烟火保留原图集导入入口。

## Phase 4 · 专项资源

Presets/Advanced 含 Aegis、LiveArc、Mirage、Current、PulseAtlas、Pressure。Content/Advanced 含 Prism、ShardLight、ArcLight、Heat、Tide、Pressure 和 Contour。Samples/AdvancedStage.unity 只使用这些预设、内置几何与现有程序纹理。背景等高线由 Samples/Contour.shader 数学生成，提供 DepthOnly 和 DepthNormalsOnly。生产入口 Editor/AdvancedPresets.Create 仅用于首次建立缺失样板，已存在的场景拒绝覆盖。

复用 Library/VectorFlow、RippleNormal、Erosion、Hexagon、Soft、PulseSheet 与 Content/Flow、Spark。纹理来源与导入沿用下表。PulseAtlas 使用 512²、4×4、Linear、Clamp、Bilinear、无 Mip Maps 的标量图集。新标量图集建议 R 通道、关闭 sRGB、关闭压缩先核对串色。法线使用 Normal Map，流场使用 Linear Repeat。外部资产从 Unity Inspector 导入，不自动重写外部导入器。

火焰或烟雾成品建议提供有授权、中心固定、曝光连续、无黑边的 2048² 8×8 图集，每格 256²、边缘预留 2–4 像素，16–30 fps。循环需首尾连续。当前 Shader 选择单通道密度配 HDR 染色和 Ramp。需要原彩、独立发光或多通道光照时保留外部材质路径。未引入外部火焰序列帧或 VFX Graph。

## Phase 3 · 组合资产

[WardSweep.asset](../../Assets/UniversalVFXStudio/Presets/WardSweep.asset) 和 [WardSweep.prefab](../../Assets/UniversalVFXStudio/Generated/WardSweep.prefab) 为工作台验收用六层组合，引用项目现有 MVP 程序资源，没有新增贴图、外部包或授权素材。4 秒循环，蓝色护罩两轮，0.4 秒发动暖色弧光，Shell 有 Emission 曲线。资源页的预设缩略图按源效果采样，Module / Layer 共用源图。外部 Mesh、Texture2D、Material 和根含 ParticleSystem 的 Prefab 从 Assets 读取。标签来自 AssetDatabase，手动管理使用原生 Inspector。


## Phase 2 · Content/Library

均为 Editor/LibraryAssets.cs 数学生成或内置 URP Shader。Create 只补缺少的资源。无第三方下载或付费依赖。

| 文件 | 用途和导入 |
|---|---|
| VectorFlow、RippleNormal、Erosion、Hexagon | 周期波形 RG 流场、法线、溶解噪声、六边形遮罩。256² Repeat，RippleNormal 为 Normal Map |
| EmberRamp、Streak、Ring、Impact、Soft | 暖色渐变、横向拉丝、同心环、放射冲击、软粒子。256² Clamp |
| PulseSheet | 512² Clamp，4×4 程序扩散脉冲，关闭 Mipmaps 降低串帧 |
| Shard.asset | 自建五顶点碎片，用于 Custom 和 Mesh 粒子 |

PNG 线性、双线性、无压缩、关闭 Read/Write，除 PulseSheet 外开 Mipmaps。Spark 沿用 MVP。Presets/Library 包括 Sparks、Streaks、Embers、Smoke、Fragments、Drops、Splash、Mist。Embers 写 Custom1，Drops 为世界空间。烟和雾为程序软片，影视级流体序列帧需另行导入有授权的图集。

## Phase 1 历史记录

均在 Assets/UniversalVFXStudio 下。Editor/MVPResources.cs 使用数学函数和 Unity PerlinNoise 生成灰度纹理，未引入商业素材。Content 下 PNG 为 256²、线性数据、双线性过滤、Mipmaps 开、无压缩、CPU 不可读。

| 文件 | 用途 | 寻址 |
|---|---|---|
| Noise.png、Flow.png | 护罩细节、弧面方向流动和溶解 | Repeat |
| Feather.png、Spark.png、Gradient.png | 弧面羽化、粒子亮心、圆环渐变 | Clamp |

Content/Alpha.mat、Additive.mat、Surface.mat 共用 VFX_Unlit。Presets 下 Slash_MVP.asset 与 Shield_MVP.asset 为编辑源，Generated 下同名 Prefab 持有引用。Samples/MVP.unity 使用 Stage.mat 和 Stage.shader 作为对照背景。MVPPresets.Create 是首次创建工具，已有预设时拒绝覆盖，编辑请用工作台。
