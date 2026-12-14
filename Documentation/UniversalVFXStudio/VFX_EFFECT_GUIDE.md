# Universal VFX Studio · 从工作台到运行时

## 2026-12-13 · 独立插件分发

在 Tools > Universal VFX Studio 点“导出完整插件”。目标工程先启用 URP，导入全部包内容，或原样迁入 Assets/UniversalVFXStudio 及 .meta。重载后点“环境检查”。手动编辑无需 MCP。JSON 自动化和 MCP 版本见插件 README。水面泡沫需要相机深度和 After Opaques 等足够早的深度，扭曲需要不透明纹理。请检查实际相机使用的 Renderer。全包会包含目录内自制内容和测试，跳过无引用的空白草稿，已有同名资产请先核对。

## 导出单个特效到其他 URP 工程

1. 在 Project 选一个 VFXProfile（如 Presets/Professional/Slash_Professional.asset），再打开 **Tools / Universal VFX Studio**。也可在工作台内点「打开」。核对顶部配置名，按钮导出整份当前配置。
2. 在「导出 Prefab」旁点 **导出 UnityPackage**，选择工程外的 .unitypackage 文件。当前配置有修改时可选「保存并导出」或取消。子配置、材质等引用有未保存修改时，按提示先单独保存。首次会在 Generated 生成同名 Prefab，后续复用同源宿主。手改或同名冲突时保留原文件，先检查宿主与路径。
3. 在已启用 URP 的目标工程用 **Assets → Import Package → Custom Package…** 选择文件。首次导入保留全部勾选。已有同名框架时先核对版本和本地改动，共享脚本与 Shader 只保留一套。包内有运行时代码、Profile、子特效和所用资源，制作工作台留在源工程。
4. 等待编译完成，从 Assets/UniversalVFXStudio/Generated（或原先的自定义导出目录）将 Prefab 拖进相机可见范围，进入 Play 即播。斜斩、光波的命中由游戏发 OnHit，目标和端点由目标场景绑定。业务脚本使用 asmdef 时引用 UniversalVFXStudio.Runtime。构建时应由场景或资源系统引用 Prefab。

同版本 Unity 2022.3.62f3c1、URP 14.0.12 通过六样板导入播放。目标工程需自行配置 URP，相机、后处理和品质设置沿用目标工程。参见[接入示例](Phase7/Integration.md)和[导出边界](VFX_KNOWN_ISSUES.md)。

## Phase 7 · 从零开始与接入游戏

[安装、首个弧光、Prefab、对象池、三档策略、新模块与 Shader 扩展](Phase7/Integration.md) · [六样板实拍](Phase7/Review.md) · [并发场景和测量](Phase7/Performance.md)。

Tools / Universal VFX Studio → 选择样板 → 相机对照左侧切换 High、Medium、Low。新建的“辅助层品质”只给次要输出使用。导出前检查深底、浅底、舞台和实际相机，复测命中、停止与拖尾。

## Phase 6 · AI 制作与工作台接续

在 [Generated/Automation](../../Assets/UniversalVFXStudio/Generated/Automation) 选中 EmberCrescent、AmethystWard 或 StormCircuit 的 .asset，再打开 Tools → Universal VFX Studio。工作台照常编辑和保存。对应 .prefab 保留同源引用。紫晶护罩用测试面板发送 OnHit，游雷启用动态双端点。工作台时间与预览输入见[拍摄参数](Phase6/Review.md)。[Codex 操作指南](VFX_AI_GUIDE.md)

## Phase 5 · 制作与播放

[打开专用场景](../../Assets/UniversalVFXStudio/Samples/ProfessionalStage.unity) 后进入 Play，建议 16∶9。顶部依次选择六套效果、琥珀变体和独立冲击。R 重播，空格暂停，G 换背景，Bloom 切换样板 Volume，E 请求收尾。单击画面发送测试命中，B 模拟破碎。单次效果播完先重播。命中仅用场景输入模拟。测试护罩时点击球内靠左、靠右的位置。

