# Phase 5 · 六套特效视觉复盘

[完整播放](Playback.mp4) · [分层对照](Layers.png) · [制作教程](../VFX_EFFECT_GUIDE.md) · [运行接口](../VFX_API_REFERENCE.md) · [测试记录](../VFX_TEST_REPORT.md)

**结论**　六套均完成可编辑源、运行宿主和多轮实拍。功能回归通过。以下评价针对项目内的 2.5D 样板相机，保留人工审美复核。表内「需改」都是可在对应图片中复查的问题。

## 如何看图

每张九宫格从左到右、从上到下阅读。第一行是过程，第二行固定在同一个时刻，依次为深底、浅底、复杂背景加后处理。第三行对照交互、其他视角或尾段。除中排右侧外均关闭后处理。每格 480×270，正交半高 2.55，镜头位置 (0.15, 2.96, −6.65)，旋转 (10.477°, 358.708°, 0°)，种子 1729，单位为 1/120 秒。下表中间列的六个数字依次对应第一行和第三行。第二行时间由单独一列给出。

| 证据 | 过程与对照 tick | 中排 tick | 交互和观察 |
|---|---|---:|---|
| [Slash](Slash.png) | 33、47、54／62、68、83 | 58 | 先空挥，左下图在 58 tick 向刀尖发 OnHit，62 tick 才拍。68 和 83 为空挥的衰减与残留 |
| [Shield](Shield.png) | 16、56、80／124、143、143 | 96 | 65、84 tick 接受两处 OnHit。110 tick 后下排前两格破碎，末格正常关闭 |
| [EnergyWave](EnergyWave.png) | 15、42、93／65、75、129 | 69 | 下排依次转向 Y 32°、Z 24°，69 tick 命中后再推进 6 tick，空放至尾段 |
| [Fire](Fire.png) | 20、239、240／139、165、198 | 105 | 图集 239 → 240 跨首尾，第三行在 120 tick 熄火 |
| [Water](Water.png) | 24、84、147／104、104、173 | 104 | 第三行关折射、换点列、120 tick 关闭后再推进 53 tick |
| [Lightning](Lightning.png) | 5、24、76／87、96、106 | 48 | 动态双端点，第三行在 80 tick 请求结束 |

[分层实拍](Layers.png)从上到下依次为挥砍、护罩、光波、火焰、水流、雷电、琥珀变体。左列仅主体，中列为挥砍与光波的锋线组，其他行为主体以外的辅助层，右列为完整合成。护罩标尺和地面保留。对照使用 Renderer.forceRenderingOff，只影响当次渲染，路径模拟保持运行。

## 逐项判断

| 样板 | 主体轮廓 | 视觉重心 | 亮度对比 | 层次 |
|---|---|---|---|---|
| Slash | 通过，58 双端收尖 | 通过，外白内蓝 | 需改，浅底尖端偏细 | 通过，分层图能分出刃、气流和内残影 |
| Shield | 通过，56 球壳落地截面清晰 | 通过，96 两个圈可分 | 需改，浅底左圈与底色接近 | 通过，头身和脚部可见，游光在壳外 |
| EnergyWave | 通过，正侧均为开口弯月 | 通过，69 前缘亮于后波 | 需改，亮底尾迹偏弱 | 通过，光核、后波和反向粒子不重合 |
| Fire | 通过，239 有侧舌和脱离的火梢 | 通过，105 下部火芯最亮 | 通过，调低黄色后仍见橙色外缘 | 需改，烟层对暗底贡献较小，近景烟质感不足 |
| Water | 通过，84 两次弯曲处体块连贯 | 通过，落点白沫与中段分开 | 需改，浅底水身过淡 | 需改，雾状出口还可增加不规则飞沫 |
| Lightning | 通过，48 主干连贯有粗细变化 | 通过，端点尺寸小于主脉跨度 | 需改，浅底侧枝容易消失 | 通过，白芯、紫晕和末端分叉分离 |

| 样板 | 运动方向 | 时序 | 消散 | 2.5D 镜头可读性 |
|---|---|---|---|---|
| Slash | 通过，33 → 54 从左上扫向右下 | 通过，动画开窗后才发射，命中独立 | 通过，68 前段侵蚀，83 剩碎屑 | 通过，复杂底能沿外刃读出方向 |
| Shield | 通过，局部圈从触点向外扩张 | 通过，80 单圈、96 双圈，开启与破碎可分 | 通过，143 破碎仍有碎晶，正常关闭无碎晶 | 通过，未遮住参照体轮廓 |
| EnergyWave | 通过，15 → 93 横向推进，粒子向后 | 通过，峰值与命中分开 | 通过，129 剩局部边缘和尾尘 | 通过，斜向图仍能辨认前后 |
| Fire | 通过，余烬向上，火梢摆动 | 通过，239 → 240 未见跳切 | 通过，165 剩小火舌，198 只余星点 | 通过，关闭 Bloom 可见火核与轮廓 |
| Water | 通过，点列正向移动水纹，落点在末端 | 通过，起流、持续、收流可分 | 通过，173 断流后残留少量滴雾 | 需改，复杂底等高线和暗水纹竞争 |
| Lightning | 通过，5 只亮起始段，24 全长连接 | 通过，24 与 76 脉冲强弱不同 | 通过，87 → 106 从源端退向终点 | 需改，低分辨率时最细的支线有断续 |

## 迭代记录

