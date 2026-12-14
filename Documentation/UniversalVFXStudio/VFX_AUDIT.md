# Phase 0 工程与 MCP 审计

## 2026-12-12 · Phase 7

开工无法取得 Git 状态。内存记录 Assets、Packages、ProjectSettings、LocalPackages、Documentation 共 1422 个路径和 SHA-256。核对 .agent / AGENTS.md、ProjectVersion、包锁、六个程序集与原实现。Unity 技能索引、unity-cli.md 与 common-workflows.md 用于确认可用路径。PATH 无 unity，锁内无 com.unity.pipeline，使用工程既有 Unity MCP 与原生 Editor API。重新枚举实例，仅 EffectTest@2afec0a298a8e291，projectRoot 与当前工程一致，StandaloneWindows64，2022.3.62f3c1，URP 14.0.12，High Fidelity、UniversalRenderer、SRP Batcher 开启。初始活动场景 LibraryShowcase 未脏，非播放，预览场景 1，Console 有一条 MCP WebSocket 未初始化告警。未切换用户场景，未改 Build Settings。实测与自动写盘处置见[报告](Phase7/Review.md)和[问题](VFX_KNOWN_ISSUES.md)。

## 2026-12-12 · Phase 6 复核

Git status 返回 not a git repository。开工时在内存记录 Assets、Documentation、Packages、ProjectSettings 和 LocalPackages 共 1362 个文件路径和 SHA-256。未将根工程文件和 Library 纳入对比。读取了根规则与阶段记录。Unity CLI 未在 PATH，项目未安装 Pipeline，按本阶段授权使用当前 Unity MCP 和本地 Editor API。

唯一实例 EffectTest@2afec0a298a8e291，projectRoot 与工作目录一致，Unity 2022.3.62f3c1、Direct3D11、High Fidelity、URP-HighFidelity、UniversalRenderer。项目锁定 URP 14.0.12、Newtonsoft.Json 3.2.1、Test Framework 1.1.33。起始 LibraryShowcase 未变脏，非播放，模块内未发现脏 ScriptableObject。Console 基线一条 MCP WebSocket 未初始化警告。custom-tools 36 → 38，已通过 execute_custom_tool 实际调用两项新增工具。

## 2026-12-12 · Phase 5 复核

Unity MCP 重新枚举到唯一 EffectTest@2afec0a298a8e291，project/info 的根目录与工作目录一致。LibraryShowcase.unity 编辑态，未变脏，Console 错误和警告基线 0。Unity 2022.3.62f3c1，Windows DX11，High Fidelity，URP-HighFidelity / UniversalRenderer，锁定 URP 14.0.12、测试框架 1.1.33。沿用五程序集和本地 Unity MCP，无 Unity CLI / Pipeline 依赖。无 Git，开工在内存保存 Assets、Packages、LocalPackages、ProjectSettings、Documentation、AGENTS.md、.agent 共 1269 项路径与 SHA-256。根目录自动生成的工程文件和 Library 不在此范围。

查阅旧 DiagonalSlashComparison 的只读序列化姿态和 Diagonal Cut.anim。父级 Swing Plane 高 1.81，Blade Pivot 下握把偏移 0.43，两个锚点偏移 0.245 / 1.83。专用场景重建相同变换关系并引用项目原动画与后处理资源。未打开或改写原对比场景。未发现独立战斗系统或正式战斗镜头。

## 2026-12-12 · Phase 4 复核

根路径与 MCP 实例 EffectTest@2afec0a298a8e291 匹配。活动 LibraryShowcase.unity，非播放，未变脏。Unity 2022.3.62f3c1，StandaloneWindows64，DX11，锁包 URP 14.0.12，无 com.unity.visualeffectgraph。当前 High Fidelity 对应 URP-HighFidelity、UniversalRenderer、Forward、SSAO，默认不请求 Opaque / Depth。核对包内 UniversalRenderer.cs 的 copyColorPass 对 Preview 禁用，UniversalRenderPipeline.cs 对 Overlay 关闭 Opaque。沿用原渲染链。专项场景单独请求输入，不改质量、构建、包和全局 Renderer。无 Git，核对边界见风险记录。

2026-12-11 · EffectTest · 证据范围为本地文件、连接中的 Editor 和本次内存探针。复验与异常详见[测试报告](VFX_TEST_REPORT.md)。

## 工程基线

