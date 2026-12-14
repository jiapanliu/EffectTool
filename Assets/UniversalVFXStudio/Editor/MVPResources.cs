using System.IO;
using UnityEngine;
using UnityEditor;
using static UniversalVFXStudio.Editor.VFXCommands;

namespace UniversalVFXStudio.Editor
{
    public static class MVPResources
    {
        public const string Content=Root+"Content/";
        public static Texture2D Map(string name)=>AssetDatabase.LoadAssetAtPath<Texture2D>(Content+name+".png");
        public static Material Material(string name)=>AssetDatabase.LoadAssetAtPath<Material>(Content+name+".mat");

        static float Periodic(float x,float y,int nx,int ny)
        {
            float X=x*nx,Y=y*ny;
            float a=Mathf.SmoothStep(0,1,x), b=Mathf.SmoothStep(0,1,y);
            return Mathf.Lerp(Mathf.Lerp(Mathf.PerlinNoise(X,Y),Mathf.PerlinNoise(X-nx,Y),a),
                Mathf.Lerp(Mathf.PerlinNoise(X,Y-ny),Mathf.PerlinNoise(X-nx,Y-ny),a),b);
        }

        static void Map(string name,bool repeat,System.Func<float,float,float> fn)
        {
            string path=Content+name+".png";
            if(File.Exists(path)) return;
            const int n=256;
            var tex=new Texture2D(n,n,TextureFormat.RGB24,false,true);
            try
            {
                var colors=new Color32[n*n];
                for(int y=0;y<n;y++)
                for(int x=0;x<n;x++)
                {
                    byte b=(byte)Mathf.RoundToInt(255*Mathf.Clamp01(fn((x+.5f)/n,(y+.5f)/n)));
                    colors[y*n+x]=new Color32(b,b,b,255);
                }
                tex.SetPixels32(colors); tex.Apply();
                File.WriteAllBytes(path,tex.EncodeToPNG());
            }
            finally { Object.DestroyImmediate(tex); }
            AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
            var importer=(TextureImporter)AssetImporter.GetAtPath(path);
            importer.sRGBTexture=false; importer.mipmapEnabled=true; importer.isReadable=false;
            importer.wrapMode=repeat?TextureWrapMode.Repeat:TextureWrapMode.Clamp;
            importer.filterMode=FilterMode.Bilinear;
            importer.textureCompression=TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
        }
        public static void Create()
        {
            Folder(Content+"Alpha.mat");
            var shader=Shader.Find("UniversalVFXStudio/VFX_Unlit");
            if(!shader || ShaderUtil.ShaderHasError(shader)) throw new System.InvalidOperationException("Shader 未就绪");
            Map("Noise",true,(u,v)=>.05f+.7f*Periodic(u,v,6,5)+.25f*Periodic(u,v,17,12));
            Map("Flow",true,(u,v)=>.11f+.62f*Periodic(u,v,3,15)+.27f*Periodic(u,v,8,47));
            Map("Feather",false,(u,v)=>Mathf.SmoothStep(0,1,v)*Mathf.Clamp01((1-v)*28)*Mathf.Clamp01(Mathf.Sin(Mathf.PI*u)*9));
            Map("Spark",false,(u,v)=>Mathf.Pow(Mathf.Clamp01(1-new Vector2(2*u-1,2*v-1).magnitude),1.4f));
            Map("Gradient",false,(u,v)=>Mathf.SmoothStep(0,1,v));
            foreach(string name in new[]{"Alpha","Additive","Surface"})
            {
                if(File.Exists(Content+name+".mat")) continue;
                var mat=new Material(shader){name=name};
                mat.SetFloat("_DstBlend",name=="Additive"?1:10);
                mat.SetFloat("_Cull",name=="Surface"?2:0);
                AssetDatabase.CreateAsset(mat,Content+name+".mat");
            }
        }
    }
}