1. 在编辑模式打开 Tools → Universal VFX Studio。顶部「样板」菜单可直接切换源，视口「样板」定位展示场景。右栏提供每个样板的用法提示。配置和时序直接编辑 Profile，普通颜色与强度使用内置 color、intensity。先暂停，按[实拍时间表](Phase5/Review.md)的 tick 除以 120 定位。
2. 在层树用 S 独奏主体，再加上核心层，最后检查粒子。水花、端点光依赖上方动态路径，独奏时一并选中路径。检查完取消 M/S，避免保存时影响运行。用深、浅、舞台复看。Preview 用降级着色，检查折射、交界和后处理请到实景。
3. 展开「配置与公开参数」调整扩展参数，运动与绑定里可查看具体写入目标。拖层轨调整起止，包络编辑透明度、尺寸和溶解。右栏「测试事件与端点」可发送 OnHit、OnBreak、优雅停止或覆盖雷电端点。拖动时间线会丢弃现场输入。
4. 保存，重新打开，再导出 Prefab 到 Generated。原有同源宿主会继续引用 Profile。建议将变体另存为新名。示例 Shield_Amber 通过另存 Shield_Professional 后改 color 和 HitStrength 得到，两者共享材质。不要在共享材质上直接改变体颜色。

| 样板 | 制作顺序与镜头复核 | 实例输入 |
|---|---|---|
| Slash | 按动画事件读取窗口，按旋转曲线写入 _Reveal。先看主刃，再加入青辉、白金锋线、内外残影、双点轨迹和两组碎屑。0.48 秒试发 OnHit | Radius 2.26 m、ArcAngle 190°、Width 0.88 m，动画速度用 player.speed。换招式须重配展开曲线、姿态、锚点和粒子时机 |
| Shield | 先看球壳内的标尺，再看接地和局部圈。测试点 (−0.5,0.2,−1.07) 和 (0.55,−0.2,−1.04)，两次间隔约 0.16 s。对比关闭和破碎 | Radius 1.2 m、HitStrength 1、BreakProgress 0。后者预溶解外壳，结束由事件触发 |
| EnergyWave | 先做 +X 前缘，后波错开，再开 World 拖尾与逆向亮屑。单独关闭命中子效果检查传播 | Width 0.85 m、Length 1 倍、Speed 6 m/s。Length 乘弧面尺寸与拖尾截面。总时长 1.2 s 可在时间轴改，运行倍率用 speed，真实投射物传 target |
| Fire | 基部为局部原点，Flame 使用 Quad + Billboard，先看 63 → 0 格，再调温度渐变、余烬和烟。关闭后观察尾段 | Radius、Height、FlowSpeed 默认 1 倍。Radius 整体缩放，Height 额外沿 Y 拉伸，FlowSpeed 控制主图集 |
| Water | 选第一层 Ribbon，编辑 CatmullRom 点列。启用手柄拖 XY，Inspector 改 Z。反转点列改变方向。检查首尾、水滴和弯道，快速折返需留曲率余量 | FlowSpeed 1 倍、Width 0.82 m、FoamIntensity 0.88，可传 localControls 或 worldControls |
| Lightning | 调起终点、Branch 的 rays 上限和收尖曲线，最后加端点闪光和飞星。用不同距离检查细枝 | Width 0.39 m 为光晕包络，NoiseAmplitude 0.48 m、BranchDensity 0.6、UpdateRate 17 Hz，外部 startpoint 和 endpoint |

[调用示例](VFX_API_REFERENCE.md) · [视频](Phase5/Playback.mp4) · [视觉复盘](Phase5/Review.md)

## Phase 4 · 高级特效

1. 打开 [AdvancedStage](../../Assets/UniversalVFXStudio/Samples/AdvancedStage.unity) 并进入播放。上排从左至右为护罩、动态雷电、热浪，下排为交界水流、往返图集、径向冲击。左键点护罩不同位置或空格命中，B 破碎，R 重播，G 切换背景，D 切换折射并重播。建议 16∶9。
2. 在 Project 选中 [Aegis](../../Assets/UniversalVFXStudio/Presets/Advanced/Aegis.asset)，执行 Tools → Universal VFX Studio。右侧展开「测试事件与端点」，播放到 0.5 秒，分别以 (−0.4, 0.25, −1.05) 与 (0.55, −0.2, −1) 发送 OnHit。点击 OnBreak，查看粒子、溶解和 Complete。时间轴青线为循环开始，红线为结束段起点。可以倒拖检查曲线，现场命中需重发。
3. 在 LiveArc 中勾选「覆盖雷电端点」和「移动终点」。Branch 的宽度曲线和半径决定收尖与侧枝长度，动态闪电模块控制噪声和刷新频率。同一层只保留一套端点写入。真实宿主可直接拖入两个 Transform。
4. 在 Current、Mirage 或 Pressure 的网格输出展开「编辑共享材质参数」。材质影响所有引用者，单实例动画可用运动栈 ShaderFloat 写 _Pixels、_Front 或 _Intersection。工作台 Preview 相机显示降级，点「定位 AdvancedStage」在 Game Camera 看折射和深度。只需在目标 URP Base 相机请求 Opaque、Depth，确保不透明物有深度 Pass，透明绘制前可读。无需改全局 Renderer。
5. 在 PulseAtlas 设置序列帧模块。把 fps 置零，可用 ShaderFloat 驱动 _FrameOffset，帧索引按模式取相邻帧。原生粒子使用自己的 Texture Sheet Animation 时使用普通 Unlit 材质。事件层可启用「等待激活」，用 OnCustomEvent 和 filter 为 open 的 Activate 规则唤起，用 StopLayer 隐藏。事件响应作用于挂载层。

