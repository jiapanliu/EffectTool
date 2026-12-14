# Universal VFX Studio 架构决策

## 2026-12-13 · 独立插件分发

保留 Assets/UniversalVFXStudio 固定根目录。Runtime 依赖 URP 和 Core，Samples 独立依赖 Runtime，Editor 继续引用 Samples 的展示工具。Editor/Automation 通过版本定义按 Newtonsoft JSON 3.0.0 起启用，自动化测试独立为 UniversalVFXStudio.Tests.Automation。MCP 适配另需 com.coplaydev.unity-mcp 10.3.0 起。版本定义仅限相应程序集，不设置全局宏。分发入口复用同步保存保护，按目录清单导出，拒绝引入其他 Assets 目录的依赖。

## 单特效分发

Editor/VFXPackageExport.cs 先走 VFXCommands.DependencyError，递归收集 Profile 的 AssetDatabase 依赖，再用 VFXExport.GeneratePrefab 校验或创建只含 Transform 和 VFXPlayer 的宿主。对 C# 类型引用、SerializeReference 与 ShaderLab 按名查找的依赖显式加入 Runtime 源码和 asmdef、框架 Shader 与共享 include、独立 VFXShaderGUI。按清单同步 ExportPackage，禁止自动拉入工程其余脚本。保留原路径与 GUID，不打包工作台、MCP、样板场景或项目设置。

本版本 Unity 导出会触发全局保存。VFXPackageSaveGuard 只在同步写包期间由 OnWillSaveAssets 拒绝额外保存，在 finally 恢复。目标文件通过同目录临时包移动或替换，失败时清理临时包及本次新生成的宿主。

## Phase 7 · 运行成本与所有权

[验收与原始数据](Phase7/Review.md) · [接入](Phase7/Integration.md)。保留原 Profile v1、六个 asmdef 和唯一工作台。新增第十个注册类型 QualityDetail，旧配置没有此模块仍可直接使用。品质由调用方选择，新实例、预览、池、子树共用同一规则。JSON 的 InheritProject 是来源占位，未把宿主的质量参数写回源。禁止运行中原地修改配置，更新 revision 后停止旧池再显式重建。

- VFXPlayer 仍独占一个普通 VFXInstance。大量重复使用可选择场景组件 VFXPool，按 Profile 和品质分池。Configure 校验和预热，TryPlay 分配递增票号，Advance 由宿主统一驱动。达到容量拒绝新请求。归还先使票号失效，Park 清历史、事件、上下文、MPB 和相机订阅，禁用根。Rent 重新设置种子、输入、姿态、默认参数和引用。禁用、卸载与 Dispose 释放树。回调期间拒绝池命令重入。调用方自行处理拒绝和重试。
- 每个父实例最多同时八个直接子项，最多两代。结束后每个父实例保留至多两个空闲子项，按源匹配复用，父 Dispose 递归释放。空闲期持有网格租约和缓冲，这是降低命中重建成本所需的常驻内存。销毁仍区分编辑态和延迟销毁。
- 动态 Arc 仅在无修改器且宽度、角度不变时复用顶点。移动闪电按整数噪声帧缓存随机场，端点或视向变化仍更新位置与包围盒。更新率指噪声刷新，路径跟随与事件时钟不降频。网格按实际细分租用，材质、曲线和贴图共享只读，渲染器局部 MPB 覆盖。
- Unity 逐相机视锥剔除，指定 cullDistance 的实例再按参考相机至 Renderer.bounds 最近距离隐藏，0 表示不额外限制。距离模式和辅助层使用 forceRenderingOff，作用于所有相机。离屏仍推进 120 Hz 模拟、粒子、事件和历史。多相机或无法提供可靠世界边界时保持 0。

## Phase 6 · Editor 命令及工具边界

