# Phase 7 · 2026-12-12 验收记录

## 检查点

- Phase 1～6 原版回归。EditMode 47/47（26e7d851e4dd4a34992ffc15e3229d89），PlayMode 6/6（1e5dcbe766734f429c093c0929881a69）。逐项覆盖以测试报告为准。
- 7.1 新建 Samples/ConcurrencyStage，未加入 Build Settings。首次构建路径位于 Library 被引擎拒绝，移到独立 UVFX7Player 后成功。首轮后台自动相机的渲染计数全零，废弃。改为显式相机 RT，构建 0 错 0 警告。正式[原始记录](Baseline.csv)及[优化前实拍](Before.png)。
- 7.2 依据原始数据优先处理光波多层弧面、命中子效果重建和移动闪电。首轮 49/50，普通组件在 EditMode 禁用未触发 OnDisable。拆为 EditMode 显式 Dispose、PlayMode 实际禁用和带运行中水流卸载场景。修正后 EditMode 50/50（42e44e30477b45cd873d4cf6c9699f11），PlayMode 7/7（a193519c4fc04b55a44439a588f48f37）。

- 7.3 EditMode 53/53（9bad3a15af1e4135ae95dce4947fe0d4）。视野外 0.43 s 后返回，至 0.53 s 与一直在视野内的对照组时间和拖尾顶点相同。支持核心与辅助层独立显示、档位隔离、低档闪电减面与减粒子。测试使用距离隐藏，未覆盖多个分屏相机竞合。
- 7.4 最终 EditMode **55/55**（ecce01bb2126486296a4b50e231279bc），PlayMode **7/7**（042cc79aaef9429596e1f4afd25e0667）。两个作业均 0 跳过。补测错误源、启动期间回调抛异常的释放、复用后与同种子新建火焰的粒子位置和材质一致。Win64 Development 构建成功，0 错误、0 警告。进程 High / Medium / Low 逐次退出码 0，均记录 leases=0。目标构建中本模块只有 Runtime 与 Samples DLL。没有测其他场景的完整游戏包、IL2CPP 或跨平台裁剪。
- 7.5 六套各 5 格，四组共 120 格。见下文。7.6 [接入与新模块](Integration.md)、[性能表](Performance.md)、[后续路线](../VFX_ROADMAP.md)。

## 前六阶段复核

| 阶段 | 当前检查与边界 |
|---|---|
| 1 | ProfileTests、PlaybackTests 与 PlayerTests 覆盖创建、保存、重开、生成物保护、参数隔离、重播和释放。MVP 仍可运行 |
| 2 | Geometry、Library、PhaseTwoIntegration 等测试复查静态租约、动态路径、拖尾、运动绑定和样板库。未重新逐格评审旧展示页 |
| 3 | StudioTests 复核同一个窗口、时间、编辑、撤销、预览、关窗及 Prefab。多轮脚本编译与域重载后测试可运行，未人为中断正在编辑的用户操作 |
| 4 | Event、PathSheet、Screen 和 Advanced 系列复核重复事件、停止、子效果、失效端点与屏幕输入。保留非 Base 相机降级 |
| 5 | ProfessionalPlaybackTests 验证八套源与生成物、动画双点、命中、独立播放与释放。Player 直接引用六主样板并运行启动检查。视觉证据来自 Editor 内的样板 Game 相机 |
| 6 | 自动化批量、失败保护、JSON 往返及 v0 输入迁移、脏编辑保护、三套已生成 Prefab 回归。80 份源 DependencyError 无错误。MCP 实调新模块 Schema 和 Lightning 48 tick 的 High / Low，根粒子 18 / 7。未引入资产自动迁移器 |

## 视觉复核

[优化前](Before.png) · [High](High.png) · [Medium](Medium.png) · [Low](Low.png)  
[原始时序](Before.csv) · [High 时序](High.csv) · [Medium 时序](Medium.csv) · [Low 时序](Low.csv)

在非播放且 ProfessionalStage 未打开时，用 Editor API 调用 `UniversalVFXStudio.Editor.ProfessionalReview.Compare("ReviewHigh", UniversalVFXStudio.VFXQuality.High)`。第二个参数和输出名分别换档，选未使用的输出名。按 ProfessionalStage 的构图在额外隔离场景中创建 Camera，保持原活动场景。正交 size 2.55，位置 (0.15,2.96,-6.65)，旋转 (10.477,358.708,0)，每格 352×198，种子 1729，120 Hz，关闭后处理和 MSAA。深色 (0.04,0.064,0.12)，浅色 (0.84,0.83,0.78)，复杂底为等高线。没有已指定的正式游戏相机。

