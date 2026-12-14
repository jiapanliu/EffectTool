# Universal VFX Studio · 安装、接入与扩展

[全部样板操作](../VFX_EFFECT_GUIDE.md) · [接口速查](../VFX_API_REFERENCE.md) · [实测限制](Review.md)

只迁移成品时用[导出 UnityPackage](../VFX_EFFECT_GUIDE.md)。此路径已在同版本空白 URP 工程验证，下面的完整制作工具依赖仅适用于安装工作台。

## 工程与首个效果

1. 本工程已经集成 Assets/UniversalVFXStudio。使用 Unity 2022.3.62f3c1 和锁定的 URP 14.0.12，等待导入和编译结束。无需升级包、替换 Renderer 或修改 QualitySettings。正式游戏 asmdef 引用 UniversalVFXStudio.Runtime。现有 Editor 自动化依赖 Newtonsoft.Json，MCP.Editor 还依赖本地 MCPForUnity.Editor。测试需要现有 Test Framework。迁到别处时先核对 GUID、依赖和授权，样板场景还引用原 Diagonal Cut 动画和 Preview Post Processing 体积配置。未做跨工程安装验收。
2. 在编辑态用 **Tools / Universal VFX Studio**。新建 Presets 下未占用的 .asset，保留或添加一个 Mesh 输出，形状选 Arc，材质用 Content/Alpha，主图用 Flow，遮罩选 Feather。半径 1.45，宽度 0.18，角度 130°，时长 0.6 秒。给该层加 Envelope，透明度从 0 升至 1 再回到 0。用时间尺拖至 0.15 / 0.3 / 0.55 秒，检查起落和尖端。
3. 在「相机对照」旁选择 High / Medium / Low，再切深、浅和舞台。此操作重建预览，不写源。按需要添加辅助层，保存、重开，再导出到 Generated 下未占用的 .prefab。Prefab 单向引用 Profile。不要直接改生成物。正式接入时由业务场景或资源系统引用 Prefab，单独放在 Generated 目录不会自动进入构建。
4. 预设制作优先复用现有 Profile、层和已注册模块。要制作变体，显式另存到自己的新路径，保留稳定 ID 和依赖检查，不要覆盖旧样板。六个现成例子可在 Samples/ProfessionalStage.unity 播放。顶部品质按钮循环切档并重播。点击命中，B 破碎，E 收尾，G 换背景，R 重播。

## 普通 Prefab 与池

下例脚本挂在游戏宿主上，firePrefab 拖入 Generated/Fire_Professional.prefab 的 VFXPlayer，view 指向游戏相机。默认生成物启用即播。若需要自定义上下文，先在未激活的父节点下实例化，再关闭自动播放。此例用根节点跟随宿主，结束后销毁实例。

```csharp
using UnityEngine;
using UniversalVFXStudio;

public sealed class FireExample : MonoBehaviour
{
    public VFXPlayer firePrefab;
    public Camera view;
    VFXPlayer fire;

    void Start()
    {
        var mount = new GameObject("Flame mount");
        mount.SetActive(false);
        mount.transform.SetParent(transform, false);
        fire = Instantiate(firePrefab, mount.transform, false);
        fire.playOnEnable = false;
        mount.SetActive(true);
        var fx = fire.Play(new VFXContext {
            camera = view, quality = VFXQuality.Medium, seed = 1729
        });
        fx.SetParameter("Height", 1.15f);
        fx.Completed += () => Destroy(mount);
    }
    public void Extinguish() { if (fire) fire.StopGracefully(); }
}
```

高频播放在专用激活物体上挂 VFXPool，脚本与池同物体。以下容量是示例，实际以目标机测量为准。池不会自动 Advance。场景卸载或禁用时 Dispose，重新启用时重新 Configure。OnEnable 在初始化前需确保 profile 已赋值。

```csharp
using UnityEngine;
using UniversalVFXStudio;

[RequireComponent(typeof(VFXPool))]
public sealed class WaveExample : MonoBehaviour
{
    public VFXProfile wave;
    public Camera view;
    VFXPool pool;
    VFXPool.Handle latest;
    void OnEnable()
    {
        pool = GetComponent<VFXPool>();
        pool.Configure(wave, 12, 3, VFXQuality.Medium);
    }
    public bool Launch(Vector3 localPosition)
    {
        var context = new VFXContext {
            camera = view, position = localPosition,
            quality = VFXQuality.Medium, seed = 1729
        };
        if (!pool.TryPlay(context, out var h)) return false;
        latest = h;
        return true;
    }
    public void ConfirmHit(Vector3 point)
    {
        latest.Send(VFXEvent.OnHit, new VFXPayload { position = point, strength = 1 });
    }
    void LateUpdate() => pool.Advance(Time.deltaTime);
    void OnDisable() { if (pool) pool.Dispose(); }
}
```