- 原 Runtime、Samples 和 VFXProfile schemaVersion 1 保持不变。Editor/Automation 使用项目现有 Newtonsoft.Json。仅 Editor 的 UniversalVFXStudio.MCP.Editor 依赖 Studio Editor 和本地 MCPForUnity.Editor。Runtime 不引用工具、Editor 或 JSON 库。
- Discovery 从 ModuleRegistry、模型公开字段及 AssetDatabase 取值。Values 只按已知目标类型解析。Documents 直接映射同一 VFXProfile，事件、轨道、公开参数和资源在[传输格式](VFX_AUTOMATION.md)中有明确来源。质量继承现有工程。没有运行时 JSON 加载或第二份长期状态。
- Editing 在不落盘的独立 Profile 中调用 VFXCommands 和相同字段，删除与启停也由 StudioHierarchy 共用。VFXCommands.DependencyError 统一检查子特效环。草稿不进 Undo，校验后通过 Change 一次提交，按目标 Save。UI 按 revision 刷新，工作台的未保存修改对查询可见且阻止自动写回。
- Products 复用 VFXGeometry 租约、LibraryAssets.Pixel、VFXPreview 和 VFXExport。预览每次独立制作，从 Play 逐 tick 推进，finally 释放回读纹理，using 关闭预览。文件生成各自提交，磁盘失败边界见[恢复清单](VFX_AUTOMATION.md)。

## Phase 5 · 以作者配置驱动样板

五程序集、单工作台、schemaVersion 1 和九种注册模块保持不变。枚举只在尾部扩展，新增字段关闭时保留旧行为。Editor/ProfessionalPresets 的分部类只提供首次制作配方。文件已存在时直接取源配置。后续编辑和导出沿用 VFXCommands 与 VFXExport。展示控制器在 Samples 内只组织时钟、锚点和输入。运行时不按特效名选择算法。Editor/ProfessionalReview 仅在独立的叠加场景构图，恢复活动场景并检查租约基线。

- MotionRuntime 从实例参数计算宽度、角度、流速等调制。Arc 仅在绑定宽度或角度时额外申请动态 Mesh，按原 UV1 重建半径、收尖和角度。动态 Ribbon / Tube 使用弧长表。Branch 复用主干索引，分叉 U 从连接点开始。每层仍只提交一个输出。
- PathStart / PathEnd 读取本实例上方最近的动态路径层已求值的首尾截面中心，再叠加本层局部偏移。没有反向引用或第二套点列。移除前置路径时校验失败，路径不可见时跟随层隐藏。单层另存拒绝孤立的端点依赖。跨组重排需复查最近路径。位移基于 CPU 顶点，未叠加 GPU Wave 偏移。
- continuousTime 可让材质按单调的播放年龄采样。StartLoopEnd 回绕保留图集和水纹相位。局部流粒子以种子、槽号和年龄生成分散的出生时刻，复用每层 512 个 Particle 的缓冲，由 Shuriken 渲染。优雅停止后排除新生槽，保留仍在寿命内的粒子，终点硬截止。常规 Burst 仍走原生发射和手动模拟。
- DemoTravel 在实例构造时根据 target 是否有效决定是否演示。跟随模式由根节点独占位移，丢失目标不会重新启动演示。selfSpan 使用移动层的上下边作为世界拖尾双点。OnHit 和 OnBreak 只接收外部信号，命中和停止彼此独立。

## Phase 4 · 相机输入、事件和生命周期

沿用五个程序集。Runtime、Editor 引用现有 Core RP 与 Universal Runtime。仅在使用屏幕输入的输出上注册 RenderPipelineManager.beginCameraRendering，向该 Renderer 的同一 MPB 写入 _UVFXInputs，释放时解绑。判断以当前 Base Game 相机的 UniversalAdditionalCameraData 或管线默认值为准，避免复用上一相机留下的全局纹理。着色不主动要求管线复制颜色，不强改相机。样板相机显式开启两种输入。URP 14 Forward 已可表达现有需求，无新增 Renderer Feature 或 Render Pass。