行顺序见下表。列为前段、深底主时刻、浅底同刻、复杂底同刻、深底后段。Before 与 High PNG 的 SHA-256 同为 `4CE69935D643D9DB180034FD4D637F2906A85431935652878AF42A7212F4DF8C`，两个时序 CSV 也逐字节相同。只证明这些采样点一致。Medium / Low 对比观察如下，粒子为三档主时刻根实例实测。

| 样板 | 前 / 主 / 后 tick | H / M / L 粒子 | 剪影、明度、层次、时序、运动与可读性 |
|---|---|---|---|
| Slash | 29 / 58 / 83 | 25 / 17 / 10 | 从细线展开蓝弧，白色锋线和尾部方向保留。58 后命中，83 时主体已退且仍有一个子项。浅底白边偏弱，命中残环较暗 |
| Shield | 48 / 96 / 142 | 24 / 17 / 10 | 球壳覆盖人形，65、84 两次命中形成双环，110 破碎，后段壳体缺口可见。中低档少了折射，暗底蜂格更突出，浅底左环偏淡 |
| EnergyWave | 34 / 69 / 103 | 26 / 18 / 10 | 橙红弧面向右推进，前缘和后波分离。69 后命中仍继续前行。低档尾部碎屑少，浅底会丢失部分亮丝 |
| Fire | 52 / 105 / 152 | 39 / 27 / 16 | 黄白焰芯、橙边和底部晕光保持。120 收尾，后段火舌缩小，余烬减少。复杂底可辨，仍缺真实烟雾和高分辨率流体美术复核 |
| Water | 52 / 104 / 154 | 71 / 49 / 29 | 弯曲水带两端位置稳定，120 后退出，低档落点飞沫变少。关闭折射后水带更亮，浅底细边、无深度时的接地需人工确认 |
| Lightning | 24 / 48 / 103 | 18 / 13 / 7 | 两个移动端点始终由主脉连接，80 触发收尾，后段接近消失。降档改变噪声相位与细枝形状，浅底紫线和等高线交叠区域需要实机复看 |

判定以采样时刻和实测生命周期为限。缺少正式镜头、角色遮挡、运动中辨识和长时间观察。不能把离散帧等价推到所有时刻，也没有给出商业品质评定。

## 交付清单

| 要求 | 判定 | 依据与缺口 |
|---|---|---|
| 单一工作台 | 完成 | 沿用 Tools / Universal VFX Studio，增加预览档位 |
| 注册、资源、参数、时间轴、生命周期 | 完成本工程回归 | 新增 QualityDetail 真实链路及原有测试 |
| 六套 Profile、Prefab 和视觉记录 | 部分完成 | 六套可编辑、可运行，有实拍，正式游戏相机视觉签收阻塞 |
| AI 与人工共用数据和入口 | 完成 | 同一命令和序列化模型，MCP 与自动化测试 |
| 脚本和 Shader | 当前环境完成 | DX11 七 Shader 9/9 默认 Pass 无消息，未枚举全部变体 |
| 保存、加载、迁移和构建引用 | 本工程完成 | 80 份依赖通过，JSON v0→v1、旧源 v1、专用 Player。未来资产版本没有迁移承诺 |
| 池、事件和资源释放 | 功能完成，长期稳定性部分完成 | 旧句柄、种子、解绑、场景和网格均已检查。退出原生记账仍需定位 |
| 性能基线和复测 | 可用指标完成 | 四个进程同一测试口径，GPU 和逐像素过绘未获有效读数 |
| 正式预算 | 阻塞 | 未给出正式目标机、帧预算、正常和极限负载 |
| 文档与扩展 | 完成 | [接入与示例](Integration.md)、[性能数据](Performance.md)和各专项文档 |

**最终状态为部分完成，停止在 Phase 7。** 下一项先取得真实游戏相机、场景、设备和预算基准，在目标 Player 上复跑动态雷电的同步峰值并采 GPU 时间线。再按过绘、批次和 CPU 归因决定是否只合并同一渲染帧内的多次顶点提交。

## 收尾复核

没有 Git 仓库。内存 SHA-256 清单由 1422 项变为 1451 项，原路径缺失 0。差异仅在 Assets/UniversalVFXStudio 与 Documentation/UniversalVFXStudio。六套源和生成物、原场景、包锁、ProjectSettings、URP 及 Renderer 配置与开工哈希相同。构建时自动改写的三档 URP 预过滤字段、两份 Burst 配置以及测试期间两份播放配置均在候选字节与原始哈希匹配后恢复。临时 UVFX7Player 构建已清理。未主动清空 Console，末次错误和警告查询 0。LibraryShowcase 非播放、未脏，预览场景数 1。四份性能表各 2448 行，四份画面记录各 30 行，文档相对路径已检查。

[已知问题与退出内存记录](../VFX_KNOWN_ISSUES.md) · [进度](../VFX_PROGRESS.md) · [性能与复现](Performance.md)
