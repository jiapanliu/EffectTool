# Universal VFX Studio · 接口速查

## 2026-12-13 · 独立插件分发

StudioDistribution.EnvironmentReport() 返回当前管线、默认 Renderer、透明效果所需输入和包状态。Manifest() 收集完整安装内容并检查外部依赖。Export(destination, replaceExisting = false) 返回写入的资源路径。单特效继续使用 VFXPackageExport.Export。自动化调用者若使用 asmdef，请显式引用 UniversalVFXStudio.Automation.Editor。

## Editor 单特效迁移

`UniversalVFXStudio.Editor.VFXPackageExport.Export(VFXProfile profile, string destination, bool replaceExisting = false)` 返回按路径排序的 `string[]` 资源清单。仅在编辑器编译完成、当前配置及其依赖已保存时调用。destination 为现有目录中的 .unitypackage 文件，默认拒绝覆盖，显式传 true 才允许替换。校验失败或文件操作失败抛异常。调用方如需保存，应先确认用户意图再调用 VFXCommands.Save(profile)。工作台与脚本共用该入口。[操作说明](VFX_EFFECT_GUIDE.md)

## Phase 7 · 运行时预算与工作台预览

[安装和可运行调用](Phase7/Integration.md) · [池实现](../../Assets/UniversalVFXStudio/Runtime/VFXPool.cs)。VFXPlayer 和 VFXContext 提供 quality、cullDistance，默认 High 和 0。VFXInstance.Quality 返回构造时策略。VFXPreview(profile, quality) 使用同一策略。ProfessionalReview.Compare(label, quality) 导出样板矩阵和时序。

| 接口 | 语义 |
|---|---|
| VFXPool.Configure(profile, capacity, prewarm, quality) | 激活组件上配置，预热 0…capacity。槽位总数限制根实例，子项由父级另管 |
| TryPlay(context, out handle) | 未配置、源 revision 变化、池内重入、档位不符或耗尽返回 false。传 null 使用池档位。非法上下文抛出异常。请勿在运行中修改源 |
| Advance(seconds) | 由调用者每次推进。结束自动回收。禁用或 Dispose 释放整个池，重用前重新 Configure |
| Handle.Valid / Particles / Send / SetParameter / Stop(graceful) | 票号过期后不再能操作槽位，Particles 返回 0。参数类型错误仍抛出异常。Stop() 立即回收，Stop(true) 需要后续推进 |
| Capacity / ActiveCount / CreatedCount | 容量、在用数、配置后成功构造次数。仅统计父池，不代表全部存活原生对象 |

新增的预览请求字段见[自动化](VFX_AUTOMATION.md)。旧版参数与停止约定继续适用于普通 VFXPlayer。

## Phase 6 · Editor Automation

入口为 `UniversalVFXStudio.Editor.VFXAutomation.Execute(string json)`，Unity MCP 使用 execute_custom_tool → uvfx_query / uvfx_edit。详见[操作速查](VFX_AI_GUIDE.md)、[完整命令、配置和错误处理](VFX_AUTOMATION.md)、[可用 JSON](Phase6/Starter.json)。运行时依旧从 VFXPlayer.Play 接收上下文。

## Phase 5 · 六套样板调用

以下示例假定各 VFXPlayer 已引用同名源，变量由宿主提供。生成物默认启用即播。需要注入输入时调用 Play(context) 会替换该宿主的旧句柄，若要避免首帧自动启动可在实例启用之前配置。不同效果用不同宿主。默认时钟由 VFXPlayer 更新，无需重复 Advance。

