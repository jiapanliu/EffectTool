using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UniversalVFXStudio.Samples;

namespace UniversalVFXStudio.Editor
{
    public static class AdvancedVerification
    {
        public static string Capture()
        {
            const string dir="Documentation/UniversalVFXStudio/Phase4/";
            if(SceneManager.GetSceneByPath(AdvancedPresets.Path).isLoaded||Application.isPlaying)
                throw new InvalidOperationException("Close the sample before isolated verification");
            Directory.CreateDirectory(dir);
            int cache=VFXGeometry.CachedCount;
            var scene=EditorSceneManager.OpenScene(AdvancedPresets.Path,OpenSceneMode.Additive);
            try
            {
                var stage=Array.Find(scene.GetRootGameObjects(),g=>g.GetComponent<StageInputs>()).GetComponent<StageInputs>();
                var c=stage.view;c.scene=scene;c.enabled=false;stage.Pose(.7f);
                var ctx=new VFXContext[stage.players.Length];
                void Shot(string name)
                {
                    var tex=AdvancedStage.Render(c,1088,612);
                    try{File.WriteAllBytes(dir+name+".png",tex.EncodeToPNG());}
                    finally{UnityEngine.Object.DestroyImmediate(tex);}
                }
                try
                {
                    for(int i=0;i<stage.players.Length;i++)
                    {
                        var p=stage.players[i];
                        ctx[i]=new VFXContext{clock=VFXClock.Manual,camera=c,startpoint=p.startpoint,endpoint=p.endpoint};
                        p.Play(ctx[i]).Advance(.7f);
                    }
                    var fx=stage.players[0].Handle;
                    stage.Impact(new Vector3(-.42f,.22f,-.86f));
                    fx.Advance(.15f);stage.Impact(new Vector3(.48f,-.28f,-.83f));fx.Advance(.1f);
                    Shot("Stage");
                    foreach(var item in ctx)item.allowDistortion=false;
                    Shot("Low");
                    foreach(var item in ctx)item.allowDistortion=true;
                    AdvancedStage.Inputs(c,false);Shot("Fallback");AdvancedStage.Inputs(c,true);
                    c.orthographic=false;c.fieldOfView=44;Shot("Perspective");c.orthographic=true;
                    stage.backdrop.SetActive(false);Shot("Dark");
                    c.backgroundColor=new Color(.78f,.84f,.92f);Shot("Light");
                    stage.backdrop.SetActive(true);stage.Impact(Vector3.back,true);fx.Advance(.18f);Shot("Break");
                }
                finally{foreach(var p in stage.players)p.Stop();}
                if(VFXGeometry.CachedCount!=cache)throw new InvalidOperationException("Mesh lease leak");
                return dir;
            }
            finally{EditorSceneManager.CloseScene(scene,true);}
        }
    }
}
