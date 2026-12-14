# Universal VFX Studio · 闭环验收

## 2026-12-13 · 独立插件分发

- Unity 2022.3.62f3c1，URP 14.0.12，Windows DX11。源工程质量档 2，URP-HighFidelity，Universal Renderer。首次额外批处理启动被工程锁拒绝，改用现有 EffectTest 会话。原 DiagonalSlashComparison 未变脏。编译中修正导入器类型、程序集访问与测试依赖，最终无 C# 错误。域重载后有 MCP WebSocket 重连警告。MCP 10.3.0 接口程序集加载，未重新执行 AI 写入。
- 通过 StudioDistribution.Export 真实导出，未人工点击文件框。空白工程初测 EditMode 55/59，两个全库断言遇到用户空白 Test，两个深度断言失败。保留原件并在导出时过滤无引用空白草稿。只在验证工程将 Copy Depth 从 After Transparents 调为 After Opaques，两项深度复测通过。源工程没有改质量或渲染设置。
- 最终包 SHA-256 BA267135B7E8B03B66130B8BACEE6D302D73EC9C15F121D5D3E2871FDCFEBA74。移除临时工程的首轮导入内容后使用 -importPackage 重新导入。248 项，测试后对比 247 项文件内容一致，External.mat 增加 URP AssetVersion 元数据。无 MCP、有 Newtonsoft JSON 3.2.1，按 UniversalVFXStudio.Tests.EditMode 和 UniversalVFXStudio.Tests.Automation 联合过滤，EditMode XML 59/59 通过。
- 再移除隔离工程 JSON 包并确认自动化程序集退出。Test Framework 1.1.33，UniversalVFXStudio.Tests.PlayMode XML 7/7 通过。实际加载工作台、修改和撤销 Slash_Professional 强度。VFXPreview 默认相机，Zoom 0.78，强度 1.05，种子 1729，0.48 秒，320×180，深色、浅色、复杂背景三次回读均看到完整蓝白弧光，浅底对比稍弱。检查插件 Shader 支持和错误通过。未覆盖全部变体。
- ProfessionalStage 作为唯一场景构建 Windows x64 Development Player 成功，插件仅含 Runtime 和 Samples 程序集。D3D11 后台启动 8 秒日志无异常，主动结束，不代表实机画面、正常退出或性能验收。部分测试批处理在关闭阶段停留，按命令行和关闭日志核实再结束。清理隔离工程与临时日志，保留正式发布包。无 Git，使用 Assets、Packages、ProjectSettings 路径与 SHA-256 复核。

## 2026-12-12 · 单特效 UnityPackage 导出

实测范围限于编辑器内跨工程播放。临时工程 PlayMode 结果 XML 写出后，Unity 批处理卡在退出阶段，确认 PID、工程路径和测试程序集后单独结束该进程并清理缓存。未验证新工程的 Player 构建和正常退出。

- Unity 2022.3.62f3c1、URP 14.0.12、Windows DX11。源工程 SampleScene 有未保存修改，MCP 测试服务会自动保存场景，改用 Editor API 直接调用 UnityPackageTests 三个 NUnit 方法，3/3 通过。覆盖按钮、传递依赖、首次生成、无效与未保存配置、拒绝覆盖、显式替换、GUID 复用和无关修改保护。已核实窗口按钮可用，文件选择框未人工点击。C# 编译成功，域重载出现 MCP WebSocket 重连告警。未重跑历史全套。
- 首次导出触发 Unity 全局保存，另一个未保存的 Slash_MVP 被写盘。新增测试复现，加入同步导出保护后通过。按开工 SHA-256 恢复磁盘 revision 12，编辑器 revision 26 的序列化内容逐字核对相同且仍为 dirty。再导出六包后两者保持，SampleScene 仍未保存。
- 在临时空白同版本 URP 工程先单独导入 Slash，再导入另外五包。PlayMode 1/1 通过，逐个实例化并检查自动播放、Profile 校验、所用 Shader 支持及编译、停止销毁后 Mesh 缓存归零。手动时钟、种子 1729、黑底正交相机、384×216、0.48 秒，Slash 和 EnergyWave 另发 OnHit，各生成 1 个子实例。六幅回读图均已查看。
- 顺序为 Slash、Shield、EnergyWave、Fire、Water、Lightning。包内文件分别为 42、36、41、38、41、35，RGB 三通道字节和超过 48 的像素分别为 4350、3297、1915、3465、6089、2345，仅用于确认有画面。最终包的 asset 内容逐项对照源文件和已导入文件，差异为零，框架 Runtime、Shader、HLSL 齐全。临时工程、包与回读图用后清理。[复验步骤](VFX_EFFECT_GUIDE.md)

## 2026-12-12 · Phase 7 本机通过，正式签收待定

[逐项验收、作业 ID、故障处置和实拍](Phase7/Review.md) · [全部统计与复现步骤](Phase7/Performance.md) · [限制](VFX_KNOWN_ISSUES.md)。