```csharp
// Slash_Professional，宿主挂在挥砍平面，随动画起始播放
slash.speed = animationRate;
var cut = slash.Play(new VFXContext {
    camera = gameCamera, bladeRoot = bladeRoot, tip = bladeTip, seed = 1729
});
cut.SetParameter("Radius", 2.26f);
cut.SetParameter("ArcAngle", 190f);
cut.SetParameter("Width", .88f);
cut.SetParameter("color", new Color(.92f, 1, 1));
cut.SetParameter("intensity", 1.1f);
// 动画采样窗口结束时调用 cut.StopSampling()
// 仅在战斗系统确认命中时调用，空挥跳过
if (confirmedHit)
    cut.Send(VFXEvent.OnHit, new VFXPayload { position = point, strength = 1 });

// Shield_Professional，target 是护罩中心锚点
var ward = shield.Play(new VFXContext { camera = gameCamera, target = center });
ward.SetParameter("HitStrength", 1.2f);
ward.Send(VFXEvent.OnHit, new VFXPayload { position = pointA, strength = 1, sequence = 1 });
ward.Send(VFXEvent.OnHit, new VFXPayload { position = pointB, strength = .8f, sequence = 2 });
if (broken)
    ward.Send(VFXEvent.OnBreak, new VFXPayload { position = pointB, strength = 1, sequence = 3 });
else
    ward.StopGracefully();

// EnergyWave_Professional，projectile 自己移动，碰撞回调独立发送
var front = wave.Play(new VFXContext { camera = gameCamera, target = projectile });
front.SetParameter("Width", .75f);
if (confirmedHit)
    front.Send(VFXEvent.OnHit, new VFXPayload { position = point, strength = 1 });
// 需要立刻清场时 wave.Stop()。它也会释放父级持有的冲击实例。

var flame = fire.Play(new VFXContext { camera = gameCamera });
flame.SetParameter("Height", 1.15f);
flame.SetParameter("FlowSpeed", 1.2f);
// 熄灭时调用 fire.StopGracefully()，期间保持宿主启用

var stream = water.Play(new VFXContext { camera = gameCamera, worldControls = points });
stream.SetParameter("FlowSpeed", 1.25f);
stream.SetParameter("FoamIntensity", .9f);
// 在宿主的更新中原地修改 Vector3[] points

var bolt = lightning.Play(new VFXContext {
    camera = gameCamera, startpoint = sourceAnchor, endpoint = destination, seed = 1729
});
bolt.SetParameter("BranchDensity", .65f);
bolt.SetParameter("UpdateRate", 20f);
// 目标丢失时隐藏，调用 lightning.Stop() 释放
```

公开键区分大小写。用 color 表达主色乘数，intensity 表达增益。使用自动时钟时修改 VFXPlayer.speed，手动时钟修改 VFXInstance.Speed。实际显示秒数等于配置时长除以非零倍率。没有重复定义同义键。HitImpact 是短时子效果，跟随父空间。需要冲击固定在世界且独立于投射物销毁时，单独使用 Generated/HitImpact.prefab，并关闭原 Spawn 规则以免二次触发。

## Phase 4 · 运行时接入

将 Aegis Profile 交给 VFXPlayer，命中点由外部系统给出，使用世界坐标。以下变量由调用方提供。调用方可以在 VFXContext.onEvent、onPresentation 中提前绑定，接收首帧通知。

```csharp
var fx = player.Play(new VFXContext {
    camera = gameCamera, allowDistortion = highQuality, seed = 1729,
    onPresentation = (key, data) => Debug.Log(key)
});
bool accepted = fx.Send(VFXEvent.OnHit, new VFXPayload {
    position = point, normal = normal, direction = direction, strength = 1,
    target = target, source = caster, sequence = 1
});
// 破碎时由外部发送
fx.Send(VFXEvent.OnBreak, new VFXPayload {
    position = point, direction = direction, strength = 1, sequence = 2
});
```