VFXInstance 的根时间 tick 决定层时间，独立 age 按 120 Hz 单调递增，支撑跨循环衰减和事件重启。StartLoopEnd 用一段素材的前、中、后区间，首次从零开始，循环时从 endStart 跳回 loopStart。StopGracefully 转到结束区，按配置时长硬截止。EventDriven 运行等待时钟，dormant 层等待事件，其余层可以维持背景。Seek 清除外部事件、子实例和事件参数覆盖，定位到素材时间，无法还原未记录的外部输入。

EventBindings 挂在响应层，规则按层与列表顺序执行，避免复制层后跨资产 ID 错绑。外部 Send 在调用点同步处理，派发期间拒绝嵌套输入，回调内 Dispose 延至派发退出。ChangeState 不能订阅 OnStateChanged，Finish 在本次响应结束后执行。子特效共享资源，由父时钟逐 tick 推进，跟随父空间，限制祖先环、深度和并发数，完成或父重置后销毁。不会触发任何战斗判定、时间缩放或镜头控制。

沿用 v1，枚举末尾追加，旧模式忽略新增时段默认值。新增模块按 dataVersion=1 注册。SaveAs、SaveLayer 和首次 Append 传递时段，Append 传递 SetFloat 依赖。预览与场景共用同一播放器。动态闪电复用 Branch 拓扑与缓存租约，按实例更新顶点及 Bounds。层内 MPB、命中队列和路径缓冲独占。

## Phase 3 · 统一工作台

Unity 2022.3 的 EditorWindow.CreateGUI 建立 UI Toolkit Toolbar、TwoPaneSplitView 与状态栏。IMGUIContainer 负责原生序列化控件、资源拖放、时间尺和相机画面。仅 VFXStudioWindow 一个菜单，分部类分责。Editor/StudioHierarchy、StudioDrawers、AnimationFields 使用 VFXCommands 和稳定 ID。窗口序列化选择、播放头、相机和布局参数，重载后重建控件和预览，重载前释放订阅、预览与缓存缩略图。运行中的实例不修改 Profile。

- 每个离散 Change 开独立 Undo 组，出错回滚本组，结束后递增组号。SerializedObject 由 Apply 递增修订，保存只写当前资产并结束当前组。Timeline 与手柄拖动用局部临时值，提交时统一写入。未注册类型和未知版本只读。分组为单层名称筛选；重排仍按全局顺序。M/S 是持久化播放规则。
- 时间以 start + delay 起效，duration 为单轮本地秒，speed 为局部倍率，loop 关闭时一轮，开启时 loopCount 含首轮。各轮按原始起点算边界，重置粒子和拖尾。根循环与预览 Loop 分离。合成锚点由 sampleInputs 在每个采样点写入，预览按历史区间重放。Drawer 不维护额外播放模型。
- StudioLibrary 读取项目资产、Unity 标签与现有 Profile。层、模块均从可播放上下文取出。分类检索结果为临时索引，Profile 缩略图在隔离会话采样，分页、刷新和关闭释放。外部资产保留直接引用。VFXExport 只创建新路径，已存在时验证来源和受保护结构，沿用原引用，绝不重写已有 Prefab。
- 仍为原五个程序集，不改包、全局渲染与构建设置。新增字段兼容旧的 v1 数据，枚举只在末尾追加。


## Phase 2 · 组合规则

保持 Runtime → UnityEngine，Samples → Runtime，Editor → Runtime 与 Samples。原有 Shape 前四项顺序、Profile schemaVersion 和模块 dataVersion 均保留。新增字段提供默认值，旧 Profile 无需批量重写。展示页只负责布局、上下文与推进时间。