- 在 Unity MCP 对 UniversalVFXStudio.Tests.EditMode、UniversalVFXStudio.Tests.PlayMode 依次执行 run_tests，按作业 ID 取回最终结果。开工 47 + 6，最终 55 + 7 全部通过，无跳过。检查所有 80 份源，ShaderUtil.CompilePass / IsPassCompiled 覆盖 7 个 Shader 的 9 个默认 Pass，消息 0。多次重载后回到 LibraryShowcase，预览场景数保持 1，Mesh 缓存 0。
- Windows Mono Development 专用构建 0 错误 0 警告。首轮自动相机无法得到可信计数，正式基线与复测均改用固定离屏渲染。High 50 光波推进 P50 18.831 → 5.213 ms，50 动态雷电 20.236 → 11.127 ms。没有取得有效 GPU 时间。低档、过绘、内存和尾部风险详见原始表。
- 保留阶段原有样板与测试。未清 Console。期间出现已有 MCP 重载断链告警、错误构建路径和一次生命周期测试失败，均已定位并复验。构建与测试工具写回的配置按原 SHA-256 复原。

## 2026-12-12 · Phase 6 实测通过

Unity 2022.3.62f3c1、Windows Editor DX11、High Fidelity、URP 14.0.12、UniversalRenderer。前置 Phase 5 功能回归 40 + 5，人工审美复核仍保留。

| 验收 | 结果 |
|---|---|
| 6.1 查询 | 初次真实调用 9 项、142 个资源。错误 typeId 返回 MissingType。按项目根目录核对路由 |
| 6.2 批量与生成 | 自动化专项 3/3，e0f7ae9a127546fda4eb6b13f1918761。空白、曲线、绑定、重开、赋值、生成、重复导出、过期修订及整批失败保护 |
| 6.3 JSON | 专项 5/5，c093679f4e5644d3aa19d7ceed43e131。逐项往返原 77 份源，校验错误导入前后磁盘文本相同。v0 输入迁移通过 |
| 6.4 MCP | 两个工具均在 custom-tools 返回，实际查询、故障响应、派生、修改、预览、导出。Starter.json 经 Editor API 和 uvfx_query.ValidateJson 通过 |
| 6.5 人机互通 | 三个演示逐份 VFXStudioWindow.Load、Prepare 非空，JSON 从磁盘读回与当前导出等价。临时源用原生 SerializedObject 和 VFXCommands.Apply 修改后自动化读到 1.25，脏写拒绝，保存后批改至 2，Undo / Redo 通过。未手点系统对话框 |
| 最终 EditMode | **47/47**，跳过 0，d30e7f4a9e2e4a16a8fe0e667d932e28。含 80 份源往返、环和删除保护、渐变与时间轴、工作台回归 |
| 最终 PlayMode | **6/6**，跳过 0，1cad101bb32740d0b09d69134512a26c。三份 Prefab 独立播放、命中、端点移动顶点变化、停止回收与旧样板 |
| 编译与现场 | scriptCompilationFailed=false。模块下七个 Shader 默认材质 9/9 Pass 经 ShaderUtil.CompilePass 和 IsPassCompiled 核对，消息 0，未枚举所有变体。末次检查非播放，LibraryShowcase 未变脏，预览场景数 1、网格缓存 0。Console 错误和警告查询最终 0，未主动清空 |

### 故障、修复和复验

- EditMode 测试起初缺少 Newtonsoft 引用，已明确引用现有 nunit 与 Newtonsoft DLL。首次测试创建了正式输出目录，引发空目录清理提示。后续作为正式交付目录使用，临时资产已清理。域重载期间有 WebSocket 未初始化警告与 session 断开，重新检查 ready_for_tools、编译和工具后继续。
- 首轮命中定位后实例暂停，推进无效。改为 Play 与逐 tick 推进，复拍 70 / 96 / 138 tick 看到了亮点、扩散环和消退。三组共 18 张留档，实际相机参数及观察见[制作记录](Phase6/Review.md)。重复输出三份 Prefab 的 GUID:localFileID 均相同。
- 测试工具将 ProjectSettings 的 runInBackground 与 EditorSettings 的 m_EnterPlayModeOptionsEnabled 持久值改为 1。Editor API 两值均 false。逐文件计算仅该位恢复为 0 的 SHA-256，与开工完全一致才写回，再次核对通过。
- 复跑用 Unity MCP run_tests 按 assembly_names 依次指定 UniversalVFXStudio.Tests.EditMode 和 UniversalVFXStudio.Tests.PlayMode，mode 同名后缀。每次等 get_test_job 的最终 result.summary。禁止在用户未保存的场景中擅自进入播放。[适用边界](VFX_KNOWN_ISSUES.md)

## 2026-12-12 · Phase 5 实测

Unity 2022.3.62f3c1，Windows Editor / DX11，URP 14.0.12，High Fidelity，UniversalRenderer，Linear，Test Framework 1.1.33。工具为 Unity MCP 与本地 Editor API。上一阶段记录为 EditMode 35/35、PlayMode 4/4。本次保留旧测试，新增 5 个 EditMode 和 1 个 PlayMode 测试。