- 工程根为 `C:/Users/97958/Desktop/GithubProjects/EffectTest`。原有规则为根目录 `.agent`，开工前未找到 AGENTS.md 或 VFX_*.md。Git status / rev-parse 均返回 not a git repository，未见 SVN、Plastic 工作区标记。VersionControlSettings 为 Visible Meta Files，EditorSettings 为文本序列化，未启用自定义 Enter Play Mode Options。不能推断提交历史、远端或未提交差异。
- ProjectSettings/ProjectVersion.txt 与 MCP 一致，Unity **2022.3.62f3c1**，修订 1623fc0bbb97。Packages/manifest.json 与 packages-lock.json 中 URP **14.0.12**、Test Framework **1.1.33**、Timeline **1.7.7**、ParticleSystem 模块 **1.0.0**。锁文件中 Core RP、Shader Graph 均为 14.0.12，Universal Config 14.0.10。MCP 来自 LocalPackages/com.coplaydev.unity-mcp，包内版本 10.3.0。未发现 VFX Graph、Splines、Addressables 或 com.unity.pipeline 包，Cinemachine 资源查询为未安装。
- 实际目标 StandaloneWindows64，PlayerSettings 自动选择 API，GetGraphicsAPIs 当前返回 Direct3D11。Editor 实测 WindowsEditor、Direct3D11、NVIDIA GeForce RTX 4060 Laptop GPU。Linear，HDR 显示输出选项关闭，与 URP 内部 HDR 分开。未运行独立 Player，不外推其他设备。
- Assets 内有 2 个场景、4 个脚本、1 个动画、4 个 Prefab、9 个 .mat、1 个 .shader、1 个 .shadergraph、1 个 .hlsl。其余主要为 Settings、全局 URP 资源、模板 Readme 和 TutorialInfo。Assets 无 asmdef / asmref。Assembly-CSharp 包含两个斩击脚本与 Readme，Assembly-CSharp-Editor 只有 ReadmeEditor。LocalPackages 有 MCPForUnity.Runtime / Editor 两个 asmdef。未见项目自有测试程序集、通用路径编辑器、对象池、战斗框架或现成 Studio。

## 渲染链

ProjectSettings/GraphicsSettings.asset 默认和 QualitySettings.asset 当前索引 2 都指向 URP-HighFidelity（GUID 7b7fd9122c28c4d15b667c7040e3b3fd）。Standalone 默认 2，Android 和 WebGL 默认 1。已核对 Assets/Settings 下三个管线、各自 Renderer GUID 和 Editor 序列化值。

| 质量档 / 资产后缀 | Renderer 与 Feature | HDR | MSAA | Depth / Opaque 默认请求 | Render Graph |
|---|---|---|---|---|---|
| 0 Performant | Universal Forward，无 Feature | 关 | 1× | 关 / 关 | 关 |
| 1 Balanced | Universal Forward，SSAO 启用 | 开 | 1× | 关 / 关 | 关 |
| 2 High Fidelity / HighFidelity | Universal Forward，SSAO 启用 | 开 | 4× | 关 / 关 | 关 |

三个默认 Renderer 索引均为 0，类型 UniversalRendererData，RenderingMode=0。Render Scale=1，SRP Batcher 开，Dynamic Batching、Native Render Pass 关。通过 SerializedObject 读取三个 m_EnableRenderGraph，均 false。URP 14 本地源码 Runtime/UniversalRenderer.cs 和 Runtime/Data/UniversalRenderPipelineAsset.cs 可复核枚举与默认值。按该版本传统路径设计，不套用 Unity 6 的兼容模式菜单。SSAO 等可能另行请求深度，表中开关不证明每帧没有深度缓冲，也不保证可采样纹理。

| 场景 | 相机与后处理 | 边界 |
|---|---|---|
| Assets/Scenes/DiagonalSlashComparison.unity | 活动场景，单相机正交 size 2.55，世界位置 (0.15, 2.96, -6.65)，欧拉角 (10.477°, 358.708°, 0°)。Global Volume 权重 1，DiagonalSlash/Art/Preview Post Processing.asset，Bloom 阈值 0.91、强度 0.42、散射 0.55，Neutral 映射 | buildIndex -1。Preview Stage 下 Floor 位于 y=0，Swing Plane 位于 (0, 1.81, 0) 且倾斜。仅为既有预览参考，无法据此确定正式战斗平面 |
| Assets/Scenes/SampleScene.unity | 文件核对为透视 60°，位置 (0, 1, -10)，Settings/SampleSceneProfile.asset，Bloom 阈值 1、强度 1 | EditorBuildSettings 唯一启用场景，未打开、未替换 |

两台相机均为 Base，Renderer -1，HDR、MSAA、后处理允许，Depth / Opaque 选项 2 继承管线。正交相机资源也会返回 fieldOfView=60，投影模式以 Camera.orthographic 为准。

## 可借鉴的既有实现