1. 每层一个 Mesh、Burst 或 Trail 输出，可附一个 Envelope 和一个 LayerMotion。实例复制参数再应用覆盖。每个 120 Hz 采样点重建基础姿态，求值包络、绑定和运动，最后提交 PropertyBlock、几何和粒子。
2. 静态形状按序列化配置去除模块 ID 后租用缓存，外部可读 Mesh 派生到自有 Mesh。静态修改器按序烘焙，动态层从模板重算，最后减 pivot。动态端点和 CPU 变形复用缓冲，GPU Wave 使用本地时间并扩大 Renderer Bounds。动态 Mesh、拖尾历史和粒子归层所有，Dispose 释放，最后一份租约释放缓存。不同材质配置可能分别缓存。
3. VFXPath 建弧长表，平行移动截面方向，闭环分摊扭转。动态控制点由调用方持有，世界端点先转层局部。拖尾记录世界或局部历史，瞬移清空。任意外部目标的历史无法从时间点反推，工作台用合成锚点重采样最近的拖尾寿命。
4. 原生粒子模板实例化后由层控制发射、数量、模拟步进和尺寸衰减。美术可使用原生 Inspector 设置余下模块。自定义材质通过属性名和类型接入。

## Phase 1 历史记录

## Phase 1 落地范围

模块位于 Assets/UniversalVFXStudio。Runtime、Editor、Samples、Tests.EditMode、Tests.PlayMode 五个独立 asmdef。运行核心不引用 UnityEditor。工作台、脚本命令、自动化测试共享 VFXProfile 和 VFXCommands，预览和运行共用 VFXInstance。VFXPlayer 持有一个句柄，生成 Prefab 单向引用 Profile。入口见[制作指南](VFX_EFFECT_GUIDE.md)和[接口](VFX_API_REFERENCE.md)。

依照正式 MVP 指令，将最初建议的单弧光样板扩展为挥砍和循环护罩。四种网格共享 MeshOutput 和静态网格租约，最后一个实例释放后回收。粒子使用原生 Shuriken 和同一透明 Shader 的粒子材质，便于统一控制颜色与遮罩。预览仅在 Editor 编辑态运行。以局部 XY 为样板平面，正交相机直视，避免把旧对比场景的斜视角当成正式游戏相机。

当前以五个固定参数键和 Bindings 位标记代替任意字段绑定，命令返回强类型对象或抛出异常。仅支持版本 1 的校验和未知数据保护。每层一个输出加可选曲线，层结束硬截止，尾部包含在持续时间内。单次发射由层延迟触发。Seek 对解析曲线直接求值，粒子从零按固定步长重算。未实现任意事件轨、通用迁移器、外部模块自动适配、池化及完整命令协议。以下保留 Phase 0 的长期契约，超出上述范围的条目仍是设计目标。

**历史基线**　[工程依据](VFX_AUDIT.md) · [实施顺序](VFX_ROADMAP.md)

## 1. 边界与依赖

选用工程内独立模块 `Assets/UniversalVFXStudio/`。与已有本地 MCP 包分离，避免新增清单依赖。文档放在工程根下 Documentation/UniversalVFXStudio，避开导入及构建。后续有跨工程分发需求再评估 UPM。下列目录按首个真实使用点创建。

| 相对路径 | 职责和依赖方向 |
|---|---|
| Runtime/ | UniversalVFXStudio.Runtime。Core 管版本、ID、校验和注册。Parameters、Timeline、Events 管值与时序。Geometry、Path、Motion 生成几何、采样和姿态。Materials、Rendering、Particles 负责输出。Resources 服务代码放在 ResourceManagement，避免误入 Unity 特殊 Resources 目录。实例负责调度与释放。仅引擎运行时依赖 |
| Editor/ | UniversalVFXStudio.Editor，仅 Editor，引用 Runtime。Workbench、Drawers、Preview、Automation、Migration、Generation 均经同一编辑入口。仅确需 URP C# 类型时显式引用现有管线程序集 |
| Tests/EditMode/ | UniversalVFXStudio.Tests.EditMode，仅 Editor，引用 Editor、Runtime、TestAssemblies，测命令、序列化、生成与模拟 |
| Tests/PlayMode/ | UniversalVFXStudio.Tests.PlayMode，仅测试，引用 Runtime、TestAssemblies，不引用 UnityEditor。验证实际组件生命周期、双实例与释放 |
| Shaders/、Content/、Presets/ | Shader 家族及 Includes、可共享材质与贴图、可编辑 Profile 预设。资源按 GUID 直接引用 |
| Generated/、Samples/ | 单向生成 Prefab，专用样板场景与本地背景。演示如需脚本单设 Samples asmdef 单向引用 Runtime，禁止自动加入 Build Settings |