| 项目 | 结果 |
|---|---|
| 最终 UniversalVFXStudio.Tests.EditMode | **40/40**，跳过 0，74777298b2834911a726572efe52ef04 |
| 最终 UniversalVFXStudio.Tests.PlayMode | **5/5**，跳过 0，2af2935cee6a4d15a9987f6bbbf7374b |
| C# 与 Shader | 重编和域重载完成，scriptCompilationFailed=false。对模块内 7 个 Shader 临时材质逐 Pass 调用 ShaderUtil.CompilePass 与 IsPassCompiled，9/9，消息 0。非全变体测试 |
| 源、复用及导出 | 77 个 VFXProfile 通过 DependencyError。八个新源依次由 VFXStudioWindow.Load、Prepare 和预览定位。另用相同 VFXCommands 将强度改至 0.96 后恢复原值再保存，八个同源导出均保留 GUID 与正确 Profile。未手点系统对话框 |
| 实际播放 | 叠加加载 ProfessionalStage，等待 Start，八项逐一切换。再独立实例化八个导出 Prefab，检查自动播放、可见输出、停止和释放。关闭后网格租约回到起点 |
| 环境及边界 | 起止 LibraryShowcase.unity，未变脏，最后非播放，预览场景数 1，网格缓存 0。Console 开工和最终查询错误及警告 0，未手动清空。测试工具在磁盘留下 runInBackground 和 m_EnterPlayModeOptionsEnabled 临时值 1。引擎内均为 false，仅当把对应字节还原为 0 后 SHA-256 完全匹配开工值才写回。旧 Profile、材质、场景和包未见文件差异。无 Git，不判断历史状态 |

### 可运行用例与失败处理

- ProfessionalTests 验证光波 0.5 秒的 6 和 3 m/s 位移、跟随动态目标无叠加、OnCollision 不生成冲击、OnHit 生成和 Stop 清理。护罩跨 6 秒循环、移动锚点、连续 4 槽、命中增益、溶解、正常关闭和重复破碎。火焰 10 秒循环、缩放、流速输入、停止后 0.61 秒仍有粒子，0.91 秒清零。
- 水流局部控制点动态改动后，泉眼和三组落点层与截面中心误差均小于 0.001 m。检查弯道相邻截面距离与 U 单调增长。雷电固定种子 49 重播顶点一致，调整宽度、噪声、密度和频率后更新，间距 0.001 m 时 Bounds 收缩，重合或已绑定目标销毁后四层隐藏。
- ProfessionalPlaybackTests 在 0.45 秒核实 Diagonal Cut 的 11°、世界刀根及刀尖半径 0.675 / 2.26、双点网格多于 10 顶点。空挥子实例 0，发 OnHit 后变为 1，结束清场。该工程未提供战斗系统，使用真实事件 API 注入测试 Payload。
- 首轮 EditMode 40/40。首次 PlayMode 4/5，未绑定雷电 Prefab 的 Unity 空引用被当作目标销毁。改为跟踪有效绑定历史。第二次 4/5，场景异步加载后首个 Start 与测试手动驱动时序冲突，停止后多一个子物体。Start 增加已有句柄保护，测试显式等待初始化。复跑 b63c3192a4a04ae587599e79520b1f3a 为 5/5。追加工作台帮助和路径校验后再跑两组，结果见上表。
- 首次编码 RGB24 被 MediaEncoder 拒绝，Console 报格式 3 需 4。改为复用 RGBA32 回读纹理，重新编码成功。核对 MP4 容器为 AVC1，486 帧，16.20 秒，960×540，30 fps。验证了相机原帧与编码结果元数据，未对整段编码文件逐帧解码。

### 实拍和复跑

[各帧判定与复用表](Phase5/Review.md) · [分层](Phase5/Layers.png) · [完整录制](Phase5/Playback.mp4)

在非播放且展示场景未打开时，使用 UniversalVFXStudio.Editor.ProfessionalReview 的静态方法。Capture 的数组为第一和第三行 tick，最后两个参数为中排 tick 和单格宽。固定每步 1/120 秒。下列调用会更新本目录 Phase5 的同名文件。场景由同一 Set 方法叠加构建并关闭，保存的展示场景由 PlayMode 验证。

```csharp
ProfessionalReview.Capture("Slash", new[]{33,47,54,62,68,83},58,480);
ProfessionalReview.Capture("Shield", new[]{16,56,80,124,143,143},96,480);
ProfessionalReview.Capture("EnergyWave", new[]{15,42,93,65,75,129},69,480);
ProfessionalReview.Capture("Fire", new[]{20,239,240,139,165,198},105,480);
ProfessionalReview.Capture("Water", new[]{24,84,147,104,104,173},104,480);
ProfessionalReview.Capture("Lightning", new[]{5,24,76,87,96,106},48,480);
ProfessionalReview.Layers();
ProfessionalReview.Record();
```

- 六图中排右格采用 HDR 请求、原项目 Bloom 阈值 0.91 / 强度 0.42 / 散射 0.55 和 Neutral。按上表顺序统计每格 129600 个 LDR 像素，任一通道 ≥250 分别为 345、286、319、3129、197、47。三通道同时 ≥250 分别为 2、0、14、0、0、0。未见大片纯白遮蔽，火焰红通道接近饱和区域较大。指标仅描述这些采样帧，不证明 HDR 线性值未裁切。
- Plume64 每格从 (2,2) 起每隔 4 像素取 R 通道，计算 64 对相邻格的绝对差均值。末格到首格 7.48 / 255，全部平均 7.67，范围 6.71–9.17。结合 239 和 240 tick 回读，未见异常跳切。未测长期视频压缩、其他设备和实际游戏镜头。

## Phase 4 · 2026-12-12