[工作台](Phase4/Workbench.png) · [场景](Phase4/Stage.png) · [破碎](Phase4/Break.png) · [运行接口](VFX_API_REFERENCE.md)

## Phase 3 · 同一个窗口完成制作

使用 **Tools → Universal VFX Studio**。在 Project 选中 [WardSweep](../../Assets/UniversalVFXStudio/Presets/WardSweep.asset) 再执行菜单，或在工作台打开它。建议浮动宽度 1160、高度 680 以上。两条竖向分隔线可调。所有样板共享源数据，需要保留原样时先另存为。下文路径均相对 Assets/UniversalVFXStudio。

![工作台 · WardSweep](Phase3/Workbench.png)

### 从空白组合两种效果

1. 新建 Presets 下未占用的 .asset。空白时提示添加图层。左上「资源与预设」选 Effect，按名称搜索 _MVP。点 Shield_MVP 后点「加入」，再同样加入 Slash_MVP。「打开源」会切换编辑对象。「加入」创建带新 ID 的层。空白配置取首个源的播放模式、总时长和全局默认值，之后的层受目标配置统一调色。若只要其中一层，选 Layer。也可以直接用「+ 图层」从 Arc、粒子或双点拖尾开始。
2. 点「配置与公开参数」设 Loop、4 秒，默认颜色白、强度 1.2。点每个层名编辑时间和分组。球壳与光环同填「护罩」，每轮 2 秒，开启循环，总轮数 2。挥砍四层同填「反击」，起点都填 0.4 秒，保留原延迟。输出行可单独调 HDR 色、强度、纹理。WardSweep 的暖色弧光位置相对原始值增加 (0.08, 0.28, -1.6)，球壳带 Emission 曲线。
3. 选层后「+ 模块」添加曲线包络或运动与绑定。在运动栈点 +，选 Translate、Rotate、Expansion、Tint、Emission、ShaderFloat 或 ShaderVector，点击曲线或渐变打开原生编辑器。归一化 0–1 表示一轮。Alpha 与溶解在包络。创建 Float 公开参数 Power（范围 0–2，默认 1），运动模块的绑定列表填同名 key 和 Gain，改变配置里的默认值即可预览。参数类型、属性类型或写入冲突会阻止播放、保存和导出。
4. 时间尺点击或拖动定位，空白处也可拖。拖彩条中部平移、两端裁剪，松开提交，Esc 取消。短条只显示能放下的文字，悬停看完整范围。缩放后用底部滚动条。±1 帧为 1/120 秒。0.575 秒检查弧光和火花，2.575 秒只剩护罩。顶部循环与倍率仅作用于预览。配置模式控制导出。
5. 层级勾选启停，M 静音、S 独奏会保存并影响运行时。分组名称用于筛选，箭头调整全局顺序。选模块可改名、移动、删除或复制，选另一层粘贴。独占槽位已满时需先移除旧模块，或复制整层。用 Unity Undo/Redo 撤回结构或属性操作。输出删空后先补回输出。关闭或切换保留共享资产的脏状态，不会自动另存。
6. 「资源与预设」按名称与 Unity 标签筛选。选择 Mesh、Texture、Material 或 Particle 后「引用」，或拖到右侧对象字段、底部投放框。Prefab 的根需有 ParticleSystem。原生模板由层接管主粒子的发射与时间。选中层时可保存带模块的单层预设。Module 分类从各预设中抽取模块，缩略图展示所处效果。绑定模块单独移入前先配置目标键。依赖页可定位引用。外部材质填实际颜色属性，例如 _BaseColor，外部自定义网格开启 Read/Write。
7. 保存后重开 .asset，导出到 Generated 下 .prefab，拖入目标环境即可自动播放。已知同源、结构匹配的生成物继续引用源资产，不改写 Prefab，GUID 保留。异源或受保护的手改宿主请换新路径。生成前也会保存源。磁盘创建和标签写入不在 Undo 范围。手工附件建议放独立外层宿主。