- LiveArc 的 startpoint、endpoint 接受 Transform，空引用使用模块的本地端点。VFXContext.clock 为 Manual 时由宿主 Advance。显式传入 context 时请在其中给出所需引用和品质。VFXPlayer 默认从组件字段组装。
- 外部允许 OnHit、OnBreak、OnCollision、OnCustomEvent。自定义事件必须有 key。向量要求有限且长度小于 100000，strength 为 0–64，source 和 target 可空。非零 sequence 按实例严格递增，0 表示不去重，OnBreak 每轮仅一次。Send 返回是否接受，允许没有匹配规则。TriggerRipple(world, strength, layerId) 可直接对可见层发波。
- Event 通知全部事件，包括 OnPlay、OnStop、OnComplete、OnStateChanged。Presentation 只由 Notify 外发。状态名或 Phase 名通过 key 交付。CustomState 与 Phase 分开，Phase 包括 Idle、Start、Loop、End、Waiting、Complete。暂停时允许输入。回调中同步 Send 返回 false，需要连锁时由宿主在之后调度。
- StopGracefully 继续推进到素材尾部，StartLoopEnd 直接进入 End，之后 OnComplete 和 Completed 各一次。Stop 立即隐藏并复位，无完成通知，实例可以重播。VFXPlayer.Stop 和禁用组件会 Dispose，直接构造的实例由调用方 Dispose。子实例每父最多 8 个、最多两层后代，祖先引用跳过。Seek 和 Reset 清除历史，不派发停止通知。
- 事件规则修改已声明 Float。其他类型沿用 SetParameter。OnCollision 只接收外部传来的信号，不自动添加碰撞体。

## Phase 3 · 编辑命令

以下接口与工作台共用 UniversalVFXStudio.Editor.VFXCommands。新建、另存与生成路径限 Assets/UniversalVFXStudio 内。空配置可以新建，至少一个合法输出层才能保存。生成前检查源和目标，详见[制作指南](VFX_EFFECT_GUIDE.md)。

```csharp
var p = VFXCommands.CreateEffect("Assets/UniversalVFXStudio/Presets/MyEffect.asset");
var shell = VFXCommands.Append(p, MVPPresets.Load("Shield_MVP"));
var arc = VFXCommands.Append(p, MVPPresets.Load("Slash_MVP"));
VFXCommands.SetTiming(p, arc.id, 0.1f, 0.56f);
VFXCommands.Save(p);
VFXExport.GeneratePrefab(p, "Assets/UniversalVFXStudio/Generated/MyEffect.prefab");
```