运行时不依赖 Editor、测试、MCP、样板或 Assembly-CSharp。编辑器也不反向访问旧斩击类型。Runtime 内先按命名空间分责，不为每个功能新建程序集。扩展程序集引用核心并显式注册，核心不反向引用扩展。

## 2. 数据从哪里来

```text
工作台 / Inspector / AI
         ↓ 同一命令、校验与 Undo
VFXProfile.asset ──→ Validate → 只读播放计划 ──→ VFXInstance A / B
    │                         ↑                  ↓
    └─ Generate → Prefab 宿主 ─┘             各自的时钟、参数和层输出
              （只引用 Profile）                 ↑
                       预览与游戏共用 PlayContext 和采样器
```

- **VFXProfile** 为 ScriptableObject，保存 schemaVersion、profileId、duration、参数声明、按序 VFXLayer、事件轨和共享资源引用。预设也是 Profile。选择预设默认引用，仅显式派生操作生成新的编辑源。项目内资源用 Unity 对象引用，场景目标只从上下文传入。
- **VFXLayer** 为内嵌值记录，含 layerId、启用、起止时刻、局部基准姿态、排序、一个输出槽和有序行为。模块记录包含 moduleId、typeId、dataVersion 和带 SerializeReference 的具体配置。实例状态不序列化到配置里。曲线、渐变只读求值。编译计划仅缓存已校验的索引、绑定与静态引用，按配置修订失效，现有实例在安全点重建。
- **标识**。Profile、层、模块、参数、事件使用持久化的 128 位 ID，显示名、数组下标、Unity instanceID 和 managedReferenceId 均不得用作业务键。typeId 为命名空间限定的稳定字符串（如 uvfx.output.arc），独立于 CLR 名称，版本单列。验证重复、悬空引用和循环。对原生复制形成的重复 profileId 报错并提供显式重新分配，不能在加载时静默改写。
- **生成**。Prefab 只保存宿主、Profile 引用、生成器版本及源 profileId。内容调整直接读 Profile，结构或生成器升级才重建。生成前检查目标所有权、已有手工结构和预期版本，冲突返回错误。重复生成保持路径和 GUID，不重复追加。生成结果不反向写回，手工附件放在外层宿主。预览不生成磁盘资产。
- **参数**。声明含 ID、类型、默认、范围、单位、插值规则。Phase 1 只需 Float 和 HDR Color。绑定从参数 ID 到 (layerId, moduleId, fieldId)，仅允许描述符公开的同类型目标。实例值优先于上下文初值，再取声明默认；无绑定时取模块常量。采样先解绑定，再乘曲线与显式修饰量。拒绝 NaN、类型错误、越界和重复覆盖，返回准确字段路径。运行时更新从下一 tick 生效，Seek 使用同一组当前输入，未建输入历史时不宣称可重放移动目标。

## 3. 模块与写入权

每个注册项由以下契约组成。内置表显式初始化，运行时不依赖编辑器扫描或按字符串反射构造类型。注册重复直接失败。可选适配器集中保留需要的运行时类型，并在 Player 构建验证裁剪。