- 4.1 · EditMode 26/26，6e3c5bf8d53a4bc992094635576eb3c2。Game Camera 正交，256×192，热浪 0.2 秒。开启与关闭时 G 差超过 5 的像素超过 500，关闭与相机缺输入逐像素相同，中央有色。
- 4.2 · EditMode 27/27，a269550042004ae4874957efc86c3b57。旋转、非均匀缩放、第五次替换最老槽、跨根循环半径、过期与另一实例零能量通过。
- 4.3 · EditMode 29/29，e658244104ba4cb9910934704651aba8。端点立即跟随、分支连接、噪声刷新与倒拖、退化隐藏、释放，序列帧三模式和倒拖实拍比较通过。首轮定位 15/16 秒落在第 112.5 tick，末帧从 113 tick 验证。临时配置 Undo 造成活动场景脏标记，探针逐次核对 dirtyID 后仅恢复探针标记，专项测试改用内存结构直接构造。
- 4.4 · EditMode 32/32，ad17708c0cf94e99999181dfbfa551fa。开启、循环回绕、破碎、优雅和立即停止、非法向量、NaN、空目标、重复序号、状态切换、嵌套派发、回调释放、公开值复位、自引用拦截、8 子实例上限和回收通过。
- 4.5 · 工作台接入后 EditMode 32/32，8b148a26d2434f3ca9865ab2c2c0178a。专项场景首轮 PlayMode 4/4，b3d4c91fc95c4a4890fa081eb2a7995f。工程续接后修正 StudioEvents 路径符号和 Contour 保留字。初拍时水流缺泡沫，定位 SSAO 深度法线预通道缺失。增加样板 DepthOnly、DepthNormalsOnly，拉开接触深度，调整泡沫遮罩采样与雷电细枝覆盖。
- 最终 EditMode **35/35**，736ad5083875442893b572899918d934。384×216 正交与透视分别对比高档、关闭折射、缺少输入。交界红通道差大于 50 的像素超过 50，折射绿通道差大于 12 的像素超过 1000。工作台端点、命中、破碎、Seek 清除事件、预设依赖和原 60 示例回归通过。
- 最终 PlayMode **4/4**，e2a956c3c5ef4e2385d778c6df067d49。两组均按 UniversalVFXStudio.Tests.EditMode / UniversalVFXStudio.Tests.PlayMode 过滤，跳过 0。AdvancedTests 叠加加载保存的场景，六个 VFXPlayer 自动播放，移动端点、多次命中、破碎只通知一次、单次发射、结束清空、动态 Mesh 销毁和租约归还通过。两套 MVP、WardSweep 和 LibraryShowcase 回归通过。
- 编译环境为 Windows Editor，Unity 2022.3.62f3c1，URP 14.0.12 High Fidelity，DX11。ShaderUtil.CompilePass 强制编译 Studio 7 个 Shader 共 9 个 Pass，均编译成功，消息 0。最终 Console 查询错误 0、警告 0，无清空操作。起始 LibraryShowcase 未保存或切换，最终未变脏。工作台关闭，预览场景数 1、网格缓存 0。没有 GPU 计时、设备指标或独立 Player 结果。旧预设写盘差异见[风险](VFX_KNOWN_ISSUES.md)。

### Phase 4 实拍复验

在非播放且专项场景未打开时调用 UniversalVFXStudio.Editor.AdvancedVerification.Capture()。只在叠加打开的专项场景内手动采样并关闭，更新本目录 Phase4 的七张场景证据。相机 (0,0,−8)，正交半高 3.26，透视 44°，1088×612，无后处理，种子 1729。全体推进 0.7 秒，护罩在 (−0.42,0.22,−0.86) 与 (0.48,−0.28,−0.83) 方向归一后投影到半径 1.16，间隔 0.15 秒，再推进 0.1 秒。破碎图在发送 B 对应事件后推进 0.18 秒，实际取 21 tick。

| 对照 | 观察 |
|---|---|
| [等高线](Phase4/Stage.png) · [透视](Phase4/Perspective.png) | 双波中心分开，右上热浪扭曲等高线，右下环形位移。水流绕三处交界产生有间断的泡沫，雷电分支附着 |
| [关闭折射](Phase4/Low.png) · [缺少相机输入](Phase4/Fallback.png) | 均保留主体，前者仍有泡沫，后者关闭交界。无黑屏 |
| [深底](Phase4/Dark.png) · [浅底](Phase4/Light.png) · [破碎](Phase4/Break.png) | 纯色底只能看着色，浅底亮部对比下降。破碎时壳层按六角纹消散并出现粒子 |
| [统一工作台](Phase4/Workbench.png) | 真实 Editor GUIView 回读，Aegis 命中后暂停，显示测试输入、Loop、时间段线和缺输入提示。另打开 Mirage 共享材质编辑区验证生成 MaterialEditor。没有使用 Computer Use |

## 2026-12-12 · Phase 3 验收

EffectTest，Unity 2022.3.62f3c1，Windows Editor / DX11，URP 14.0.12 High Fidelity，Forward，Test Framework 1.1.33。通过 Unity MCP 重新核对实例与根路径。现场只有已保存的 LibraryShowcase，非播放。Console 基线错误与警告均 0。没有使用 Computer Use，没有清空 Console。

