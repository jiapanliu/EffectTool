using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UniversalVFXStudio.Samples;
using static UniversalVFXStudio.Editor.ProfessionalPresets;
using Object = UnityEngine.Object;

namespace UniversalVFXStudio.Editor
{
    public static partial class ProfessionalReview
    {
        public const string StressScene=VFXCommands.Root+"Samples/ConcurrencyStage.unity";
        public static string CreateStressScene()=>Isolated(scene=>{
            if(File.Exists(StressScene))throw new IOException(StressScene);
            var go=new GameObject("Concurrency");
            SceneManager.MoveGameObjectToScene(go,scene);
            var stage=go.AddComponent<ConcurrencyStage>();
            stage.view=AdvancedStage.CameraFor(scene);
            stage.view.orthographicSize=20;
            stage.view.enabled=true;
            stage.view.tag="MainCamera";
            var light=new GameObject("Sun");
            SceneManager.MoveGameObjectToScene(light,scene);
            light.AddComponent<Light>().type=LightType.Directional;
            light.transform.rotation=Quaternion.Euler(37,-27,0);
            stage.prefabs=new VFXPlayer[6];
            for(int i=0;i<6;i++)
                stage.prefabs[i]=AssetDatabase.LoadAssetAtPath<GameObject>(VFXCommands.Root+"Generated/"+Names[i]+".prefab").GetComponent<VFXPlayer>();
            if(!EditorSceneManager.SaveScene(scene,StressScene))throw new IOException(StressScene);
            return StressScene;
        });

        public static string BuildStress()
        {
            if(EditorUserBuildSettings.activeBuildTarget!=BuildTarget.StandaloneWindows64 || Application.isPlaying)
                throw new InvalidOperationException("Requires Win64 edit mode");
            var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{
                scenes=new[]{StressScene},locationPathName="UVFX7Player/Test.exe",
                target=BuildTarget.StandaloneWindows64,options=BuildOptions.Development
            });
            if(report==null)return "No build report. Check Editor.log";
            return report.summary.result+" errors="+report.summary.totalErrors+" warnings="+report.summary.totalWarnings;
        }

        // Rows in each sheet are effects. Columns are lead-in, dark, light, contours and follow-through.
        public static string Compare(string label,VFXQuality quality=VFXQuality.High)=>Isolated(scene=>{
            const string dir="Documentation/UniversalVFXStudio/Phase7/";
            if(!System.Text.RegularExpressions.Regex.IsMatch(label,@"^[A-Za-z0-9_-]+$"))throw new ArgumentException();
            Directory.CreateDirectory(dir);
            var stage=Set(scene,Array.ConvertAll(Names,Source));
            stage.quality=quality;
            var camera=stage.view;
            camera.enabled=false;camera.scene=scene;
            camera.GetUniversalAdditionalCameraData().renderPostProcessing=false;
            const int w=352,h=198;
            var sheet=new Texture2D(w*5,h*6,TextureFormat.RGB24,false);
            int[] peak={58,96,69,105,104,48};
            int[] tail={83,142,103,152,154,103};
            var log=new System.Text.StringBuilder("effect,column,tick,particles,children,phase\n");
            try
            {
                for(int i=0;i<6;i++)
                    for(int col=0;col<5;col++)
                    {
                        stage.Select(i);
                        stage.Background(col==2?1:col==3?2:0);
                        int ticks=col==0?peak[i]/2:col==4?tail[i]:peak[i];
                        for(int j=0;j<ticks;j++)
                        {
                            if(i==1 && (j==65 || j==84))
                                stage.Hit(stage.rig.position+new Vector3(j==65?-.48f:.48f,.22f,-1).normalized*1.2f);
                            if(i==1 && j==110)stage.Hit(stage.rig.position,true);
                            if(i==0 && j==58)stage.Hit(stage.tip.position);
                            if(i==2 && j==69)stage.Hit(stage.rig.position+Vector3.right*3.45f);
                            if(i>=3 && j==(i==5?80:120))stage.Fx.StopGracefully();
                            stage.Step(1f/120);
                        }
                        var tex=AdvancedStage.Render(camera,w,h);
                        try{sheet.SetPixels32(col*w,(5-i)*h,w,h,tex.GetPixels32());}
                        finally{Object.DestroyImmediate(tex);}
                        log.AppendLine($"{Names[i]},{col},{ticks},{stage.Fx.ParticleCount},{stage.Fx.ChildCount},{stage.Fx.Phase}");
                    }
                sheet.Apply();
                File.WriteAllBytes(dir+label+".png",sheet.EncodeToPNG());
                File.WriteAllText(dir+label+".csv",log.ToString());
                return dir+label;
            }
            finally{stage.host.Stop();Object.DestroyImmediate(sheet);}
        });
    }
}
