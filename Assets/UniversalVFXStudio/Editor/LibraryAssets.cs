using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using static UniversalVFXStudio.Editor.VFXCommands;

namespace UniversalVFXStudio.Editor
{
    public static class LibraryAssets
    {
        public const string Dir=Root+"Content/Library/";
        public const string Presets=Root+"Presets/Library/";
        public static readonly string[] PresetNames={"Sparks","Streaks","Embers","Smoke","Fragments","Drops","Splash","Mist"};
        public static T Get<T>(string name) where T:UnityEngine.Object=>AssetDatabase.LoadAssetAtPath<T>(Dir+name);
        public static Material Mat(string name)=>Get<Material>(name+".mat");
        public static Texture2D Tex(string name)=>Get<Texture2D>(name+".png");
        public static VFXProfile Profile(string name)=>AssetDatabase.LoadAssetAtPath<VFXProfile>(Presets+name+".asset");
        static float Band(float v,float width)=>Mathf.Exp(-v*v/(width*width));
        public static Color Pixel(string name,float u,float v)
        {
            float x=u*2-1,y=v*2-1,d=Mathf.Sqrt(x*x+y*y),a=Mathf.Atan2(y,x),tau=Mathf.PI*2;
            float wave=Mathf.Sin(tau*(2*u+v)+.4f*Mathf.Sin(tau*v));
            float swirl=Mathf.Cos(tau*(u-2*v)+.5f*Mathf.Sin(tau*u));
            float n=0;
            switch(name)
            {
                case "VectorFlow":return new Color(.5f+.45f*wave,.5f+.45f*swirl,.5f);
                case "RippleNormal":return new Color(.5f+.24f*wave,.5f+.24f*swirl,1);
                case "EmberRamp":return Color.Lerp(Color.Lerp(new Color(.08f,.01f,.16f),new Color(1,.15f,.01f),Mathf.Min(1,u*2)),new Color(1,.95f,.5f),Mathf.Max(0,u*2-1));
                case "Erosion":n=.5f+.2f*wave+.16f*swirl+.09f*Mathf.Sin(tau*(9*u+3*v)+wave*2)+.05f*Mathf.Cos(tau*(11*v-6*u)+swirl*3);break;
                case "Streak":n=Band(y,.12f)*Mathf.Pow(Mathf.Sin(Mathf.PI*u),.65f)*(.3f+.7f*u);break;
                case "Ring":n=Band(d-.77f,.032f)+.27f*Band(d-.72f,.13f);break;
                case "Impact":n=Band(d,.27f)+Mathf.Pow(Mathf.Abs(Mathf.Cos(a*6)),12)*Band(d,.59f)+.3f*Band(d-.59f,.045f);break;
                case "Soft":n=Mathf.Pow(Mathf.Clamp01(1-d*d),3);break;
                case "Hexagon":
                    Vector2 q=new Vector2(u*8,v*4*1.7320508f);
                    float Hex(Vector2 pt)
                    {
                        float h=Mathf.Abs(Mathf.Repeat(pt.x+.5f,1)-.5f);
                        float k=Mathf.Abs(Mathf.Repeat(pt.y+.8660254f,1.7320508f)-.8660254f);
                        return Mathf.Max(h,.5f*h+.8660254f*k);
                    }
                    n=.12f+.88f*Band(Mathf.Min(Hex(q),Hex(q+new Vector2(.5f,.8660254f)))-.49f,.039f);
                    break;
                case "PulseSheet":
                    int frame=(3-(int)(v*4))*4+(int)(u*4);
                    float progress=frame/16f;
                    float r=new Vector2(Mathf.Repeat(u*4,1)*2-1,Mathf.Repeat(v*4,1)*2-1).magnitude;
                    n=Band(r-(.1f+.78f*progress),.12f-.08f*progress)*(1-progress)+Band(r,.26f)*(1-progress);
                    break;
            }
            return new Color(n,n,n);
        }
        static void Texture(string name,bool repeat)
        {
            string path=Dir+name+".png";
            if(File.Exists(path))return;
            int n=name=="PulseSheet"?512:256;
            var tex=new Texture2D(n,n,TextureFormat.RGB24,false,true);
            try
            {
                var data=new Color32[n*n];
                for(int j=0;j<n;j++)for(int i=0;i<n;i++)data[j*n+i]=Pixel(name,(i+.5f)/n,(j+.5f)/n);
                tex.SetPixels32(data);tex.Apply();
                File.WriteAllBytes(path,tex.EncodeToPNG());
            }
            finally{UnityEngine.Object.DestroyImmediate(tex);}
            AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
            var imp=(TextureImporter)AssetImporter.GetAtPath(path);
            if(name=="RippleNormal")imp.textureType=TextureImporterType.NormalMap;
            imp.sRGBTexture=false;imp.mipmapEnabled=name!="PulseSheet";imp.isReadable=false;
            imp.wrapMode=repeat?TextureWrapMode.Repeat:TextureWrapMode.Clamp;
            imp.textureCompression=TextureImporterCompression.Uncompressed;imp.filterMode=FilterMode.Bilinear;
            imp.SaveAndReimport();
        }
        static void Make(string name,string family,int blend,Action<Material> edit)
        {
            if(File.Exists(Dir+name+".mat"))return;
            var shader=Shader.Find("UniversalVFXStudio/VFX_"+family);
            if(!shader||ShaderUtil.ShaderHasError(shader))throw new InvalidOperationException(family);
            var m=new Material(shader){name=name};
            VFXShaderGUI.Blend(m,blend);edit(m);
            AssetDatabase.CreateAsset(m,Dir+name+".mat");
        }
        public static void Create()
        {
            Folder(Dir+"Shard.asset");Folder(Presets+"Sparks.asset");
            foreach(string name in new[]{"VectorFlow","RippleNormal","Erosion","Hexagon"})Texture(name,true);
            foreach(string name in new[]{"EmberRamp","Streak","Ring","Impact","Soft","PulseSheet"})Texture(name,false);
            if(!File.Exists(Dir+"Shard.asset"))
            {
                var shard=new Mesh{name="Shard"};
                shard.vertices=new[]{new Vector3(-.32f,0,0),new Vector3(0,.85f,0),new Vector3(.44f,0,0),new Vector3(.1f,-.5f,0),new Vector3(0,0,-.4f)};
                shard.uv=new[]{Vector2.zero,Vector2.up,Vector2.one,Vector2.right,Vector2.one*.5f};
                shard.triangles=new[]{0,1,4,1,2,4,2,3,4,3,0,4};shard.RecalculateNormals();shard.RecalculateBounds();
                AssetDatabase.CreateAsset(shard,Dir+"Shard.asset");
            }
            Make("Trail","Trail",1,m=>m.SetFloat("_Tail",.7f));
            Make("Pulse","Flipbook",1,m=>{m.SetTexture("_MainTex",Tex("PulseSheet"));m.SetVector("_Sheet",new Vector4(4,4,16,0));m.SetFloat("_FrameBlend",1);});
            Make("Barrier","Surface",2,m=>{
                m.SetTexture("_NormalMap",Tex("RippleNormal"));m.SetFloat("_NormalStrength",.45f);m.SetFloat("_Cull",2);
                m.SetTexture("_Flow",Tex("VectorFlow"));m.SetFloat("_FlowStrength",.03f);});
            Make("Warp","Unlit",0,m=>{
                m.SetVector("_Wave",new Vector4(.16f,6,4,0));m.SetFloat("_Rotate",28);m.SetTextureScale("_MainTex",new Vector2(2,1));
                m.SetTexture("_Flow",Tex("VectorFlow"));m.SetFloat("_FlowStrength",.12f);m.SetFloat("_Channel",1);});
            Make("Erode","Unlit",2,m=>{
                m.SetTexture("_Noise",Tex("Erosion"));m.SetFloat("_NoiseMix",.65f);m.SetVector("_Direction",new Vector4(.8f,0,0,0));
                m.SetTexture("_Mask2",Tex("Soft"));m.SetFloat("_Edge",2);m.SetFloat("_Polar",1);
                m.SetTexture("_Remap",Tex("EmberRamp"));m.SetFloat("_RampMix",1);m.SetVector("_AlphaRange",new Vector4(.06f,.74f,0,0));});
            for(int i=0;i<PresetNames.Length;i++)
            {
                string name=PresetNames[i];
                if(Profile(name))continue;
                var p=CreateEffect(Presets+name+".asset");p.duration=1.2f;p.mode=PlayModeKind.Loop;
                var l=AddLayer(p,name,ModuleRegistry.Burst);
                var b=(ParticleOutput)l.Output;
                bool mist=i==3||i==7,water=i>=5;
                b.count=new[]{22,10,28,9,12,14,24,12}[i];b.speed=new[]{2.2f,2.5f,.85f,.6f,1.4f,1.7f,2f,.75f}[i];
                b.lifetime=mist?1.15f:1;b.spread=new[]{40,10,33,25,180,11,65,85}[i];
                b.span=mist?.55f:.28f;b.particleSize=new[]{.12f,.24f,.14f,.94f,.17f,.19f,.13f,.75f}[i];
                b.tint=water?new Color(.12f,.62f,1,mist?.22f:.95f):mist?new Color(.56f,.47f,.48f,.4f):new Color(1,.46f,.1f);
                b.material=MVPResources.Material(mist?"Alpha":"Additive");b.gain=mist?1:2.3f;
                b.renderMode=i==4?ParticleSystemRenderMode.Mesh:mist||i==2?ParticleSystemRenderMode.Billboard:ParticleSystemRenderMode.Stretch;
                if(i==4)b.particleMesh=Get<Mesh>("Shard.asset");
                b.mask=i==4?null:i==1?Tex("Streak"):mist?Tex("Soft"):MVPResources.Map("Spark");
                if(mist){b.main=Tex("Erosion");b.pan=new Vector2(.15f,.16f);}
                b.customData=i==2;b.simulationSpace=i==5?ParticleSystemSimulationSpace.World:ParticleSystemSimulationSpace.Local;
                l.rotation=new Vector3(0,0,i==5?-90:90);
                EditorUtility.SetDirty(p);Save(p);
            }
        }
    }
}
