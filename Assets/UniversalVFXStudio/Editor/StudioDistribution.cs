using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using static UniversalVFXStudio.Editor.VFXCommands;

namespace UniversalVFXStudio.Editor
{
    public static class StudioDistribution
    {
        static string DepthReport(UniversalRenderPipelineAsset urp)
        {
            if (!urp) return "";
            var settings = new SerializedObject(urp);
            var renderers = settings.FindProperty("m_RendererDataList");
            int index = settings.FindProperty("m_DefaultRendererIndex")?.intValue ?? -1;
            if (renderers != null && index >= 0 && index < renderers.arraySize &&
                renderers.GetArrayElementAtIndex(index).objectReferenceValue is UniversalRendererData data)
                return $"默认 Renderer {data.name}，深度复制 {data.copyDepthMode}\n" +
                    (data.copyDepthMode == CopyDepthMode.AfterTransparents
                        ? "水面交界泡沫需要更早的深度，请检查 After Opaques。\n" : "");
            return "请检查目标相机的 Renderer 和深度纹理。\n";
        }

        public static string EnvironmentReport()
        {
            var packages = UnityEditor.PackageManager.PackageInfo.GetAllRegisteredPackages();
            string Version(string id) => packages.FirstOrDefault(p => p.name == id)?.version ?? "未安装";
            var urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            bool mcp = AppDomain.CurrentDomain.GetAssemblies().Any(a => a.GetName().Name == "UniversalVFXStudio.MCP.Editor");
            return $"Unity {Application.unityVersion}（基准 2022.3.62f3c1）\n" +
                $"URP {Version("com.unity.render-pipelines.universal")}（基准 14.0.12）\n" +
                (urp ? $"当前管线 {urp.name}，不透明纹理 {(urp.supportsCameraOpaqueTexture ? "开启" : "关闭，扭曲需相机提供")}\n" : "当前质量档未使用 URP，请检查 Graphics 和 Quality。\n") +
                DepthReport(urp) +
                $"Newtonsoft JSON {Version("com.unity.nuget.newtonsoft-json")}（自动化需 3.x）\n" +
                $"Test Framework {Version("com.unity.test-framework")}（测试）\n" +
                $"Unity MCP {Version("com.coplaydev.unity-mcp")}，接口{(mcp ? "已加载" : "未加载，手动编辑可用")}\n" +
                (File.Exists(ProfessionalPresets.Clip) && File.Exists(ProfessionalPresets.Art+"StageLighting.asset")
                    ? "专业示例资源就绪" : "请检查安装目录 Assets/UniversalVFXStudio 和专业示例资源");
        }

        [InitializeOnLoadMethod]
        static void CheckPipeline()
        {
            EditorApplication.delayCall += () =>
            {
                if (!(GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset))
                    Debug.LogWarning("Universal VFX Studio 需要 URP。请在工作台查看环境检查。");
            };
        }

        internal static void ShowEnvironment() =>
            EditorUtility.DisplayDialog("Universal VFX Studio", EnvironmentReport(), "关闭");

        internal static void ExportDialog()
        {
            var dest = EditorUtility.SaveFilePanel("导出完整插件（含目录内自制资源、示例和测试）",
                Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "UniversalVFXStudio", "unitypackage");
            if (string.IsNullOrEmpty(dest)) return;
            int count = Export(dest, true).Length;
            EditorUtility.DisplayDialog("完整插件已导出", $"{count} 项资源，已排除无引用的空白草稿。\n{dest}\n目标工程需 URP，自动化另需 Newtonsoft JSON。", "确定");
        }

        public static string[] Manifest()
        {
            var paths = AssetDatabase.GetAllAssetPaths().Where(p => p.StartsWith(Root, StringComparison.Ordinal)
                && !AssetDatabase.IsValidFolder(p)).OrderBy(p => p, StringComparer.Ordinal).ToArray();
            if (paths.Length == 0 || !paths.Contains(ProfessionalPresets.Clip) ||
                !paths.Contains(ProfessionalPresets.Art+"StageLighting.asset"))
                throw new IOException("插件不完整，请检查 " + Root);
            var drafts = paths.Where(p => p.EndsWith(".asset") &&
                AssetDatabase.LoadAssetAtPath<VFXProfile>(p) is VFXProfile profile && profile.layers.Count == 0).ToArray();
            paths = paths.Except(drafts).ToArray();
            foreach (var dep in AssetDatabase.GetDependencies(paths, true))
            {
                if (drafts.Contains(dep)) throw new IOException("存在被引用的空白草稿，请先补全 " + dep);
                if (dep.StartsWith("Assets/", StringComparison.Ordinal) && !dep.StartsWith(Root, StringComparison.Ordinal))
                    throw new IOException("插件引用目录外资源，请先处理 " + dep);
            }
            for (int i = 0; i < UnityEngine.SceneManagement.SceneManager.sceneCount; i++)
            {
                var scene = UnityEngine.SceneManagement.SceneManager.GetSceneAt(i);
                if (scene.isDirty && paths.Contains(scene.path)) throw new IOException("请先保存 " + scene.path);
            }
            foreach (var path in paths)
                if (!path.EndsWith(".unity") && (path.EndsWith(".prefab") || AssetDatabase.IsNativeAsset(AssetDatabase.LoadMainAssetAtPath(path)))
                    && AssetDatabase.LoadAllAssetsAtPath(path).Any(o => o && EditorUtility.IsDirty(o)))
                    throw new IOException("请先保存 " + path);
            return paths;
        }

        public static string[] Export(string destination, bool replaceExisting = false)
        {
            var output = VFXPackageExport.CheckDestination(destination, replaceExisting);
            var files = Manifest();
            string staging = Path.Combine(Path.GetDirectoryName(output), $".uvfx-{Guid.NewGuid():N}.unitypackage");
            try
            {
                VFXPackageSaveGuard.Write(files, staging);
                if (!File.Exists(staging) || new FileInfo(staging).Length == 0)
                    throw new IOException("Unity 未生成有效的资源包，请查看 Console");
                if (replaceExisting && File.Exists(output)) File.Replace(staging, output, null);
                else File.Move(staging, output);
                return files;
            }
            finally { if (File.Exists(staging)) File.Delete(staging); }
        }
    }
}



