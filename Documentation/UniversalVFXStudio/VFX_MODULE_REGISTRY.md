# Universal VFX Studio · 模块注册表

## Phase 7 · 第十项行为

`uvfx.behavior.qualityDetail`（QualityDetail，版本 1）可附到 Mesh、Burst、Trail，每层至多一个。lowestVisible 枚举 High / Medium / Low，默认 Medium。选择 High 时中低档隐藏该层，选择 Low 时三档均可见。关闭模块恢复正常。只抑制渲染，保留锚点、事件和粒子模拟。严禁用于不可缺失的轮廓、范围提示、命中主体。完整注册、Schema、Drawer、命令和测试见[扩展示例](Phase7/Integration.md)。

## Phase 6 · 机器可读查询

ListAvailableModules 从运行注册表实时枚举 9 项。GetModuleSchema 按 typeId 查询公开配置、出厂默认值、范围和单位、选项、集合样例、动画提示、依赖与兼容输出。字段 id 使用模型字段名，记录 id 使用独立 GUID。range 为 null 表示无单一数值区间，条件和跨字段约束以 ValidateEffect / ValidateJson 为准。AddLayer / AddModule 还会填入工作台默认材质。动画提示须结合 Motion 通道和具体输出检查，不代表任意字段都能直接写曲线。[格式](VFX_AUTOMATION.md)

## Phase 5 · 原模块增量

注册表仍为 9 项。新增配置从原 Inspector 和运动栈操作。所有 Float Link 先按原 remap、multiplier、offset 计算。

| 所属模块 | 新增设置和使用规则 |
|---|---|
| Mesh / Trail / Burst | continuousTime 让着色时钟跨轮连续。每次 Play 重置，Seek 取请求时间 |
| Trail | selfSpan 大于零时沿层 Y 轴生成自有双点，零时读 bladeRoot / tip。跨位置历史用 World |
| Burst | stream 持续本地粒子，gravity 世界向下加速度，orbitRadius 和 orbitSpeed 为局部 XY 轨道。禁用原生模板，激活用 Activate。count 是活跃槽上限 |
| LayerMotion 步骤 | DemoTravel 仅无 target 时按轴与曲线位移。PathStart / PathEnd 与 Follow 互斥，依赖上方最近的动态路径或闪电 |
| LayerMotion 绑定 | Width 乘 Arc、动态 Ribbon / Tube 或动态 Branch 宽度。ArcAngle 乘 Arc 度数。Height 乘局部 Y。FlowSpeed 乘材质时钟。Dissolve 与包络取较大值。HitStrength 乘新命中的输入强度 |
| Lightning | variedBranches 启用分叉长度、能量及传播坐标变化，hideLostTarget 在真实目标销毁后隐藏。NoiseAmplitude、UpdateRate 为倍率，BranchDensity 取 0–1 并保留主干 |

端点从上一层取得，单独 Solo 时需同时 Solo 依赖路径。属性通道不产生新的模块 ID。

## Phase 4 · 行为模块

下表四项 dataVersion=1，每层每种至多一个。从「+ 模块」添加。ModuleRegistry、Profile.Error、StudioDrawers 和运行适配器共同处理。专用规则由 AnimationFields 绘制。

| 类型 ID | 参数与约束 |
|---|---|
| uvfx.behavior.ripple | Ripple，VFX_Surface 网格。初始半径、速度、环宽为局部单位，持续秒数、强度、衰减指数，世界命中点由当前层逆变换转入局部 |
| uvfx.behavior.lightning | Lightning，Branch 零轴心，无几何修改器。默认端点、振幅、空间频率、1–120 Hz、种子、分支宽度比。MeshOutput.rays 含主干，radius 控制侧枝长度，width 和 profile 决定宽度 |
| uvfx.behavior.flipbook | Flipbook，VFX_Flipbook 材质。1–64 行列，纹理尺寸须整除，零基起帧，0–120 fps、Loop / Hold / PingPong、帧混合。不可同时开启原生粒子分格 |
| uvfx.behavior.events | EventBindings，dormant 与最多 64 条 EventRule。trigger 选事件，filter 可选精确匹配 Payload.key，action 选本层响应。Emit 需要 ParticleOutput，Ripple 需要启用涟漪，SetFloat 需已声明且在范围内，Spawn 需子 Profile。完成事件仅可 Notify |