| 路径（相对 Assets/DiagonalSlash） | 可复用思路 | 隔离要求 |
|---|---|---|
| Animations/Diagonal Cut.anim、Scripts/SlashComparison.cs | 60 Hz Clip，时长 1.18 s，BeginSwing / EndSwing 在 0.30 / 0.50 s。按 120 Hz 重采样 Blade Pivot，拖动先清理再回放 | 现有 IMGUI、按键、四种样式与随机花纹耦合。新预览不驱动原动画或全局随机数 |
| Scripts/SlashEffect.cs、Prefabs/*.prefab | Platinum、Flame、Water、Lightning 四套引用已接线。双锚点采样、轨迹与弧面网格、共享材质配 MPB、手动发射和模拟 Shuriken、Clear 与销毁流程 | Awake 创建独立世界空间物体，材质 _Flame 也承担样式分支。不能作为通用层直接挂载，避免残留与状态串扰 |
| Shaders/Slash Ribbon.shadergraph、SlashSurface.hlsl、PreviewFloor.shader、Materials/、Art/ | Graph Custom Function、_Stroke.y 显式时间、_Glow、顶点色、程序网格地面与现成对比标尺 | 保留原 Graph、材质、模型和 Volume。新 asmdef 不直接引用 Assembly-CSharp。旧 Shader 警告另列 |

## Unity MCP 能力边界

会话工具枚举为 **49** 项，custom-tools 返回 **36** 项，资源为 **19** 个固定 URI 和 **6** 个模板。三者统计口径不同，不相加。下表完整列出会话工具短名，省略 mcp__unityMCP__ 前缀。列出工具不表示写入权限、依赖或所有动作都已实测。

| 范围 | 会话工具 | 本次核验 / 后续入口 |
|---|---|---|
| 路由与扩展 | set_active_instance、manage_tools、debug_request_context、execute_custom_tool、batch_execute | 已锁定 EffectTest@2afec0a298a8e291，project/info 核对根路径。下次重查 instances，不硬编码 |
| 场景与编辑器 | manage_scene、manage_editor、find_gameobjects、manage_gameobject、manage_components、manage_camera、manage_animation、manage_physics、manage_ui、execute_menu_item | 实测 get_active、相机资源。创建 / 保存、play / pause / stop 仅核对接口。截图入口是 manage_camera 的 screenshot，可指定相机或 Game View，指定相机不含 Overlay UI。未调用落盘截图 |
| 文件与脚本 | manage_asset、manage_script、manage_script_capabilities、create_script、delete_script、apply_text_edits、script_apply_edits、find_in_file、get_sha、validate_script | 实测 Shader 搜索及 SlashEffect.cs 哈希。写入、脚本校验未试。语法校验不替代 Unity 编译 |
| 资产与渲染 | manage_material、manage_prefabs、manage_scriptable_object、manage_shader、manage_texture、manage_graphics、manage_vfx、manage_probuilder | 实测 Flame 材质、Flame Slash Prefab、PreviewFloor 源码读取，Feature 和 Volume 查询。写入未试。manage_vfx 提供粒子、线、拖尾和 VisualEffect 入口，后者仍需包 |
| 编译与测试 | execute_code、refresh_unity、read_console、run_tests、get_test_job、unity_reflect、unity_docs、manage_build、manage_packages、manage_profiler | 实测内存 C#、反射、版本文档、Console、测试发现。编译请求、测试调度、构建和性能采样仅核对接口 |
| 外部能力 | blender_bridge、generate_audio、generate_image、generate_model、import_model、import_model_file | 未调用，不作为交付依赖 |

资源按 `mcpforunity://` 拼接。实读 custom-tools、instances、editor/state、project/info、scene/cameras、scene/volumes、pipeline/renderer-features、tests、tool-groups。另有 editor/active-tool、scene/gameobject-api、project/layers、menu-items、prefab-api、editor/prefab-stage、rendering/stats、editor/selection、project/tags、editor/windows。模板覆盖场景对象、组件集合、单组件、Prefab、Prefab 层级、按模式测试。

- **需要 Editor API 的路径**。用 execute_code 调用 EditorUserBuildSettings、PlayerSettings、SerializedObject、ShaderUtil、PreviewRenderUtility 或后续统一命令。探针实际使用 CodeDom，片段保持兼容。无 MCP 时可在同版本 Editor 通过模块菜单、Test Runner 或独立批处理验证，不能同时用第二个 Editor 打开已锁定工程。
- **限制**。当前 PATH 未找到 Unity CLI，未安装新工具。没有专用 Studio 命令或参数协议，VFX Graph 运行验证不可用。未验证移动平台、所有 Shader 变体、Player、GPU 性能及正式战斗接入。截图工具可能写文件，隔离验证已使用内存回读。详见[问题清单](VFX_KNOWN_ISSUES.md)。