- 5.1 首拍的双点历史出现笔直切面。用 Wake 软化末端，缩小碎屑、调低轨迹透明度、加宽白金刃。独立 HitImpact 只在外部事件到达时生成。
- 5.2 首拍触点偏白，改为偏绿并加宽接地，扩大轨道光点。破碎与关闭使用相同收尾区，只有破碎额外激活碎晶。
- 5.3 首拍火星穿出前缘。后移发射点，数量从 38 调到 26，调整前缘与尾迹。将舞台初始偏移移出通用飞行曲线，切换速度不会改变出生点。
- 5.4 首拍 Billboard 把余烬方向覆盖为横向。保留网格朝向，粒子独立上升。降低火焰增益和绿蓝分量，收敛过白火芯。
- 5.5 首拍高频丝纹过密，改为独立涡纹、边岸遮罩和断续泡沫。重力改为世界向下，降低喷射粒子量。第三行换线时首尾的水雾同步移动。
- 5.6 首拍核心太细、端点过大。加宽包络、减少分叉、缩小星芒。第二拍发现分支早于主干点亮，改用连接位置作为分支起始 U，延迟落点火花。

## 通用性与制作成本

数量来自 Unity 重读源配置。模块数包含输出和行为的重复实例。材质、图名按直接输出去重。材质内部渐变和法线另见[资源表](../VFX_RESOURCE_LIBRARY.md)。依赖数为 AssetDatabase.GetDependencies(prefab, true) 的返回项，含宿主自身，不能相加估算包体。

| 源与宿主 | 层 / 模块 / 依赖 | 复用的注册类型 | 材质 | 主图或遮罩 | 此处验证的增量 |
|---|---|---|---|---|---|
| [Slash](../../../Assets/UniversalVFXStudio/Presets/Professional/Slash_Professional.asset) · [Prefab](../../../Assets/UniversalVFXStudio/Generated/Slash_Professional.prefab) | 9 / 23 / 19 | Trail、Mesh、Burst、Envelope、Motion、Events | Trail、Alpha、Jet、Additive | Wake、Silk、Edge、Spark | 角度、宽度、展开与退去 |
| [Shield](../../../Assets/UniversalVFXStudio/Presets/Professional/Shield_Professional.asset) · [Prefab](../../../Assets/UniversalVFXStudio/Generated/Shield_Professional.prefab) | 3 / 11 / 13 | Mesh、Burst、Envelope、Motion、Ripple、Events | Jade、Additive | Hexagon、Spark | 连续轨道粒子、触点强度、预溶解 |
| [EnergyWave](../../../Assets/UniversalVFXStudio/Presets/Professional/EnergyWave_Professional.asset) · [Prefab](../../../Assets/UniversalVFXStudio/Generated/EnergyWave_Professional.prefab) | 6 / 19 / 18 | Trail、Mesh、Burst、Envelope、Motion、Events | Trail、Jet、Additive | Soft、Silk、Edge、Spark | 自身截面与演示位移 |
| [Fire](../../../Assets/UniversalVFXStudio/Presets/Professional/Fire_Professional.asset) · [Prefab](../../../Assets/UniversalVFXStudio/Generated/Fire_Professional.prefab) | 4 / 13 / 15 | Mesh、Burst、Envelope、Motion、Flipbook | Alpha、Additive、Cinder | Soft、Erosion、Plume64、Spark | 跨轮时钟、整体尺度与高度 |
| [Water](../../../Assets/UniversalVFXStudio/Presets/Professional/Water_Professional.asset) · [Prefab](../../../Assets/UniversalVFXStudio/Generated/Water_Professional.prefab) | 5 / 15 / 18 | Mesh、Burst、Envelope、Motion | Brook、Additive、Alpha | Banks、Eddy、Spark、Soft、Erosion | 路径取点、移动泡沫 |
| [Lightning](../../../Assets/UniversalVFXStudio/Presets/Professional/Lightning_Professional.asset) · [Prefab](../../../Assets/UniversalVFXStudio/Generated/Lightning_Professional.prefab) | 4 / 13 / 11 | Mesh、Burst、Envelope、Motion、Lightning | Ion、Alpha、Additive | Erosion、Impact、Spark | 噪声、密度、频率、失效隐藏 |

合计 31 层、94 个模块实例，覆盖原 9 种注册类型。复用 4 个 Shader 家族，保留既有材质入口。Jet、Edge、Silk 共有两套弧带使用。水花和电光共享端点跟随。火、盾、水、雷和光波共享连续粒子。原库的 Sparks、Fragments、Embers、Smoke、Splash、Drops、Mist 通过模块克隆取配置，保留资产引用。没有专用主窗口或新增 Shader 家族。

[Shield_Amber](../../../Assets/UniversalVFXStudio/Presets/Professional/Shield_Amber.asset) 保持 3 层、11 个模块、13 个依赖，只改全局颜色乘数和命中增益。源和层 ID 独立。共享 Jade 的命中颜色仍偏绿，若需暖色触点需要另设材质。两套单次特效共享 [HitImpact](../../../Assets/UniversalVFXStudio/Presets/Professional/HitImpact.asset) 的 3 层 5 模块。效率瓶颈是同一组前缘的多个层要同步编辑曲线，另一个是路径依赖按层序解析。当前用共用制作函数、分组和前置校验限制重复，没有引入新节点系统。未采集制作工时，无法量化提效比例。
