# Phase 6 · Editor Automation API 与 JSON Schema v1

## Phase 7 · 预览品质和增量字段

PreviewEffect / CapturePreview 新增可选 quality 枚举字符串 High、Medium、Low，省略取 High，结果返回 quality。该输入只应用于该次预览，不修改源、项目 QualitySettings 或现有 JSON schemaVersion。qualitySettings.policy 仍须 InheritProject。辅助层的最低可见档位写在模块内，允许通过 AddModule、SetModule、EnableModule 和 JSON 往返。见[完整示例](Phase7/Integration.md)。

[最短流程](VFX_AI_GUIDE.md) · [可导入样板](Phase6/Starter.json) · [实现](../../Assets/UniversalVFXStudio/Editor/Automation)

## 入口和作用域

- Editor 程序集内 `UniversalVFXStudio.Editor.VFXAutomation.Execute(string json)` 接受一个对象，返回 JObject。成功为 `{"success":true,"data":...}`，失败为 `{"success":false,"code":"...","message":"..."}`。直接 C# 方法 ListAvailableModules、GetModuleSchema、ListAvailableResources、GetEffectInfo、ValidateEffect、ExportJson 适用于受控 Editor 代码，异常由调用者处理。其余操作使用 Execute 的 op。
- Unity MCP 的 `execute_custom_tool` 使用 [两个项目工具](../../Assets/UniversalVFXStudio/Editor/Automation/MCP/StudioTools.cs)。`uvfx_query` 只读，`uvfx_edit` 修改或生成。成功取 data，失败看 error 及 data.code、data.message。无自建 MCP 服务。只在 Editor 主线程、编译成功、非导入非播放期间执行。
- id 是项目内的 `GUID:localFileID` 字符串，effectId 是 Profile 自身 ID，layer 和 module 是内嵌记录 ID。均不可互换。编辑源和资源限定在 Assets/UniversalVFXStudio。写入仅限其 Generated/Automation 目录，截图仅限 Documentation/UniversalVFXStudio/Phase6。name 为字母开头、最长 64 个 ASCII 字母数字、下划线或短横线，无扩展名、设备名或目录。原样板只读，先派生。手工放进该目录的 Profile 仍须指定 id 和 revision，整份替换还须 confirm。
- 所有跨文件动作均是独立请求。生成资源 → 组装源 → 输出 Prefab → 记录各次响应的 id、path。失败时只处理该请求，先前明确创建的产物保留。不能将文件创建、重写和 Prefab 当成可整体撤销的磁盘事务。

## 查询

| op | 输入及结果 |
|---|---|
| ListAvailableModules | 实时枚举 ModuleRegistry 的 id、类型及输出标记 |
| GetModuleSchema | typeId，返回版本、依赖、输出兼容性、约束、Inspector / Undo，字段 id、类型、出厂默认值、单位、范围、动画能力、枚举及集合样例 |
| ListAvailableResources | 可选 type 精确匹配、filter 匹配路径和标签。返回 id、type、tags、usage、name、path。标签来自 Unity，允许为空 |
| GetEffectInfo / LoadEffect | id，读取当前内存状态，含 revision、dirty、effectId、默认值、公开参数和层、模块 ID。无窗口副作用 |
| GetParameter | id、key，读取内置或公开值。具体模块值见 ExportJson |
| ValidateEffect | id，校验 VFXCommands.DependencyError、子特效引用环及资源作用域。成功返回 true |
| ExportJson / ValidateJson | id 导出，或传 document 做全量预演。返回规范化文档，不写盘 |
| PreviewEffect | id、tick 和下文的可选镜头输入。创建并释放独立 VFXPreview，返回 tick、实际局部 time、state、particles、center 和 size |

## 写入和生成