| 检查点 | 结果与证据 |
|---|---|
| 上阶段门槛 | EditMode 19/19，5920cda088424758848aeefcfa2a50fc。PlayMode 2/2，fb076b4035a3430184c17e969200d8dd。修正后的 60 个示例通过暗底非空检查，复看 Gallery、Light、Stage 六页。Drops 回到粒子页第二行第二格，图集粒子无整块方底，浅底加法对比下降。Phase2 的图已由原有 Verify 刷新，下方旧表的耗时和缺陷描述仅指首轮 |
| 3.1 | EditMode 20/20，40b019d8bbac454ca538c89dd83141ac。另注册 OffsetProbe，验证跨层复制独立、同槽拒绝、Solo/Mute 与实际姿态。Unity GUIView 内部回读三栏、挥砍与粒子 |
| 3.2 | 21/21，75e9b4192fb746e99abb1f894d90a23c。透视旋转、三背景真实像素、重复 Dispose、活动场景、RT 及预览计数。窗口中复看 1.8 m 参照、网格、球壳和光环 |
| 3.3 | 22/22，83c5ba03fe174d61b03fbe07b5d3abb5。0.2 秒起效、2 倍、两轮，0.5 秒时归一化值 0.2、Shader 秒数 0.1、向量分量 0.2、RGB 增益 0.4。跨轮两次发射，倒拖不重复外发，结束时清场 |
| 3.4 | 23/23，3aab4ea45e82411ba9de42612d8597ad。空白 Profile 加入两组源、重新排序、序列化修改、独立另存与单层预设、卸载重读、缺失材质拦截、Prefab 来源一致 |
| 3.5 | 24/24，fc42282e7a31415192478c4114a993f8。反复重建窗口与回收、删除撤销重做、非法时间拒绝。加入原生粒子模板和手改 Prefab 速度保护后 25/25，826afd6898794955bbfa8248cf532866 |
| 最终 EditMode | **25/25**，1bf54bee02484367b98f8ac75721c7b5。包含失败命令回滚和测试组隔离。启动前、结束后同为 6 层、revision=5、灵光外壳、dirty=false |
| 最终 PlayMode | **3/3**，703a2b7cb1d34ff5a7088cf4e532fde4。关闭工作台后自动实例化导出物。WardSweep 在 0.575 秒六个 Renderer 启用，2.575 秒只剩两层护罩，4.575 秒再次出现火花，Stop 下一帧子物体为零。两个 MVP 和六页展示回归通过 |
| 编译与清理 | 最终 scriptCompilationFailed=false。ShaderUtil 回读 Stage、VFX_Unlit、VFX_Flipbook、VFX_Surface、VFX_Trail 的消息均 0。域重载中曾有 MCP WebSocket 未初始化告警，最终 Console 查询 0 错误、0 警告。窗口数 0，预览场景数 1 → 2 → 1，静态 Mesh 缓存 0，活动场景未变化且未变脏 |

**操作实测**　在本次临时 Profile 用 EditorWindow.SendEvent 驱动预览半径、时间条、Esc、资源投放。半径 1 → 1.384208，时长 0.4 → 0.491667，撤销再重做往返正确。左边界拖动后 Esc，修订号仍为 3。DragUpdated 和 DragPerform 投放 Flow，修订号到 4。保存后真实重编、重载，核实同一源、层和模块选择、0.275 秒、Flow 与半径。临时资产及其 meta 已清理。组合样板通过窗口资源检索与加入处理函数和共用命令制作、保存、重开、导出，没有手点系统文件对话框。

**回读与修正**　Unity 编辑器窗口首次核对分栏和字段，第二次加入网格、参照与真实相机画面，后续发现短轨标签截断与白色手柄字对比不足。根据宽度缩短轨道文字，完整时间移到悬停提示，手柄文字加深色底。最终 [工作台](Phase3/Workbench.png) 中短轨显示起点，运动栈仅显示 Emission 相关字段。专用相机 640×400、正交半高 2.05、Z=-8、种子 1729、0.575 秒、19 粒子。[深](Phase3/WardSweep0.png) · [浅](Phase3/WardSweep1.png) · [舞台](Phase3/WardSweep2.png)。暖色弧光与球壳分层可读，浅底火花较弱。

**发现与处置**　早期 EditMode 作业结束后，刚刚在同一 Undo 组制作的样板在内存退回空白，磁盘仍保持完整。核对本地 Test Runner 的 PerformUndoTask.RevertAllDownToGroup，重读本轮新样板并隔离离散命令及保存的 Undo 组，按原顺序复测通过。MCP 测试运行期在磁盘留下 runInBackground 与 m_EnterPlayModeOptionsEnabled 的临时值；引擎内均已恢复 false，仅在候选字节 SHA-256 与开工值完全一致时恢复这两项，复核 Packages、ProjectSettings、原场景、旧预设和材质哈希一致。无 Git，按开工 1172 项路径和哈希比较，Unity 自动刷新三个模块 csproj。未做独立构建、实机性能、正式战斗镜头或所有外部组件兼容验收。

**复跑**　在编辑态按程序集依次运行 UniversalVFXStudio.Tests.EditMode 和 UniversalVFXStudio.Tests.PlayMode，等待各自终态。EditMode 中 LibraryVerification.Verify 会更新 Phase2 取证图。Phase3 图片为本次 Editor API 回读，不是每次测试自动生成。


## Phase 2 · 2026-12-12 · 最终复验受阻

EffectTest，Unity 2022.3.62f3c1，URP 14.0.12，Windows DX11，NVIDIA GeForce RTX 4060 Laptop GPU。以下区分已完成的引擎实测与之后的修改。

