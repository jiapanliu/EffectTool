# Universal VFX Studio

安装到 Assets/UniversalVFXStudio，保留 .meta 和子目录。基准 Unity 2022.3.62f3c1，URP 14.0.12。
打开 Tools > Universal VFX Studio，选择“环境检查”。水面交界需要深度纹理和及时复制的深度，扭曲需要不透明纹理。请按相机检查，插件不会修改工程设置。

- Runtime、Shaders 与 Content 提供运行支持。Editor 为工作台。工作台引用 Samples 的展示工具，完整安装请保留 Samples。
- 自动化需要 com.unity.nuget.newtonsoft-json 3.x。MCP 入口另需 com.coplaydev.unity-mcp 10.3.0 或兼容版本。
- Tests 为 Unity Test Framework 测试，验证版本 1.1.33。请在隔离工程跑全量测试。
- “导出完整插件”包含目录内已保存的自制内容、示例和测试，排除未被引用的空白 Profile。先检查分发权限。项目外部的 Packages 由目标工程自行安装。
- “导出 UnityPackage”仅导出当前特效及运行依赖。升级时请留意同路径同 GUID 的本地改动。
