# Universal VFX Studio · URP Shader

## Phase 7 · 品质开关和检查范围

ScreenInputs 按相机写入 _UVFXInputs.xy。High 按相机实际可用输入和 allowDistortion 决定折射，Medium 禁用折射，Low 还关闭场景深度读取。Surface 的涟漪、基础颜色、边光、浪尖保持可用。低档不再有基于深度的交界和软粒子，可能出现穿插。相机本身若已请求纹理，禁用采样并不会消除 URP 的复制开销。

五个正式 Shader 各一 Pass，未新增 multi_compile 或 shader_feature。七个模块内 Shader 含样板共九个默认 Pass 在 DX11 核对。22 份 Material 均未启用 Instancing，当前 URP 开启 SRP Batcher。MPB 依然用于独立时间、颜色、命中与纹理覆盖，不能用该全局开关推断每次提交均合批。动态 Mesh、透明顺序与独立参数限制合并，未强开实例化。SetPass 不代表管线 Pass 数。未采逐像素过绘和全变体表，见[数据](Phase7/Performance.md)。

## Phase 6 · 自动化复用

未新增 Shader、关键字或渲染设置。三套演示沿用原 Jet、Jade、Ion 与配套材质。CreateMaterial 从模块内模板建立新材质，可传 _MainTex 纹理引用。AssignMaterial、AssignTexture 和 SetModule 仍受原输出及材质属性校验。自动预览使用工作台隔离相机，不含 Bloom。[三背景实测](Phase6/Review.md)

## Phase 5 · 复用 Unlit、Trail、Surface、Flipbook

- VFX_Unlit 新增 _Reveal 和 _Retreat。默认 1 / 0，沿 U 裁出进入和离开的前沿，V 控制截面收尖。Jet 的流场扰动、方向与侵蚀阈值组合，Ion 复用 _Core 并令分支从连接点开始曝光。
- VFX_Surface 新增 _Crest，默认 0。使用 _Foam 的移动 R 通道和横向截面边缘形成断续白沫，可与原深度交界叠加。Brook 使用 RippleNormal、VectorFlow、Lagoon、Whitecaps 和 _Wave。Jade 单独设置命中色、交界和边缘光。
- Cinder 使用 VFX_Flipbook，Plume64 密度经 Incandescence 映射成颜色并混帧。_LocalTime 通过连续时钟驱动。Trail 沿用寿命 UV 和原有混合。无新增 Shader、关键字、Renderer Feature 或全局输入要求。

## Phase 4 · URP 14 Forward

| 入口 | 参数与行为 |
|---|---|
| VFX_Distortion | Queue Transparent−20，Alpha 混合，关闭深度写入。_MainTex.rg 为方向，_Mask.r 为覆盖，_NormalMap 可叠加细节。_Mode 为 Flow / Heat / Shock / Surface。_Front、_Width 以 UV 控制环形前沿，_Pixels 为渲染像素，_Edge 混入颜色。无场景色、零偏移或关闭高成本路径时保留着色轮廓 |
| VFX_Surface | _RimGain 乘边光，_NormalStrength、_Flow、_UVSpeed、_Wave 控制法线、流动与局部 Y 位移，_Pixels 非零可选折射。_Intersection 是接触宽度，_Foam 为 R 遮罩，_ContactColor 为交界光。_HitColor 调局部波纹。使用风格化 Unlit，无 PBR 光源依赖 |
| Surface / Unlit / Flipbook | _DepthFade 用正值启用按相机距离差的软交界，适用于原生粒子。无深度时不衰减也不发交界光。透明物本身不写相机深度 |
| VFX_Unlit | _Core 非零时按 UV.y 绘制亮芯和外缘，在屏幕导数下调整细线覆盖。样板使用 Alpha，以保留浅背景可读性 |
| VFX_Flipbook | 左上角起算，_Sheet 为列、行、fps、起始帧，_FrameMode 为循环、末帧保持、往返。_FrameBlend 混合相邻索引，_FrameOffset 可走 ShaderFloat。半纹素内缩限制跨格采样 |

Includes/Screen.hlsl 用 SV_POSITION、GetNormalizedScreenSpaceUV、_ScaledScreenParams 和 URP SampleSceneColor，偏移限制在屏幕边界。透视按 LinearEyeDepth，正交按设备深度差与远近裁剪范围计算，区分 reversed Z。Opaque Texture 是不透明与天空盒阶段的结果，无法折射随后绘制的透明物。多个扭曲面可能覆盖前一透明层，需按队列和排序检查。_Wave 的最大绝对 Y 位移扩入静态和动态 Bounds，外部顶点位移仍需 padding。