| 部分 | 契约 |
|---|---|
| 数据与描述 | typeId、当前版本、具体可序列化配置类型、缺省工厂、槽位、读写通道、兼容输出与资源要求。参数描述含稳定 fieldId、类型、范围、单位、可绑定性 |
| 运行逻辑 | 工厂为每个实例创建独立状态。Bind 获取资源，Reset 接收种子，Evaluate 计算局部输出，Commit 由输出拥有者执行，Release 释放。配置对象上不缓存 Renderer 或时间 |
| 校验与迁移 | Validate 返回严重性、错误码、对象 ID、字段路径及修复建议。逐版迁移和旧 ID 映射由注册项提供。未知类型或不可用依赖阻止生成与播放 |
| 编辑扩展 | Editor 按同一 typeId 注册 Drawer、可选预览适配器。缺专用 Drawer 时根据描述符绘制真实参数。适配器只管摄像机、辅助线或外部预览，禁止实现第二套模拟 |

一个层只能有一个输出拥有者。MeshArc 独占 MeshFilter、MeshRenderer 和网格，接受形状、姿态、颜色、透明度行为。ParticleBurst 独占 ParticleSystem 和其 Renderer，接受发射、姿态、粒子色和寿命行为。外部组件以后用适配器单独占一层。拖尾、弧面与粒子需并存时分层。层间可从只读锚点采样，不跨层写组件。

每层先有一个基准姿态，随后按显式顺序合成局部偏移与旋转。颜色和透明度只接受一个基值及按序相乘的修饰量。每个目标字段最多一个替换写入者。独占通道冲突、错误输出类型、缺资源或时序非法均在播放前拒绝。行为只填帧数据，层提交器每步一次写 Transform、Renderer 和 MPB，避免后一次 SetPropertyBlock 擦掉前一次结果。

## 4. 播放、时间和事件

**PlayContext** 提供世界位置、旋转、可选父锚点与目标、空间策略、参数初值、uint 种子、时钟（scaled、unscaled、manual）和表现事件接收器。默认捕获启动姿态，选择跟随才持续取样。目标消失时保持最后有效姿态并记录一次诊断。仅接收外部表现信号，不执行战斗判定或角色移动。

1. 校验 → 创建或租用 → 绑定共享资源 → 清理历史与覆写 → 设定种子和零时刻 → Playing。失败反向释放已取得的资源，不留下半成品。
2. 以整数 tick 为准，样板 120 Hz。秒数向下取整到 tick，编辑器与运行时用相同换算和余量累计。暂停不累计，播放倍率只换算一次。零时刻事件只在开始时处理一次。层活动区间左闭右开，结束时停止发射，允许已有尾迹和粒子走完。
3. 每步依次读取上下文与输入 → 取得越过的时间标记 → 求参数、包络与姿态 → 路径 / 几何 → 推进已有粒子并执行本步发射 → 提交渲染 → 派发表现通知 → 检查回收。层按列表顺序，事件按 tick、轨道顺序和稳定 ID 排序。回调引起的新命令下一步处理。
4. 向前播放派发 (旧 tick, 新 tick]，跨帧补齐，不遗漏或重复。Seek 和倒拖从清空状态按种子重算到指定 tick，内部发射照常，外部通知静默。重播显式重置游标。按实例种子与稳定层 ID 派生非零子种子，禁止依赖全局 Random 或进程相关 GetHashCode。Shuriken 禁止自动种子、自动播放与双重推进。
5. Playing ↔ Paused，可请求停止发射进入 Draining。尾部清空或到达配置的硬截止后 Completed。立即 Stop、宿主销毁、预览关闭或异常则清理并解绑。完成通知每轮最多一次。重复清理安全，池化时归还与最终销毁互斥。

## 5. 资源与渲染

| 资源 | 持有者与释放点 |
|---|---|
| Profile、材质、纹理、外部 Prefab、导入 Mesh | 资产系统持有，实例只借用。禁止修改 sharedMaterial 属性、隐式访问 renderer.material 生成副本或销毁外部资源 |
| 动态网格、缓冲、MPB、粒子与事件订阅 | 实例持有。复用数组和 MPB，清除旧属性、粒子、历史、随机状态和订阅。销毁自建 Mesh 及物体。将来可按不可变几何键缓存静态 Mesh，引用归零才释放，动态网格不跨实例写 |
| 预览相机、RT、预览对象、编辑器回调 | Preview 会话持有。在关闭、切换 Profile、重载和异常路径解绑，恢复 RT，清理 PreviewRenderUtility 或关闭所属 Preview Scene。编辑态仅立即销毁本会话自建对象，运行态走 Destroy |
| 对象池 | Phase 1 先提供统一 Reset / Release 边界，以后由宿主分配器接入。用复播测试验证归还前清零，再决定预热和容量 |