- Append(p, source, 可选层 ID) 保留共享资源引用，为导入层和模块重分配 ID，合并被用到的扩展参数。相同键沿用目标默认，类型冲突拒绝。SaveAs 另建完整效果，SaveLayer 导出单层可播放预设。CloneModule + InsertModule 复制到空槽位。Assign 根据类型设置选中层输出。DependencyError 检查当前配置直接对象引用、类型和配置规则。
- SetTiming(p, id, begin, end) 接受含 delay 的实际起止秒，保持倍率和轮数。Change 包裹离散操作，Apply 处理序列化属性。自定义模块见[模块表](VFX_MODULE_REGISTRY.md)。VFXInstance.Loop 默认读取 Profile 模式，可在实例单独覆盖。TryGetLayerMatrix 返回可见层采样矩阵。sampleInputs 用于写入合成外部输入，不应回调播放命令。
- Editor 参考了 Unity 2022.3 的 [自定义 EditorWindow、布局和重载](https://docs.unity3d.com/2022.3/Documentation/Manual/UIE-HowTo-CreateEditorWindow.html)、[Editor Windows](https://docs.unity3d.com/2022.3/Documentation/Manual/editor-EditorWindows.html)、[Visual Elements](https://docs.unity3d.com/2022.3/Documentation/Manual/UIE-ElementRef.html) 和 [事件](https://docs.unity3d.com/2022.3/Documentation/Manual/UIE-Events-Reference.html)。


## Phase 2 · 运行时连接

动态 Ribbon / Tube 选 Line 或 CatmullRom。VFXContext.worldControls 读取世界点并在固定缓冲内转至层局部，优先于 localControls 与单 endpoint。两种数组均可原地更新，最多 256 点。VFXPath.BranchFrom(trunk, distance, end) 从主干指定弧长处引出一段独立分支。

```csharp
// 使用 Power Link.asset 作为 player.profile
var handle = player.Play(new VFXContext {
    clock = VFXClock.Manual, seed = 1729,
    motionTarget = target, endpoint = target, camera = Camera.main
});
handle.SetParameter("Power", 1.5f);
handle.Advance(0.1f);
player.Stop();
```

VFXPlayer 默认读取其 motionTarget、endpoint、bladeRoot、tip、facingCamera。显式传 VFXContext 时以传入值为准。target 驱动实例根，motionTarget 给运动模块，endpoint 是路径世界端点，localControls 可原地更新并优先替代整条路径点列。拖尾将 bladeRoot 与 tip 绑定到两个 Transform，StopSampling 停止继续写入，让旧段自然过期，Stop 清场。直接构造 VFXInstance 需 Dispose。

公开参数以 key 查找，区分大小写，内置 color / intensity / size / offset / particles 保留。ExposedParameter 支持 Float、Color、Vector3、Bool、单位和说明。VFXCommands.SetParameter 修改共享默认值并登记 Undo，实例 SetParameter 只改当前播放数据。Float 可从 min…max 重映射到 outputRange，再乘 multiplier 加 offset。Gain、Size、Motion、ParticleCount、Tint 连乘，Offset 累加，Visible 取逻辑与，ShaderFloat 只允许一个写入者。粒子数四舍五入并限制 0–512，变化时按种子从起点重模拟。

VFXPath.Build 与 At(distance) 返回位置、切向和截面方向。VFXGeometry.Acquire 返回可释放租约，不直接修改其 Mesh。DynamicGeometry.Update 可更新端点及控制点，退化路径返回 false。MeshAudit.Error 适合导入和测试，读取顶点流会分配内存。

## Phase 1 历史记录

命名空间 UniversalVFXStudio。场景中已有 VFXPlayer 并已指定 profile 时，可从宿主脚本调用以下代码。

```csharp
var handle = player.Play(new VFXContext { seed = 1729, clock = VFXClock.Unscaled });
handle.SetParameter("color", new Color(1, .45f, .16f));
handle.SetParameter("intensity", 1.5f);
handle.SetParameter("size", 1.2f);
handle.SetParameter("offset", Vector3.up);
handle.SetParameter("particles", true);
handle.Pause();
handle.Seek(.15f);
handle.Resume();
// 不再需要时调用 player.Stop() 释放实例
```

- 时钟为 Scaled、Unscaled 或 Manual。手动模式由调用方 Advance(deltaSeconds)。自动模式修改 player.speed，手动模式修改 handle.Speed。范围 0–16。父物体提供局部基准，target 有效时按目标变换计算世界姿态。
- defaults → 可选 context.parameters 整组替换 → SetParameter 单项覆盖 → 输出绑定、tint / gain 与局部包络。上下文参数复制到实例。强度 0–64，尺寸 0.001–100。类型或范围错误抛 ArgumentException。负时间无效。
- Play 重启，Pause / Resume 保留进度，Reset 停播并归零，保留实例覆写。OneShot 完成后保留可复用句柄，player.Stop()、再次 player.Play() 或禁用宿主会释放旧句柄。Burst 与 Completed 只在正播触发，Seek 静默。切勿跨释放持有旧实例。
- Editor 程序集使用 UniversalVFXStudio.Editor.VFXCommands。CreateEffect(path) 后 AddLayer(p,label,ModuleRegistry.Mesh)，AddModule(p,layer.id,ModuleRegistry.Curve)，SetParameter(p,"size",1.2f)，Save(p)，最后 VFXExport.GeneratePrefab(p,path)。Duplicate、Move 以稳定层 ID 为键。Change 支持 expected 修订检查，Apply 处理 SerializedObject 变更。调用 p.Error() 获取首条诊断，空值为有效。
- 路径限制在 Assets/UniversalVFXStudio 下。保存与生成拒绝非法配置，已有异源 Prefab 拒绝覆盖。编辑操作支持 Undo，磁盘生成与删除不属于普通 Undo。没有额外 MCP 协议。