层激活按本层第一个有效采样重新开始，停止隐藏并清空本层，粒子 Emit 重新发射该层配置的一批。状态和参数修改仅影响本实例。

## Phase 3 · 行为扩展

ModuleRegistry.Keys 和 IsOutput 供菜单筛选。新增无状态行为需编写可序列化的 VFXModule 子类并实现 IVFXBehaviour.Evaluate(float normalizedTime, Transform layer)。在 Editor 与 Player 都提前调用 ModuleRegistry.Register<T>(唯一键)。Evaluate 按列表顺序在内置姿态、包络与运动之后执行，限于本层表现变换，不能持有共享播放状态。输出仍限现有三种有生命周期适配器的类型。

可选 StudioDrawers.Register(key, Action<SerializedProperty>)。未注册 Drawer 的行为从序列化字段自动绘制。测试示例为 Tests/EditMode/StudioTests.cs 的 OffsetProbe。MotionKind 追加 Emission 与 ShaderVector，AnimationFields 按步骤和绑定类型切换字段。图层与模块复制产生新 ID，曲线独立，资源引用共享。


## Phase 2 · 模块及生成器

| 类型 ID | 配置与行为 |
|---|---|
| uvfx.output.mesh | MeshOutput，16 种 Shape，静态模板、动态控制点、CPU 修改器或材质位移 |
| uvfx.output.trail | TrailOutput，双点、Local / World、历史容量、寿命、距离与角度补点、平滑、瞬移、距离或年龄 UV |
| uvfx.output.burst | ParticleOutput，可选原生模板、局部或世界模拟、Billboard / Stretch / Mesh、Custom1、网格序列帧 |
| uvfx.behavior.envelope | 层归一化时间驱动透明度、缩放、旋转与溶解 |
| uvfx.behavior.motion | LayerMotion，按序求值 steps，links 读取实例公开参数 |

Quad / Grid 取长高，Arc 用角度、收尖和宽度形成月牙，Ring / Disc 为环带和圆盘。Sphere / Dome 为整球和上半球。Cylinder / Cone 按高度采半径曲线，开口侧面。Radial / Branch 以 rays 控制放射条或主干与侧枝。Ribbon / Tube 用点列、圆或螺旋，Spline 固定 Catmull-Rom，Helix 为螺旋管。Custom 接受可读 Mesh。宽度曲线按 U 求值，UV0 可改距离，UV1 保留归一化坐标，顶点色按 U 渐变。MeshAudit 检查流、法线、Bounds、索引与退化三角形。

修改器从上到下应用。Bend 以 X² 弯曲 Y，Twist 绕 Y 转动，Taper 按 Y 缩放截面，Expand 径向偏移，Wave 与 Noise 分别以正弦和 Perlin 驱动 Y。动态时使用层秒数。

Translate、Spline、Orbit、Noise、Wave 位移相加，Local 基于父空间，World 基于世界，Target 按目标变换方向。Rotate 依次旋转，Follow 覆盖位置，LookAt / Billboard 覆盖朝向。最多一个 Follow 和一个朝向写入者。Pulse、Expansion 乘尺寸，Tint 乘 Gradient，ShaderFloat 写单一浮点属性。重复写同一 Shader 字段、覆盖保留字段和错误绑定类型均拒绝。

## Phase 1 历史记录

所有模块 dataVersion=1，Profile schemaVersion=1。通过 ModuleRegistry.Create 建立实例，业务 ID 与类型 ID 分开。每层恰好一个输出，可附一个包络。停用输出会跳过整个层。

| ID | 类型 | 参数与职责 |
|---|---|---|
| uvfx.output.mesh | MeshOutput | 独占 MeshRenderer。Arc / Ring 使用外半径和宽度，Arc 另有角度和收尖。Sphere 使用半径和细分。Ribbon 用 2–256 个局部点和宽度 |
| uvfx.output.burst | ParticleOutput | 独占 Shuriken，单次 0–512 个，控制速度、方向散射、初始范围、寿命和大小，局部 +X 为发射方向 |
| uvfx.behavior.envelope | Envelope | 不写 Renderer，提供透明度、缩放、溶解曲线和 Z 轴旋转增量 |

输出共用材质、纹理、遮罩、UV 流速、颜色、强度和 Bindings 位标记。网格细分 3–256。模块可注册数据工厂，但新增类型仍需接入校验、运行适配器及属性区，尚无通用第三方 Drawer 插件系统。
