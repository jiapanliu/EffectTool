using System;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using static UniversalVFXStudio.Editor.VFXCommands;

namespace UniversalVFXStudio.Editor
{
    public static class AdvancedStage
    {
        public static Camera CameraFor(Scene scene)
        {
            var go=new GameObject("Stage Camera");
            SceneManager.MoveGameObjectToScene(go,scene);
            var c=go.AddComponent<Camera>();c.enabled=false;
            c.scene=scene;
            c.orthographic=true;c.orthographicSize=1.65f;c.nearClipPlane=.1f;c.farClipPlane=32;
            c.transform.position=Vector3.back*8;c.clearFlags=CameraClearFlags.SolidColor;
            c.backgroundColor=new Color(.035f,.05f,.1f);
            Inputs(c,true);
            return c;
        }
        public static void Inputs(Camera c,bool enabled)
        {
            var data=c.GetUniversalAdditionalCameraData();
            data.requiresColorTexture=enabled;data.requiresDepthTexture=enabled;
            data.renderPostProcessing=false;
        }
        public static GameObject Backdrop(Scene scene)
        {
            var go=GameObject.CreatePrimitive(PrimitiveType.Quad);
            SceneManager.MoveGameObjectToScene(go,scene);
            go.name="Opaque grid";go.transform.position=Vector3.forward*3;go.transform.localScale=Vector3.one*32;
            go.GetComponent<Renderer>().sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>(Root+"Samples/Stage.mat");
            UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());
            return go;
        }
        public static Texture2D Render(Camera c,int width,int height)
        {
            var active=RenderTexture.active;var target=c.targetTexture;
            var rt=RenderTexture.GetTemporary(width,height,24,RenderTextureFormat.ARGB32);
            try
            {
                c.targetTexture=rt;c.Render();RenderTexture.active=rt;
                var tex=new Texture2D(width,height,TextureFormat.RGB24,false);
                tex.ReadPixels(new Rect(0,0,width,height),0,0);tex.Apply();return tex;
            }
            finally{c.targetTexture=target;RenderTexture.active=active;RenderTexture.ReleaseTemporary(rt);}
        }
    }
}