| op | 输入与结果 |
|---|---|
| CreateEffect | name，可传 steps。省略 steps 得到空白草稿。未添加输出前不能验证、预览或导出 |
| DuplicateEffect / CreateEffectPreset | id、name，可加 steps。派生独立 Profile，重分配 Profile、层和模块 ID，外部资源共享。后续编辑用返回的新 ID |
| CreateParticlePreset | id、layer、name。提取一个粒子层及参数形成单层 Profile。需要前序路径时请派生整体 |
| SaveEffect | id、revision、steps。通过校验后批量提交并只保存该源。返回最新 GetEffectInfo |
| ImportJson | document 加新 name，或 document 加已有 id、revision、confirm=true。创建保留 effectId，重名或已有同 ID 拒绝，覆盖要求 effectId 相同 |
| GenerateMesh | name、fields，按 MeshOutput 字段和 VFXGeometry 生成并审计静态网格，不克隆 Custom |
| GenerateTexture | name、recipe，可选 size，16–1024 的二次幂，默认 256。配方为 VectorFlow、RippleNormal、EmberRamp、Erosion、Streak、Ring、Impact、Soft、Hexagon、PulseSheet。生成线性 RGBA32 无 mip 的 Texture2D 资产 |
| CreateMaterial | name、resource 指向模块内材质模板，可选 texture 写入 _MainTex。返回 .mat 引用 |
| ExportPrefab | id、name。调用 VFXExport。已存在且通过同源及无手工改动检查时复用，其他目标拒绝 |
| CapturePreview | PreviewEffect 输入加 name。640×360 PNG，新文件独占创建。相同字节可复用，同名不同内容拒绝 |

预览 tick 为 0–7200 的整数，按 120 Hz 从 Play 逐帧推进，seed 1729。可选 zoom 0.05–10、focus 三维坐标、background 0/1/2。雷电传 from 和 to，终点 Y 叠加 0.52 sin(3t)。受击传 hitTick 和世界 hit 坐标，强度 1。一次预览支持一个命中。循环后的 time 为局部时间，单次播放结束后 state 可为 Completed。录制任意输入序列、外部动画同步、全屏后处理和正式相机验收由工作台或宿主完成。

## 增量更新即 steps

每次最多 256 步，按顺序执行。layer 用层 ID。module 用模块 ID 或该层唯一的 typeId。AddLayer、DuplicateLayer、AddModule、AppendPreset 可用 as 指定以 $ 起头的批内别名。所有写入使用 JSON 原生类型，不能用字符串代替数字、布尔值或对象。

| op | 输入 |
|---|---|
| AddLayer / AppendPreset | label、可选输出 typeId，默认 Mesh；或 id、可选 sourceLayer 追加预设 |
| RemoveLayer / MoveLayer / DuplicateLayer | layer，删除须 confirm=true，移动须零基 index |
| SetLayer / SetTimeline | layer、fields。前者允许 label、group、position、rotation、enabled、mute、solo。后者允许 start、delay、duration、speed、loop、loopCount |
| SetLifecycle | fields 中设置 mode、duration、startDuration、endDuration |
| AddModule / RemoveModule / EnableModule | layer 加 typeId 和可选 fields，或 layer 加 module 和 confirm=true 删除，或 layer 加 module 和布尔 value 开关 |
| SetModule / SetCurve / SetGradient | layer、module、fields。按 Schema 的字段类型解码。曲线与渐变为模块直接字段，运动步骤内的曲线和渐变通过 SetModule 更新整个 steps 数组 |
| SetParameter / ExposeParameter | key、value 写入内置或公开参数。新增公开参数用 value 提供 key、type、min、max 和对应 number、color、vector 或 toggle。可加 unit、description |
| BindParameter / BindEvent | layer、value。前者对应 ParameterLink，例如 `{"key":"Power","target":"Gain"}`，后者对应 EventRule，例如 `{"trigger":"OnHit","action":"Notify","key":"Impact"}`。必要时添加 Motion 或 Events |
| AssignMaterial / AssignTexture / AssignMesh | layer、resource，复用工作台 Assign，Texture 对应 main。mask 等扩展槽用 SetModule |