示例只保留最近一次句柄，多个投射物需各自保存句柄。失效调用返回 false。回调内避免同步调用池操作。有目标跟随时传 target，位置为目标局部偏移。事件位置是世界坐标。无战斗判定、角色位移或伤害处理。普通 VFXPlayer 显式传 context 后以该上下文为准，自动模式不要再手动推进。

## 档位配置

| VFXQuality | 粒子乘数 | 部分形状细分乘数 | 闪电噪声刷新倍率 | 允许折射 | 允许深度 |
|---|---:|---:|---:|---|---|
| High 默认 | 1 | 1 | 1 | 按相机 | 按相机 |
| Medium | 0.7 | 0.75 | 0.8 | 关 | 按相机 |
| Low | 0.4 | 0.5 | 0.6 | 关 | 关 |

在 Runtime/VFXQuality.cs 的 VFXQualityPolicy 集中调整常量并重新回归。VFXPlayer 或 VFXContext 选档，池按档建立，运行中换档需要重播。仅 Arc、Sphere、Ribbon、Tube、Branch 的 segments 大于 24 时降低且不小于 24。粒子按每层取整和 512 上限处理。核心提示若只用极少粒子，有取整为零的风险，应使用可见网格主体。默认 cullDistance=0；设置正值需同时提供 camera。距离外隐藏渲染，模拟继续。辅助层按下例显式选择，原六套源未加隐藏标签。

## 第十个模块的端到端例子

1. **数据与规则**。Runtime/VFXQuality.cs 中 QualityDetail 继承 VFXModule，lowestVisible 为枚举，Error 拒绝未知值。Runtime/VFXProfile.cs 在 ModuleRegistry 显式注册稳定键 uvfx.behavior.qualityDetail，校验每层唯一。保留 dataVersion=1，不改原枚举顺序。
2. **运行**。LayerRuntime 构造时读取启用的行为，按当前 tier 和 lowestVisible 计算 hiddenDetail，与距离结果共同写 forceRenderingOff。粒子、路径与逻辑可见性继续更新。该模块只控制自身渲染，不会自动隐藏单独 Spawn 的子项。
3. **工作台**。选辅助层 → + 模块 → 辅助层品质 → 最低可见品质 Medium。StudioDrawers.Title 和 Draw 使用真实序列化字段。VFXCommands 处理新增和校验。切 Low 时光晕消失，核心始终显示。
4. **AI**。Discovery 从公开字段生成版本、枚举候选和默认值，Constraint 说明影响。先用 GetModuleSchema 查询。下例是可传给 uvfx_edit 的 request 内容，name 必须未占用。命令创建可保存的两层示例，第一层始终可见。

```json
{
  "op":"CreateEffect","name":"DetailExample",
  "steps":[
    {"op":"AddLayer","label":"Core"},
    {"op":"AddLayer","label":"Halo","as":"$halo"},
    {"op":"SetModule","layer":"$halo","module":"uvfx.output.mesh","fields":{"radius":1.22,"width":0.1}},
    {"op":"AddModule","layer":"$halo","typeId":"uvfx.behavior.qualityDetail","fields":{"lowestVisible":"Medium"}}
  ]
}
```

5. **验证**。AutomationTests.QualityDetailFromCommandToRenderer 验证两层创建、Schema、Drawer 标题、三档渲染标志、锚点、非法档位和 JSON 往返。ProductionTests 验证视野恢复、共享源和种子重置。新行为按此链路接入。有独立状态的行为把状态放在运行层，增加 Reset、Park、Rent 和 Dispose 回归。纯姿态模块也可实现 IVFXBehaviour。
6. **新增 Shader 和预设**。优先用现有家族。新需求确实需要新 Pass 时，复用 Shaders/Includes，声明 URP 透明状态、颜色属性和时间输入，匹配 VFXShaderGUI，新增明确的材质资源，按实例用 MPB。保留无场景色、无深度和无 Bloom 路径，检查默认及使用中的变体。通过工作台把材质挂到层并存为新 Profile，记录贴图权属和导入设置，验证 Prefab 构建依赖、三背景及时序。