- MVP 基线最初 EditMode 9/10，发现 Slash_MVP 两层与生成器不一致。对齐层时长 0.46 s 和旋转参数后 EditMode 10/10、PlayMode 1/1。几何与路径切片 EditMode 13/13。均为阶段中途结果。
- 首轮带图形设备批处理使用 Editor/LibraryVerification.Run。修正初始空场景的打开方式后，Logs/UVFX-Audit.log 记录 60 个 Profile 校验、10 个材质首 Pass compiled=True、Shader 消息 0、最后缓存 0。URP Camera.Render 实拍，1080×648，正交相机位于 Z=-12，半高 5.6，默认种子 1729、Power=1。粒子页推进 32 步，其他 48 步，每步 1/120 秒。截图不含 IMGUI。
- 下表为**修正展示问题之前**的数据。先预热 3 步，再用 Stopwatch 测整页连续 60 个模拟步，GC.GetAllocatedBytesForCurrentThread 增量各为 0 B。排除页面创建、切换、完整循环重发、UI、GPU 和截图。仅为本机抽样，不能换算成目标帧率。

| 页 | 格数 | 60 步总毫秒 | 暗底 | 浅底 |
|---|---:|---:|---|---|
| Geometry | 16 | 1.608 | [暗](Phase2/Gallery1.png) | [浅](Phase2/Light1.png) |
| Modifiers | 8 | 10.812 | [暗](Phase2/Gallery2.png) | [浅](Phase2/Light2.png) |
| Shaders | 8 | 0.781 | [暗](Phase2/Gallery3.png) | [浅](Phase2/Light3.png) |
| Particles | 8 | 1.549 | [暗](Phase2/Gallery4.png) | [浅](Phase2/Light4.png) |
| Motion | 12 | 1.875 | [暗](Phase2/Gallery5.png) | [浅](Phase2/Light5.png) |
| Paths + Power | 8 | 51.311 | [暗](Phase2/Gallery6.png) | [浅](Phase2/Light6.png) |

**修正与证据边界**

离线检查首轮暗底截图。在各格中心取 192×120 区域、横纵步长 2，统计与背景 RGB 差值之和超过 10 的采样点。60 格中的 59 格有可见像素，唯一空格为粒子页第 6 格 Drops。这项检查不能证明每格动画正确。

实际画面暴露 Drops 偏离格子、Sheet Particles 方底，另查出 CPU Wave 错配 Bend。现已修正发射坐标和速度、图集遮罩及 Wave 配置，Expansion 叠加颜色渐变。修正后 MCP 请求编译成功，Console 查询 0 项错误或警告。写入后磁盘核实三个 Profile 版本分别为 2、2、3。进入 LibraryShowcase Play Mode 后 MCP 反复 WebSocket 断线，状态、停止和渲染回执均未取到。未清空 Console。截图仍为首轮，不能据此认定修正后通过。

随后补齐预览合成锚点、世界控制点、分支接口和测试。使用该 Unity 自带 Roslyn 与项目 Bee 引用独立编译 Runtime、Samples、Editor、两个测试程序集，全部通过，临时产物已清理。离线核对 60 个不同 Profile 引用，Runtime 无 UnityEditor 引用。读取原始 PNG，以对边 RG 的平均绝对差检查接缝，Erosion 0.01308、Hexagon 0、RippleNormal 0.00640、VectorFlow 0.01206。Streak 横纵采样差 0.667，EmberRamp 绿通道差 0.906，导入配置无压缩。

**恢复后复验**

1. 重新核对实例路径、编辑状态及未保存内容，退出本次专用演示播放，等待编译与域重载，核对 Console 差异。安全时恢复原 Samples/MVP.unity。
2. 按程序集运行 UniversalVFXStudio.Tests.EditMode 与 UniversalVFXStudio.Tests.PlayMode，取回最终 job。PhaseTwoIntegrationTests 检查实例 Power 联动、种子重播、路径、外部资源、GPU Bounds、拖尾预览和纹理。PlayerTests 覆盖两个 MVP 及展示页实际加载、世界粒子位置和回收。
3. EditMode 的 RenderShowcaseInIsolation 调用 UniversalVFXStudio.Editor.LibraryVerification.Verify()，附加加载专用场景，检查每格暗底非空、三种背景、材质诊断与缓存恢复。复看 Phase2/Gallery、Light、Stage 各六张图，核实修改与性能，更新本表。未做独立 Player、移动端、GPU 时间及完整美术验收。

## Phase 1 历史记录

2026-12-11，EffectTest，Unity 2022.3.62f3c1、URP 14.0.12、Windows Editor DX11、Linear、High Fidelity。MCP 连接过重载后通过同一编辑器的本地 MCP 服务续验。按程序集调用 run_tests 和 get_test_job，或在 Unity Test Runner 选择以下两个程序集。

| 检查 | 结果 |
|---|---|
| UniversalVFXStudio.Tests.EditMode | 10/10，无跳过。作业 196f1ca870ab4c6882384a70a03d9670。四种网格、缓存、错误输入、稳定 ID、复制、排序、磁盘往返、Undo / Redo、生成所有权、逐帧亮刃同步、实例颜色与尺寸及强度实际像素、20 次关闭回收、粒子和单次及循环边界 |
| UniversalVFXStudio.Tests.PlayMode | 1/1，无跳过。作业 6b37ad54c01340b0b750157f047f11a5。窗口关闭，测试用 AssetDatabase 取两个导出物，实例化后由运行时自动播放，覆盖结束、循环、停止、手动时钟、重复播放及禁用清理 |
| 编译 | refresh_unity 后已完成重载，scriptCompilationFailed=false。Runtime 源码无 UnityEditor 引用。ShaderUtil 同步检查 Alpha、Additive、Surface、Stage 各 1 个 Pass，全部已编译且消息为 0。最终 Console 查询无错误、警告 |
| 工作台与资源 | 打开窗口，切换两个 Profile，关闭预览。最终独立回读前后 previewSceneCount 为 1 → 1，网格缓存 0。命令与测试覆盖编辑、保存、重载、导出，未逐个手点所有控件 |