## 文档格式

按 [Starter.json](Phase6/Starter.json) 组织。原始文档放到请求的 document 对象，禁止传字符串路径。限制 400 万字符、嵌套 48 层、每文档 128 层、每层 64 模块、一般集合 1024 项。拒绝重复键和未注册类型，不反序列化输入指定的 CLR 类型。

| 字段 | 契约 |
|---|---|
| schemaVersion、effectId | 整数 1，32 位十六进制无连字符 ID。v0 兼容输入使用 profileId、defaults，迁为 effectId、globalSettings，缺省质量策略设为 InheritProject。仅迁移传输格式，未知 Profile 或模块版本不升级 |
| globalSettings | 对应 VFXParameters。color 为 r/g/b/a，intensity 0–64，size 0.001–100，offset 为 x/y/z，particles 为布尔 |
| timeline | mode 为 OneShot、Loop、StartLoopEnd、EventDriven。duration 1/120–600 秒。持续模式另外检查 startDuration、endDuration 和循环窗口 |
| layers[] | 有序 VFXLayer，必需 id、modules。时间和变换随层。可省略配置字段以使用模型默认值。每层必须有且只有一个输出 |
| layers[].modules[] | 必需 id、typeId、dataVersion=1，其余按 GetModuleSchema。旗标用名称或逗号连接。资源字段为 id 字符串或 null |
| 事件和绑定 | 唯一事件来源为 uvfx.behavior.events 的 rules。Spawn 的 child 指向 Profile 资源。uvfx.behavior.motion 的 links 绑定 exposedParameters。无冗余顶层事件、轨道或模块表 |
| exposedParameters | ExposedParameter 数组，key 唯一，不能遮蔽内置参数，类型为 Float、Color、Vector、Bool |
| resources | 直接引用去重后按 id 序排列的 {id,type} 数组，须与实际字段一致。路径只在查询中展示，材质自身的纹理由该材质管理 |
| qualitySettings | 当前只支持 `{"policy":"InheritProject"}`，继承当前管线，不向源新增无效质量字段 |

曲线用 keys 数组，键为 [time,value] 或 [time,value,inTangent,outTangent,inWeight,outWeight,weightedMode]，按时间严格递增。可传 pre、post WrapMode，阶跃斜率用 Inf 或 -Inf 字符串。渐变用 colors 的 [time,r,g,b] 和 alphas 的 [time,alpha]，各 2–8 项，可传 mode。往返覆盖采样值、切线、权重、包裹模式、渐变色和透明度，不传 Editor 手柄选择或 Undo 历史。

## 错误与恢复

- EditorBusy、断连或重载时检查 Editor 状态及编译错误，刷新工具列表，重查目标再决定是否重试。WrongTool 说明读写分组错误。
- InvalidJson、TypeMismatch、InvalidArray、InvalidEnum、UnknownField、MissingType、UnsupportedVersion、DuplicateId、InvalidEffect、Cycle、ResourceMismatch 等先修正输入。step 错误含步骤路径，组合错误由最终模型校验定位。缺失引用用 MissingResource / InvalidReference。非法目录用 InvalidPath。
- StaleRevision、DirtyTarget、ReadOnly、WrongTarget、ConfirmationRequired、AlreadyExists 均不得盲重试。保留工作台现状，重新读取或派生新目标。删除和整份替换的 confirm 必须来自明确授权。相同新建请求不自动改名、不覆盖。
- 校验在内存草稿完成。已有 Profile 的批量修改合并为一次工作台 Undo。撤销后要单独保存。新建失败时仅尝试清理本次创建且身份匹配的对象。SaveFailed、IO、CommandFailed 或传输中断时检查目标路径、.meta、资源 ID、revision 与 dirty。若原资产提交后落盘异常，核对最后一条 Studio automation，按需撤销并仅保存该源。不要删除旧资源或无条件恢复整个目录。磁盘故障和进程崩溃不保证原子性。