第一版使用一套 URP 透明 Unlit Shader 与小型 Shared HLSL。弧带用 UV、顶点色和边缘衰减，粒子先用 URP 原生粒子材质。显式传入局部秒数、归一化进度、色调及强度。禁用依赖全局 _Time 的预览动画，不写全局 Shader 参数。用 sharedMaterial + 每 Renderer 的 MaterialPropertyBlock，接受其潜在 SRP Batcher 代价，之后用 Profiler / Frame Debugger 验证。透明队列、ZWrite Off、ZTest LEqual，按输出明确混合、剔除和排序，检查交叠、背面与过绘。

Phase 1 不假定 Depth、Opaque、HDR、Bloom 可用，不加 Renderer Feature。需要场景颜色、深度交互或跨物体全屏效果时，先验证现有输入与回退，再单独审批配置。大规模粒子有实测瓶颈才评估 VFX Graph。多轨联动先考虑 Timeline 适配，复杂依赖确有需要再评估节点编辑器。

## 6. 编辑、迁移与自动化

采用 ScriptableObject 宿主 + SerializeReference 多态模块，便于同一资产内整体 Undo、局部扩展和减少碎片。跨 Profile 共享只通过独立 Unity 资产引用，不共享可变 managed 实例。代价是 CLR 类型迁移需显式维护。

- 编辑在写入前检查类型、版本、目标 ID 和完整变更，单个动作合并到一个 Undo 组。通过 SerializedObject / SerializedProperty 或完整 Undo 快照操作宿主，成功标脏并按显式保存命令持久化。失败撤销该组，禁止全局 SaveAssets 扫写用户改动。创建资产、覆盖 Prefab 属于独立磁盘操作，先预检，失败仅清理本次新建产物，不承诺普通 Undo 能恢复磁盘覆盖。
- 显式复制层时深拷贝内嵌配置、曲线和渐变，保留共享资源引用，为新记录分配 ID 并重映射内部引用。整份派生同理。撤销、重做、重载后重建索引和预览。
- 同时维护 Profile schemaVersion 与模块 dataVersion。先检测 Unity 缺失 managed 类型、空记录、未注册 ID 和过新版本，保留原序列化内容并进入只读诊断。先恢复对应程序集或类型映射，不能用默认模块覆盖。类型迁移用 MovedFrom，字段改名用 FormerlySerializedAs，业务变更用逐版迁移。仅显式执行，预检、Undo、迁后复验，失败回滚，不在 OnValidate 中自动升级。
- **命令协议**。Editor 接收 command、profileGuid 或新建路径、稳定目标 ID、期望修订和带类型的参数。返回 success、diagnostics、changedIds、revision、assetPaths；预览控制额外返回会话 ID 和 tick。错误码至少覆盖 MissingType、DuplicateId、TypeMismatch、Conflict、StaleRevision、InvalidPath。输出限制在模块允许目录，拒绝越界、覆盖无关文件与过期写入。
- **最小命令集**。CreateProfile、AddLayer（含一个输出）、AddModule、SetValue、BindParameter、Validate、SaveProfile、GeneratePrefab，预览使用 OpenPreview、Play、Pause、Seek、Stop、ClosePreview。工作台与 AI 调用同一 Editor 服务，AI 可经 execute_code 调用强类型入口，不能另存一套 JSON 配置。预览控制不计入资产 Undo。命令测试对比重载后的结构、参数、错误路径及预览结果。