_UVFXInputs、_Hits、_Energy、_RippleShape 为实例保留值。局部弦距与 radius + speed × age 的差形成环带，能量按 strength × intensity × (1 − age / duration)^decay 衰减。四个命中按先入先出替换。

## Phase 3 · 工作台动画

未新增 Shader。MotionKind.Emission 使用曲线 × amount 调制输出 RGB 增益，实际发光外观取决于材质和镜头。ShaderFloat 写 Float / Range，ShaderVector 写 vector × amount × curve(u)，例如 _Direction。禁止与输出保留字段、颜色属性或其他写入者冲突。Tint 通过渐变相乘，Alpha 与 Dissolve 仍用 Envelope。外部 Shader 仅支持其已实现的对应属性，使用全局 _Time 的外部效果无法保证倒拖一致。


## Phase 2 · URP 家族

四个 Shader 使用 Shaders/Includes/Family.hlsl 和 VFXSurface.hlsl。家族以编译期宏选择，材质选项用数值控制，不额外排列关键字。ShaderGUI 混合选择同步三个内部属性。

| 入口 | 特有能力 | 参考材质 |
|---|---|---|
| VFX_Unlit | 基础透明、UV、遮罩、溶解与颜色 | Warp、Erode |
| VFX_Trail | UV1.x 剩余寿命的 _Tail 次幂叠乘顶点透明度 | Trail |
| VFX_Surface | _NormalMap 切线空间法线、_NormalStrength、Fresnel 和 Flow | Barrier |
| VFX_Flipbook | _Sheet 为列、行、帧率、起始帧，左上起行序循环，_FrameBlend 混合下一帧 | Pulse |

| 属性 | 行为 |
|---|---|
| _MainTex、_Channel | 主纹理及 R/G/B/A 标量通道，用于亮度、密度和重映射 |
| _Rotate、_Polar、_Flow、_FlowStrength、_UVSpeed | 中心旋转角度、极坐标混合、RG 方向流场及强度、每秒 UV 位移。主图支持 Tiling / Offset |
| _Mask、_Mask2、_AlphaRange | 两张 R 遮罩相乘，密度按 XY 上下限重映射 |
| _Noise、_NoiseMix、_Direction、_Edge | 噪声混入溶解场，XY 为方向斜率，边缘增亮 |
| _Remap、_RampMix | 主通道查一维颜色渐变并乘入 HDR 颜色和顶点色 |
| _Wave | XYZ 为局部 Y 位移幅度、X 空间频率、角速度。额外自定义位移需显式设 padding |
| _Tint、_LocalTime、_Alpha、_Dissolve、_Fresnel | 实例或层写入，运行时不修改共享材质 |

Alpha 使用 SrcAlpha / OneMinusSrcAlpha，适合烟雾。Additive 使用 SrcAlpha / One，适合自发光，浅底对比下降。Premultiply 在片元阶段预乘一次，使用 One / OneMinusSrcAlpha，适合柔边。默认 Transparent、ZWrite Off、ZTest LEqual，材质 Inspector 可改 Render Queue、_Cull、_ZWrite、_ZTest。透明深度写入可能遮挡后续层。外部 Shader Graph 需使用实际 Reference 名称，示例 External 为 URP Lit 的 _BaseColor。

## Phase 1 历史记录

Shaders/VFX_Unlit.shader 使用 UniversalPipeline、SRPDefaultUnlit、Transparent、ZTest LEqual、ZWrite Off。Includes/VFXSurface.hlsl 提供边缘光与溶解。无自定义关键字。不要求屏幕颜色、深度纹理或 Bloom。

- _MainTex.r 为流动标量，_Mask.r 为固定遮罩。_UVSpeed.xy 乘 _LocalTime 秒。_Tint 为 HDR 色，_Alpha 控制透明度，_Dissolve 以主纹理阈值裁减，_Fresnel 为边缘指数，零关闭。
- _DstBlend 设 10 为普通透明、1 为加法，源均为 SrcAlpha。_Cull 默认 0，Surface 使用 2。混合与剔除由共享材质选择，实例数值由每 Renderer 的 MPB 写入。
- Samples/Stage.shader 单独绘制正交测试网格与定位环。透明物不写深度，护罩光环没有精确背面遮挡。尚无软粒子、折射、全平台变体或 GPU 性能验证。