### 视口

左拖旋转，右拖或中拖平移，滚轮缩放，聚焦使用当前可见包围盒。网格为 XY 平面每格 1 m，白色线人为 1.8 m 对照。打开手柄，暂停在目标层可见的时间，拖金色方块修改弧度、半径、宽度、路径点、静态端点、粒子发射范围、方向和散射。松开写入，Esc 取消。手柄在局部 XY 平面，Z 值用 Inspector。动态终点跟随合成目标。读入场景 Camera 后按照它的世界姿态、投影和宽高比观察原点效果，点复位解除。「样板」定位实际 URP 场景，需自行选择合适时机进入。限制见[已知问题](VFX_KNOWN_ISSUES.md)。

以下内容为旧阶段说明，控件与新建行为以上文为准。


## Phase 2 · 基础库上手

1. 打开 [LibraryShowcase.unity](../../Assets/UniversalVFXStudio/Samples/LibraryShowcase.unity) 并播放。顶部依次为形状、修改器、Shader、粒子、运动、路径与参数。底部可暂停、重播、切换深浅背景。第六页拖动 Power，观察右下角环形层亮度、环绕半径和粒子数量。
2. 在 Tools → Universal VFX Studio 打开 Samples/Examples 下的 Profile 或 Presets/Library 粒子预设。调整几何、材质和运动栈，预览动态目标与拖尾时使用工作台的合成锚点。保存会更新共享编辑源，已有样板如需保留请新建自己的配置。
3. 制作动态路径时选 Ribbon 或 Tube，启用动态端点并指定 Line 或 CatmullRom。World Trail 记录世界历史，Local Trail 随层移动。导出后在 VFXPlayer 设置实际端点或拖尾锚点。外部 Mesh 需要 Read/Write，外部材质指定颜色属性名。
4. 多层联动参考 Power Link。定义 Power 为 Float，范围 0–2、默认 1，网格层绑定 Gain 和 Motion，粒子层绑定 ParticleCount。详细组合规则见[接口](VFX_API_REFERENCE.md)与[模块](VFX_MODULE_REGISTRY.md)。

## Phase 1 历史记录

入口为 **Tools → Universal VFX Studio**，编辑模式使用。所有下列路径相对 Assets/UniversalVFXStudio。

1. 点 Slash_MVP 或 Shield_MVP 切换样板。中间是独立 Unity 相机，深浅底色、缩放、播放、暂停、重播、停止、速度和时间滑条只影响预览。拖动会暂停。窗口标题区域的星号表示配置有未保存修改，切换前请保存。
2. 新建时选 Presets 下未占用的 .asset 路径，默认创建 Arc 层。右侧设总时长、OneShot 或 Loop，颜色、强度、尺寸、偏移和粒子开关作用于勾选对应绑定的层。层结束不得超过总时长，缩短总时长前先缩短各层。
3. 左侧添加网格或粒子层，可开关、复制、调序和删除。右侧选择形状、材质、纹理、遮罩和曲线。移除输出后需要重新添加一个输出才可预览与保存。曲线横轴为层局部 0–1，撤销与重做使用 Unity 快捷键。
4. 试做弧光时使用 Alpha、Flow、Feather，外半径 1.74，宽度 0.64。复制一层改成 Additive，宽度 0.085。保持两层延迟、时长、半径、旋转和缩放一致。用少量有方向的火花辅助读出运动方向。预览 0.075、0.175、0.325 和 0.65 秒。
5. 试做护罩时选择 Loop、2 秒、Sphere、Surface、Noise、半径 1.31、边缘指数 2.1、UV 横向速度 0.5。曲线两端取相同值以免循环跳变。用 Ring 配合倾斜角度制作轨道。检查深浅底和无 Bloom 画面。
6. 点保存，再打开同一资产。生成 Prefab 时选 Generated 下路径，生成结果引用 Profile，直接拖入场景即可自动播放。需要手工添加对象时在外层另建宿主，勿直接改生成物。
7. 打开 [MVP.unity](../../Assets/UniversalVFXStudio/Samples/MVP.unity) 进入 Play Mode。左侧挥砍只播一次，按 R 重播，空格开关右侧护罩。底部可切换舞台、浅底、深底及护罩颜色。场景未加入 Build Settings。样板相机是正视局部 XY 平面的正交相机，不代表正式战斗镜头。

[接口](VFX_API_REFERENCE.md) · [模块](VFX_MODULE_REGISTRY.md) · [资源](VFX_RESOURCE_LIBRARY.md) · [Shader](VFX_SHADER_REFERENCE.md)
