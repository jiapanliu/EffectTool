using System;
using System.IO;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UniversalVFXStudio.Samples;
using Object=UnityEngine.Object;

namespace UniversalVFXStudio.Editor
{
    // Runs with the project's own editor and a graphics device, never -nographics.
    public static class LibraryVerification
    {
        const string Evidence="Documentation/UniversalVFXStudio/Phase2/";
        public static void Run()
        {
            if(!Application.isBatchMode || EditorApplication.isPlaying)throw new InvalidOperationException("Batch verification only");
            if(!File.Exists(GalleryBuilder.ScenePath))GalleryBuilder.CreateScene();
            EditorSceneManager.OpenScene(GalleryBuilder.ScenePath,OpenSceneMode.Single);
            Verify();
        }

        public static string Verify()
        {
            if(!Application.isPlaying)
            {
                var preview=UnityEngine.SceneManagement.SceneManager.GetSceneByPath(GalleryBuilder.ScenePath);
                bool opened=!preview.isLoaded;
                if(opened)preview=EditorSceneManager.OpenScene(GalleryBuilder.ScenePath,OpenSceneMode.Additive);
                else if(preview.isDirty)throw new InvalidOperationException("Showcase has unsaved edits");
                try
                {
                    foreach(var go in preview.GetRootGameObjects())
                        if(go.TryGetComponent<LibraryGallery>(out var gallery))
                        {
                            var original=gallery.view.scene;
                            float zoom=gallery.view.orthographicSize;
                            try
                            {
                                gallery.view.scene=preview;
                                return VerifyGallery(gallery);
                            }
                            finally{gallery.view.scene=original;gallery.view.orthographicSize=zoom;}
                        }
                    throw new InvalidOperationException("Missing gallery in preview");
                }
                finally {if(opened)EditorSceneManager.CloseScene(preview,true);}
            }
            var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            if(scene.path!=GalleryBuilder.ScenePath || UnityEngine.SceneManagement.SceneManager.sceneCount!=1 ||
                (!Application.isPlaying && scene.isDirty))
                throw new InvalidOperationException("Open the saved standalone LibraryShowcase");
            return VerifyGallery(Object.FindObjectOfType<LibraryGallery>());
        }

        static string VerifyGallery(LibraryGallery gallery)
        {
            int baseline;
            var report=new System.Text.StringBuilder();
            if(!gallery || gallery.pages.Length!=6)throw new InvalidOperationException("Missing gallery");
            Directory.CreateDirectory(Evidence);
            Debug.Log("UVFX device "+SystemInfo.graphicsDeviceType+" "+SystemInfo.graphicsDeviceName+" "+Application.unityVersion);
            foreach(var id in AssetDatabase.FindAssets("t:Material",new[]{VFXCommands.Root.TrimEnd('/')}))
            {
                var mat=AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(id));
                if(!mat.shader || !mat.shader.isSupported)throw new InvalidOperationException(mat.name);
                ShaderUtil.CompilePass(mat,0,true);
                var messages=ShaderUtil.GetShaderMessages(mat.shader);
                report.AppendLine(mat.name+" compiled="+ShaderUtil.IsPassCompiled(mat,0)+" diagnostics="+messages.Length);
                if(!ShaderUtil.IsPassCompiled(mat,0))throw new InvalidOperationException(mat.name);
                foreach(var msg in messages)Debug.Log("UVFX "+msg.message);
                if(ShaderUtil.ShaderHasError(mat.shader))throw new InvalidOperationException(mat.name);
            }
            gallery.Release();
            baseline=VFXGeometry.CachedCount;
            var cam=gallery.view;
            int page=gallery.page;
            var bg=cam.backgroundColor;
            var original=cam.targetTexture;
            var power=gallery.power;
            gallery.power=1;
            var stage=GameObject.CreatePrimitive(PrimitiveType.Quad);
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(stage,gallery.gameObject.scene);
            stage.hideFlags=HideFlags.HideAndDontSave;
            stage.transform.position=Vector3.forward*4;
            stage.transform.localScale=Vector3.one*32;
            stage.GetComponent<Renderer>().sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>(VFXCommands.Root+"Samples/Stage.mat");
            stage.SetActive(false);
            const int w=1080,h=648;
            var rt=RenderTexture.GetTemporary(w,h,24,RenderTextureFormat.ARGB32);
            var old=RenderTexture.active;
            var tex=new Texture2D(w,h,TextureFormat.RGB24,false);
            try
            {
                cam.targetTexture=rt;cam.aspect=w/(float)h;
                int total=0;
                for(int i=0;i<gallery.pages.Length;i++)
                {
                    foreach(var p in gallery.pages[i].effects)
                    {
                        if(!p||p.Error()!=null)throw new InvalidDataException(p?p.name+" "+p.Error():"Missing profile");
                        total++;
                    }
                    gallery.Show(i);
                    gallery.Step(i==3?32:48);
                    cam.backgroundColor=new Color(.045f,.072f,.12f);
                    Capture(cam,tex,rt,"Gallery"+(i+1));
                    var pixels=tex.GetPixels32();
                    var background=pixels[0];
                    int min=int.MaxValue;
                    for(int j=0;j<gallery.LiveCount;j++)
                    {
                        var center=cam.WorldToScreenPoint(gallery.CellPosition(j));
                        int visible=0;
                        for(int y=(int)center.y-60;y<(int)center.y+60;y++)
                        for(int x=(int)center.x-96;x<(int)center.x+96;x++)
                        {
                            var pixel=pixels[y*w+x];
                            if(Math.Abs(pixel.r-background.r)+Math.Abs(pixel.g-background.g)+Math.Abs(pixel.b-background.b)>10)visible++;
                        }
                        if(visible<5)throw new InvalidDataException("Blank cell "+gallery.pages[i].effects[j].name);
                        min=Math.Min(min,visible);
                    }
                    cam.backgroundColor=new Color(.72f,.78f,.86f);
                    Capture(cam,tex,rt,"Light"+(i+1));
                    stage.SetActive(true);
                    Capture(cam,tex,rt,"Stage"+(i+1));
                    stage.SetActive(false);
                    var timer=new System.Diagnostics.Stopwatch();
                    gallery.Step(3);
                    long bytes=GC.GetAllocatedBytesForCurrentThread();
                    timer.Start();gallery.Step(60);timer.Stop();
                    bytes=GC.GetAllocatedBytesForCurrentThread()-bytes;
                    report.AppendLine("UVFX page "+(i+1)+" minPixels="+min+" items="+gallery.LiveCount+" step60_ms="+timer.Elapsed.TotalMilliseconds.ToString("F3")+" managed_B="+bytes);
                    gallery.Release();
                    if(VFXGeometry.CachedCount!=baseline)throw new InvalidOperationException("Outstanding mesh leases");
                }
                report.AppendLine("UVFX audit complete profiles="+total+" cache="+VFXGeometry.CachedCount);
                Debug.Log(report.ToString());
                return report.ToString();
            }
            finally
            {
                gallery.Release();cam.targetTexture=original;cam.ResetAspect();cam.backgroundColor=bg;RenderTexture.active=old;
                Object.DestroyImmediate(stage);
                gallery.power=power;
                if(Application.isPlaying)gallery.Show(page);
                Object.DestroyImmediate(tex);RenderTexture.ReleaseTemporary(rt);
            }
        }
        static void Capture(Camera cam,Texture2D tex,RenderTexture rt,string name)
        {
            cam.Render();RenderTexture.active=rt;tex.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);tex.Apply();
            File.WriteAllBytes(Evidence+name+".png",tex.EncodeToPNG());
        }
    }
}
