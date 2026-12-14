# EffectTest · Universal VFX Studio 开发约定

本文件只约束 Universal VFX Studio 工作及其对工程的影响。保留并遵守根目录 [.agent](.agent)。不创建副本，临时文件用完即清理，不使用 Computer Use。优先使用 Unity MCP、Unity 技能及本地 Editor API。不得删除用户文件或清空 Console。

## 每阶段开始

1. 确认本次授权阶段，先读本文件、[进度](Documentation/UniversalVFXStudio/VFX_PROGRESS.md)、[路线](Documentation/UniversalVFXStudio/VFX_ROADMAP.md)、[架构](Documentation/UniversalVFXStudio/VFX_ARCHITECTURE.md)、[工程审计](Documentation/UniversalVFXStudio/VFX_AUDIT.md)、[问题](Documentation/UniversalVFXStudio/VFX_KNOWN_ISSUES.md)、[测试](Documentation/UniversalVFXStudio/VFX_TEST_REPORT.md)及已有模块、Shader、资源、API、制作指南。核对上一阶段门槛。
2. 检查版本控制、未提交工作、Unity 版本、包锁、实际质量档与 Renderer、程序集及现有实现。无法使用 VCS 时，用内存中的路径与 SHA-256 对比，不能据此声称工作树干净。重新枚举工具与实例，按项目根路径核实路由，读编辑器状态、活动场景及 Console 基线。不要假定上次工具仍可用。
3. 先列本阶段计划、风险和可验证结果。保留既有资源、场景、未保存编辑和无关代码。未经许可不升级 Unity / URP，不引入第三方或付费依赖，不改全局渲染、质量、构建配置。重大配置变更、破坏性操作须先说明影响并取得许可。

## 实现原则

- 独立模块，组合优先，数据驱动、低耦合、非破坏性编辑。按 Core、Geometry、Path、Materials、Particles、Motion、Timeline、Events、Parameters、Resources、Rendering、Runtime、Editor、Automation 分责。按需建目录和程序集，禁止循环依赖，Editor 和测试不入 Player。
- 一个主工作台。先组合 Layer、Module、Preset，再考虑注册新模块或外部组件适配。保留原生 Inspector 和外部资源入口，无需复刻 Shuriken、Shader Graph、VFX Graph 或 Timeline。人和 AI 共用命令、校验和数据模型。只展示真实可用操作，未完成项隐藏或明确禁用。
- VFXProfile 是共享编辑源，VFXInstance 独占运行状态。稳定 ID、类型校验、版本迁移、单向生成 Prefab，禁止实例回写或隐式修改源资产。只接收战斗上下文和表现事件，伤害、位移、命中、角色状态归战斗系统。
- 按渲染需求拆 Shader 家族，共享 HLSL。按需采用 Mesh、材质、纹理、原生粒子、图或专用 Shader。不得以一个全能 Shader、冗余层数或无结构噪声换取表面通用性。明确 Mesh 缓存、材质、池化重置和资源释放责任，结合测量评估透明过绘与变体。
- 以目标相机下的剪影、明度、对比、色彩、层次、节奏、方向和可读性验收。预备、爆发、跟随、衰减、消散要能区分。粒子辅助主体，关闭 Bloom 仍可读。仅用有使用权的素材，记录来源、用途与导入参数。手绘、流体、烟火序列帧质量不足时保留导入路径并如实注明限制。

## 开发、验证与收尾

- 每次只完成一个可运行的纵向切片，按子任务实现、编译、测试、记录，再继续。不先铺空壳。只用专用 Sample / Preview Scene 和预设，避免切换或保存用户场景。Phase 0 只审计和设计。
- 使用目标 Unity Editor 检查 C# 编译状态、Shader 编译消息和 Console 差异。改脚本后请求编译，等待编译与域重载完成再调用新类型。按测试程序集过滤 EditMode / PlayMode 并取回最终结果。入口见测试报告。MCP 缺项时用本地 Editor API 或测试工具，仍不能执行则标未验证。
- 视觉改动须看实际渲染，固定相机、时间、种子、参数与深浅及复杂背景。记录环境、步骤、证据、失败原因、未测项，严禁虚构截图、工具结果、帧率或 GPU 数据。清理自己创建的临时资源并复核差异。
- 更新进度、架构、测试和风险记录。随真实功能补建 VFX_MODULE_REGISTRY、VFX_SHADER_REFERENCE、VFX_RESOURCE_LIBRARY、VFX_API_REFERENCE、VFX_EFFECT_GUIDE 文档。报告写明阶段及状态、实现路径、缺口、取舍、编译测试、视觉验收、风险、下一入口。范围超限时停在最近通过编译的检查点并记录续接步骤。阶段结束后等待下一条明确指令。