**观察与证据**　专用场景正交 size 2.72，关闭后处理，种子 1729。样板相机在舞台网格背景 0.175 s 可见主体、19 粒子及护罩，0.325 s 可见溶解，深底 0.65 s 挥砍结束、粒子清零、护罩继续。浅底 0.21 s 亮刃对比度降低。早期 0.075 s 观察到亮刃分离，已对齐时长与旋转，修复后用独立预览在 0.075、0.175、0.325 s 重看，外缘贴合。最终图为正交 size 2.05、560×360、深底、0.175 s 的 Unity PreviewRenderUtility 回读。[挥砍](Slash_MVP.png) · [护罩](Shield_MVP.png)

**排错**　原生粒子初次采样为零，增加零时刻初始化后正播和拖动一致。Stage 中 line 与 HLSL 保留字冲突，改为 StageLine 后编译通过。首次 PlayMode 通过，续验时作业 ec7d3751dcb8497480ac7f369c6af902 因单帧未满模拟步长失败，改为等待首个 tick，2 秒超时，复跑通过。MCP 曾出现 WebSocket 重连警告，未清空 Console。

**边界**　原对比场景一度出现两盏灯的附加 URP 组件脏标记，核对层级后未写回，最终回到 DiagonalSlashComparison，非播放且未变脏。原两个场景、manifest 和 lock 哈希与 Phase 0 一致。Unity 重新生成了解决方案和程序集项目文件，排除新模块后旧 864 项汇总指纹与 Phase 0 不同，无 Git 基线，不声称整个工程字节一致。未跑独立构建、跨设备、正式游戏镜头及性能测试。

## Phase 0 · 基线与连通性测试

2026-12-11，Windows Editor 2022.3.62f3c1，URP 14.0.12，High Fidelity，Linear，D3D11，RTX 4060 Laptop。未进入 Play Mode。本文记录实际返回值摘要与复验方法，不依赖额外日志副本。[完整环境与工具表](VFX_AUDIT.md)

## 实测记录

| 编号 | 操作 | 观察结果与判定 |
|---|---|---|
| P0-01 | 读取 .agent、规则、清单、锁、工程设置、场景 YAML，检查 Git 并枚举资产 | Git 两次查询均无仓库。已用文件哈希代替本轮差异审计。无可用提交基线 |
| P0-02 | 读取 custom-tools、instances，锁定唯一 EffectTest 会话，交叉检查 project/info、editor/state 和 manage_scene.get_active | 路径与版本相符。idle、ready_for_tools=true，未播放，只有一个普通场景，DiagonalSlashComparison、2 个根、isDirty=false、buildIndex=-1 |
| P0-03 | read_console，action=get，types 为 error、warning，page_size=50，不清空 | 开工、预览后、同步 Shader 检查后及收尾查询均为 0 条，无本次新增 Console 错误或警告。只代表当时缓存可见内容 |
| P0-04 | manage_asset.search 在 Assets 按 Shader 查找，manage_shader.read、manage_material.get_material_info、manage_prefabs.get_info、get_sha | 找到 PreviewFloor.shader 和 Slash Ribbon.shadergraph。Flame.mat 引用 EffectTest/Slash Ribbon，Flame Slash 为普通 Prefab，根含 SlashEffect。SlashEffect.cs 为 15103 字节，MCP 与本地 SHA-256 均为 9A87CB4260723123EE4895208054873059947C589BC45518E49D6610C7F80265 |
| P0-05 | execute_code 内存编译，读取 EditorApplication、EditorUtility、CompilationPipeline 与 MonoScript.GetClass | CodeDom 探针编译执行成功。isCompiling=false、scriptCompilationFailed=false，SlashComparison、SlashEffect、Readme、ReadmeEditor 四个脚本类型均解析成功。Player 程序集查询中项目预定义程序集为 Assembly-CSharp，未见 Assembly-CSharp-Editor。没有强制全工程重编或构建 |
| P0-06 | EditorSceneManager.NewPreviewScene，创建临时 HideAndDontSave Mesh，finally 销毁并 ClosePreviewScene | IsPreviewScene=true，3 顶点、3 索引，persistent=false。销毁后引用判空，previewSceneCount 1 → 1，活动场景相同，dirty=false。保留原本存在的预览 |
| P0-07 | PreviewRenderUtility + URP，内存 PNG 回读并实际观察 | 192×128 黑底，中心可见带网格的蓝灰三角形，未见粉色错误材质。Cleanup 后预览计数 1 → 1，Mesh、Texture2D 均已销毁，原场景未变脏。未写入截图文件 |
| P0-08 | unity_reflect 和 unity_docs 核实 ShaderUtil，再执行 GetShaderMessages、ShaderHasError、CompilePass 与 IsPassCompiled | 见下表。两个项目 Shader 均 supported=true，无编译错误，旧 HLSL 警告单列。编译检查后五个材质均 dirty=false |
| P0-09 | 读取 mcpforunity://tests，核对 run_tests / get_test_job 参数 | totalCount=2，只有两个名为 EffectTest 的 EditMode 和 PlayMode 根条目。没有发现具体项目用例，未提交测试任务，不能计为两个测试通过 |
| P0-10 | 逐路径比对 SHA-256，再次核对活动场景和编译状态 | 原 864 个文件无改写或缺失。新增范围为根 AGENTS.md 和 Documentation/UniversalVFXStudio 下文档。原场景 isDirty=false，未切换或保存 |

