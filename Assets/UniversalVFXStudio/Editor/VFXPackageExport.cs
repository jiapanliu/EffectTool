using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using static UniversalVFXStudio.Editor.VFXCommands;

namespace UniversalVFXStudio.Editor
{
    // Unity 2022 calls SaveAssets inside synchronous ExportPackage. The manifest is
    // already on disk, so never commit unrelated Inspector edits during that call.
    internal sealed class VFXPackageSaveGuard : AssetModificationProcessor
    {
        static bool exporting;

        static string[] OnWillSaveAssets(string[] paths) => exporting ? Array.Empty<string>() : paths;

        internal static void Write(string[] paths, string staging)
        {
            if (exporting) throw new InvalidOperationException("正在导出 UnityPackage");
            exporting = true;
            try { AssetDatabase.ExportPackage(paths, staging, ExportPackageOptions.Default); }
            finally { exporting = false; }
        }
    }

    public static class VFXPackageExport
    {
        const string Runtime = Root + "Runtime/";
        const string Shaders = Root + "Shaders/";
        // ShaderLab CustomEditor resolves by type name, outside the serialized asset graph.
        const string Inspector = Root + "Editor/VFXShaderGUI.cs";

        public static string[] Export(VFXProfile profile, string destination, bool replaceExisting = false)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling ||
                EditorApplication.isUpdating || EditorUtility.scriptCompilationFailed)
                throw new InvalidOperationException("请在编译成功后的编辑模式下导出");
            if (!profile) throw new ArgumentNullException(nameof(profile));
            string output = CheckDestination(destination, replaceExisting);
            string source = AssetDatabase.GetAssetPath(profile);
            CheckPath(source, ".asset");
            string error = DependencyError(profile);
            if (error != null) throw new InvalidOperationException(error);
            if (EditorUtility.IsDirty(profile)) throw new InvalidOperationException("请先保存当前配置");

            var files = Collect(source);
            string prefab = PrefabPath(profile, source);
            bool create = !File.Exists(prefab);
            if (create && File.Exists(prefab + ".meta"))
                throw new IOException("Prefab 路径已有 .meta，请先用「导出 Prefab」选择其他路径");
            string staging = Path.Combine(Path.GetDirectoryName(output), $".uvfx-{Guid.NewGuid():N}.unitypackage");
            GameObject generated = null;
            try
            {
                generated = VFXExport.GeneratePrefab(profile, prefab);
                if (EditorUtility.IsDirty(generated) || EditorUtility.IsDirty(generated.GetComponent<VFXPlayer>()))
                    throw new InvalidOperationException("请先保存 Prefab " + prefab);
                files.Add(prefab);
                var paths = files.ToArray();
                // Only the resolved files. IncludeDependencies can pull in unrelated project scripts.
                VFXPackageSaveGuard.Write(paths, staging);
                if (!File.Exists(staging) || new FileInfo(staging).Length == 0)
                    throw new IOException("Unity 未生成有效的资源包，请查看 Console");
                if (replaceExisting && File.Exists(output)) File.Replace(staging, output, null);
                else File.Move(staging, output);
                return paths;
            }
            catch
            {
                if (create && generated && AssetDatabase.LoadMainAssetAtPath(prefab) == generated)
                    AssetDatabase.DeleteAsset(prefab);
                throw;
            }
            finally
            {
                if (File.Exists(staging)) File.Delete(staging);
            }
        }

        internal static string CheckDestination(string path, bool replace)
        {
            if (string.IsNullOrWhiteSpace(path) || !path.EndsWith(".unitypackage", StringComparison.OrdinalIgnoreCase))
                throw new ArgumentException("请选择 .unitypackage 文件");
            string output = Path.GetFullPath(path);
            if (!Directory.Exists(Path.GetDirectoryName(output)) || Directory.Exists(output))
                throw new IOException("请选择有效的导出目录");
            if (!replace && File.Exists(output)) throw new IOException("文件已存在 " + output);
            return output;
        }

        static string PrefabPath(VFXProfile profile, string source)
        {
            string preferred = Root + "Generated/" + Path.GetFileNameWithoutExtension(source) + ".prefab";
            // A previous manual export may use a different name or a subdirectory.
            string match = null;
            foreach (var guid in AssetDatabase.FindAssets("t:Prefab", new[] { Root.TrimEnd('/') }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (!prefab || !prefab.TryGetComponent<VFXPlayer>(out var player) ||
                    player.profile != profile || player.generatedFrom != profile.profileId) continue;
                if (path == preferred) return path;
                if (match == null || string.CompareOrdinal(path, match) < 0) match = path;
            }
            return match ?? preferred;
        }

        static SortedSet<string> Collect(string source)
        {
            var files = new SortedSet<string>(StringComparer.Ordinal) { source, Inspector,
                Runtime + "UniversalVFXStudio.Runtime.asmdef" };
            // Unity does not follow C# type references, SerializeReference types or HLSL includes.
            foreach (string id in AssetDatabase.FindAssets("", new[] { Runtime.TrimEnd('/'), Shaders.TrimEnd('/') }))
            {
                string path = AssetDatabase.GUIDToAssetPath(id);
                if (AssetDatabase.IsValidFolder(path)) continue;
                string extension = Path.GetExtension(path).ToLowerInvariant();
                if (path.StartsWith(Runtime, StringComparison.Ordinal) ? extension == ".cs" :
                    extension == ".shader" || extension == ".hlsl" || extension == ".cginc")
                    files.Add(path);
            }
            foreach (string path in AssetDatabase.GetDependencies(source, true))
            {
                if (path.StartsWith("Packages/", StringComparison.Ordinal))
                {
                    if (path.StartsWith("Packages/com.unity.render-pipelines.universal/") ||
                        path.StartsWith("Packages/com.unity.render-pipelines.core/")) continue;
                    throw new InvalidOperationException("引用了额外的 Package 资源，请先改用 Assets 下的资源 " + path);
                }
                if (!path.StartsWith("Assets/", StringComparison.Ordinal))
                    throw new InvalidOperationException("无法打包依赖 " + path);
                if (path.StartsWith(Root + "Tests/") || path.StartsWith(Root + "Editor/") ||
                    path.EndsWith(".unity", StringComparison.OrdinalIgnoreCase) ||
                    (path.EndsWith(".cs", StringComparison.OrdinalIgnoreCase) && !path.StartsWith(Runtime)))
                    throw new InvalidOperationException("依赖包含场景、编辑器或外部脚本，请检查 " + path);
                files.Add(path);
            }

            foreach (var path in files)
            {
                if (!File.Exists(path)) throw new FileNotFoundException("找不到导出资源 " + path);
                var asset = AssetDatabase.LoadMainAssetAtPath(path);
                if (asset && EditorUtility.IsDirty(asset))
                    throw new InvalidOperationException("请先保存引用资源 " + path);
                if (asset is Material material && (!material.shader || ShaderUtil.ShaderHasError(material.shader)))
                    throw new InvalidOperationException("材质 Shader 丢失或编译失败 " + path);
            }
            return files;
        }
    }
}
