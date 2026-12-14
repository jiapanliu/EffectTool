# Universal VFX Studio · Codex 制作指南

## Phase 7 · 复查品质

用 uvfx_query 实际调用以下两个请求。再把 quality 换成 High、Medium，保持 tick、相机、命中与端点一致。比较图像时为每次 CapturePreview 指定未占用的 name。PreviewEffect 返回根实例粒子数，隐藏辅助层可继续模拟，不应把它当成 GPU 负载。

```json
{"op":"GetModuleSchema","typeId":"uvfx.behavior.qualityDetail"}
```
```json
{"op":"PreviewEffect","id":"ae34863c871fc69499a960422fa44f7b:11400000","tick":48,"quality":"Low"}
```

本工程实测 Lightning 在 tick 48 为 High 18、Low 7。其他工程先重新发现资源 ID。[扩展闭环](Phase7/Integration.md)。

只在目标工程的非播放 Editor 中调用。下列命令均走 [同一个编辑入口](../../Assets/UniversalVFXStudio/Editor/Automation/Requests.cs)。没有额外服务、任意脚本参数或自动监听文件。

## 1　选工程，查能力

1. 用 `mcpforunity://instances` 与 `project/info` 核对 EffectTest 根目录。必要时通过 `set_active_instance` 固定工程。检查 `editor/state`、活动场景和 Console 差异。编译、导入或域重载中等就绪再继续。
2. 在 `mcpforunity://custom-tools` 查 `uvfx_query` 和 `uvfx_edit`。调用的是 Unity MCP 的 `execute_custom_tool`，两个工具都只收一个 **request 字符串**。下例可直接作为 MCP 参数。

```json
{"tool_name":"uvfx_query","parameters":{"request":"{\"op\":\"ListAvailableModules\"}"}}
```

3. 以下代码块均为 request 的内容。查询模块、材质或样板，再取实际返回的 id。不要按文件名拼 GUID，不要将引用拆成浮点数。

```json
{"op":"GetModuleSchema","typeId":"uvfx.output.mesh"}
```
```json
{"op":"ListAvailableResources","type":"VFXProfile","filter":"Professional"}
```

## 2　先组合再扩展

接近样板时先用 query 的 GetEffectInfo、ExportJson 查层和参数，再用 edit 的 DuplicateEffect 派生，取返回的新层 ID。空白制作可一次提交以下请求。重复使用名字会安全失败，重试前查询目标。

```json
{
  "op":"CreateEffect","name":"PulseExample",
  "steps":[
    {"op":"AddLayer","label":"Pulse","as":"$ring"},
    {"op":"SetModule","layer":"$ring","module":"uvfx.output.mesh","fields":{"shape":"Ring","radius":1.4,"width":0.08}},
    {"op":"AddModule","layer":"$ring","typeId":"uvfx.behavior.envelope","as":"$env"},
    {"op":"SetCurve","layer":"$ring","module":"$env","fields":{"scale":{"keys":[[0,0.2],[1,1.1]]}}},
    {"op":"SetParameter","key":"intensity","value":1.4}
  ]
}
```

只有现有输出、行为、材质、曲线、事件或预设组合无法表达需求时，才新增可复用的模块或适配器。先说明输入、资源生命周期、冲突与回归用例。当前工具不生成代码、不修改项目设置。

## 3　查验、预览与保存

示例使用已交付的紫晶护罩。选择对应工具，把请求作为字符串传入。PreviewEffect 返回时间、状态、粒子和包围盒，CapturePreview 在隔离相机上渲染并返回 PNG 路径。

```json
{"op":"ValidateEffect","id":"8353d6c53839d8440a1aebe0a3ec3d93:11400000"}
```
```json
{"op":"CapturePreview","id":"8353d6c53839d8440a1aebe0a3ec3d93:11400000","tick":96,"hitTick":70,"hit":{"x":-0.46,"y":0.21,"z":-1.28},"background":2,"zoom":1.12,"name":"WardReview"}
```

- 记录固定 tick、镜头和输入，依次拍深底 0、浅底 1、复杂底 2。每张图用独立 name。打开返回的真实文件检查方向、主体和衰减。调整后用相同参数再拍。
- `SaveEffect` 需要最新 id、revision 和非空 steps。先对内存草稿操作，整批通过才更新并保存。具体协议见[命令与 Schema](VFX_AUTOMATION.md)。验证并检查实拍后调用 `ExportPrefab`，传 id 和 name，核对返回的 Prefab。Prefabs 单向引用源。
- 若工作台有未保存修改，让作者在工作台决定保存或撤销，再读 revision。人工打开时选中 Profile，执行 Tools → Universal VFX Studio。Cast、命中和动态端点由宿主输入。自动预览不改当前窗口或用户场景。

## 4　掉线和替代入口

收到重载断连或超时，先等编译与 AssetDatabase 更新结束，再查实例、工具、目标 id、revision、dirty 和产物。只重试未完成步骤。检查响应 success、error 和 data，不能只看网络成功。测试任务取回同一 job_id 的最终 summary。

若 MCP 未列出工具，检查项目本地 MCP 包、插件启用项与 Editor 编译。可从已有 Editor 命令或 EditMode 测试调用以下 API，无需模拟点击。配置文件须显式读入并提交，不会自动执行。没有可用编辑器连接时，人工打开正确工程并恢复插件连接，人工决定未保存冲突、手改资源去留和最终视觉签收。

```csharp
using UniversalVFXStudio.Editor;
using Newtonsoft.Json.Linq;
// Editor 主线程，取现有配置校验，未写资产
var doc = JObject.Parse(System.IO.File.ReadAllText("Documentation/UniversalVFXStudio/Phase6/Starter.json"));
var check = VFXAutomation.Execute(new JObject { ["op"]="ValidateJson", ["document"]=doc }.ToString());
if (!(bool)check["success"]) throw new System.Exception(check.ToString());
// 首次创建时改用 ImportJson，并传 name。已有同 ID 时优先加载。
```

[三个实例、预览参数和证据](Phase6/Review.md) · [调用及失败处理](VFX_AUTOMATION.md)