### Shader 结果如何解读

在当前编辑器中对下列材质逐一遍历 `0 ≤ pass < material.passCount`，调用 `ShaderUtil.CompilePass(material, pass, true)`，随后检查 `IsPassCompiled`。统计为材质与 Pass 组合，多个材质复用同一 Graph，不代表 21 个独立变体。

| 材质 | 已编译 / 检查 | Shader 消息 |
|---|---|---|
| Preview Floor | 1 / 1 | 0 |
| Flame、Lightning、Platinum、Water | 分别 5 / 5 | 同一 Slash Ribbon，检查前 1 条，检查后 2 条警告 |
| 合计 | 21 / 21 | 0 个 Shader 错误 |

两条均定位到 `Assets/DiagonalSlash/Shaders/SlashSurface.hlsl:198`。初始为 Universal Forward / _SCREEN_SPACE_OCCLUSION 下 Light、Opacity 可能未初始化。同步检查还暴露 GBuffer / 无关键字下 Light 同类警告。运行前后 Shader 源文件哈希相同，第二条是本次编译检查发现的旧代码诊断，并非新增源码。GBuffer 的检查不代表当前相机改用了延迟渲染。

### 无落盘预览复验

1. 先记录 activeScene、isDirty、previewSceneCount 和 RenderTexture.active。仅在 Editor 就绪且非播放时运行。用 execute_code 或本地 Editor 测试创建 PreviewRenderUtility，不切换用户场景。
2. 临时三角形顶点依次为 (-2,0,-1.6)、(0,0,1.8)、(2,0,-1.6)，索引 0、1、2。只读使用 Assets/DiagonalSlash/Materials/Preview Floor.mat，单位矩阵。正交相机位于 (0,5,0)，旋转 (90°,0°,0°)，size 2.25，近远面 0.1 / 20，纯黑清屏。
3. BeginStaticPreview 传 192×128 矩形，DrawMesh 后调用 Render(true,false) 允许 SRP，EndStaticPreview 返回纹理，在内存编码并查看。finally 恢复 RT、销毁自建纹理和网格、Cleanup。对照起始计数和原场景。该探针只证明隔离渲染与读回可行，不承担成品视觉验收。

### 文件边界复验

开工前内存清单含 Assets 85、LocalPackages 744、Packages 2、ProjectSettings 26 及根目录原文件 7，共 864，含 .meta。不含 Library、Temp、Logs、UserSettings 或本次文档。以每项的相对路径和哈希直接比较。下列 PowerShell 可在同一 Windows 工程复核汇总指纹，不写临时文件。后续正常开发会改变指纹，不能用旧值判定当时的改动归属。

```powershell
$items = Get-ChildItem -LiteralPath Assets,LocalPackages,ProjectSettings,Packages -Recurse -File -Force
$items += Get-ChildItem -File -Force | Where-Object Name -ne 'AGENTS.md'
$rows = $items | Sort-Object FullName | ForEach-Object {
    '{0} {1}' -f (Get-FileHash -LiteralPath $_.FullName -Algorithm SHA256).Hash,$_.FullName.Substring($PWD.Path.Length+1)
}
$sha = [System.Security.Cryptography.SHA256]::Create()
try {
    $data = [Text.Encoding]::UTF8.GetBytes(($rows -join "`n"))
    [BitConverter]::ToString($sha.ComputeHash($data)).Replace('-','')
} finally {
    $sha.Dispose()
}
```

本次值为 `6E1D192F0C727987AAAA311E4D010742986B486936515CB8FFBF6C07390103C4`。两个场景的 SHA-256 分别为 DiagonalSlashComparison `68754F6773CE09EB8D60A07C39D0CC5FB1F8D7F62068FB62BF2663446E87A4FA`、SampleScene `93FF4BD5410520F04DF9F14709AD4E8D5136A12A22D1361ADF66E075C1947C92`。

## 后续验证入口（本轮未执行）

- **C#**　改脚本后调用 refresh_unity，scope=scripts、compile=request、wait_for_ready=true。重连后确认实例、editor/state 的编译及重载标记、scriptCompilationFailed 和 read_console。若没有新编译完成证据，不能仅凭 idle 判定改动已生效。
- **测试**　按 [路线](VFX_ROADMAP.md) 建立测试后先查 tests，再分别用 run_tests 的 mode=EditMode / PlayMode 和对应 assembly_names 过滤，用 get_test_job(job_id) 轮询到终态并取失败详情。零例、超时或仅得到 job_id 都不能算通过。备选为同一 Editor 的 Test Runner。
- **画面**　在专用样板用 manage_editor.play / pause / stop、手动 Seek 和 manage_camera.screenshot，核对相机、背景、时间与截图输出位置。工作台优先用独立 Preview Scene。最终图像必须肉眼检查。当前未验证这些 MCP 写操作、真实时间连续预览、构建、跨平台、性能、正式镜头或任何完整 Studio 功能。
