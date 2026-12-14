using System;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;
using Object=UnityEngine.Object;

namespace UniversalVFXStudio.Editor
{
    public static partial class VFXAutomation
    {
        static JObject Generate(JObject r,string op)
        {
            string path=Destination(r,op=="CreateMaterial"?".mat":".asset");
            Object result=null;
            try
            {
                if(op=="GenerateMesh")
                {
                    var config=new MeshOutput();
                    ModuleFields(config,r["fields"] as JObject,op);
                    Require(config.shape!=Shape.Custom,"InvalidShape","procedural geometry only");
                    using var lease=VFXGeometry.Acquire(config);
                    var error=MeshAudit.Error(lease.Mesh);
                    Require(error==null,"InvalidMesh",error);
                    result=Object.Instantiate(lease.Mesh);
                }
                else if(op=="GenerateTexture")
                {
                    string recipe=Str(r,"recipe");
                    Require(new[]{"VectorFlow","RippleNormal","EmberRamp","Erosion","Streak","Ring","Impact","Soft","Hexagon","PulseSheet"}
                        .Contains(recipe),"UnknownRecipe",recipe);
                    int n=r["size"]==null?256:Read<int>(r["size"]);
                    Require(n>=16&&n<=1024&&Mathf.IsPowerOfTwo(n),"Range","size");
                    var t=new Texture2D(n,n,TextureFormat.RGBA32,false,true);
                    result=t;
                    var pixels=new Color[n*n];
                    for(int i=0;i<pixels.Length;i++)pixels[i]=LibraryAssets.Pixel(recipe,(i%n+.5f)/n,(i/n+.5f)/n);
                    t.SetPixels(pixels);t.Apply();
                }
                else
                {
                    var mat=new Material((Material)Resolve(Str(r,"resource"),typeof(Material)));
                    result=mat;
                    if(r["texture"]!=null)
                    {
                        Require(mat.HasProperty("_MainTex"),"UnknownProperty","_MainTex");
                        mat.SetTexture("_MainTex",(Texture2D)Resolve(Str(r,"texture"),typeof(Texture2D)));
                    }
                    Require(mat.shader&&mat.shader.isSupported,"InvalidShader",mat.name);
                }
                return SaveNew(result,path);
            }
            finally{if(result&&!EditorUtility.IsPersistent(result))Object.DestroyImmediate(result);}
        }

        static JObject Export(JObject r)
        {
            var p=Source(r);
            Require(!EditorUtility.IsDirty(p),"DirtyTarget",p.name);
            Validate(p);
            string path=OutputRoot+Slug(r)+".prefab";
            CheckOutput(path);
            Require(File.Exists(path)||!File.Exists(path+".meta"),"AlreadyExists",path);
            var prefab=VFXExport.GeneratePrefab(p,path);
            CheckNewAsset(prefab,path);
            Require(prefab.GetComponent<VFXPlayer>().profile==p,"ExportFailed",path);
            return new JObject {["id"]=Reference(prefab),["path"]=path};
        }

        static JObject Preview(JObject r,bool capture)
        {
            var p=Source(r);Validate(p);
            int tick=Read<int>(r["tick"]);
            int bg=r["background"]==null?0:Read<int>(r["background"]);
            float zoom=r["zoom"]==null?1:Read<float>(r["zoom"]);
            Require(tick>=0&&tick<=7200&&bg>=0&&bg<=2&&Rules.Range(zoom,.05f,10),"Range","preview");
            var tier=r["quality"]==null?VFXQuality.High:Read<VFXQuality>(r["quality"]);
            using var view=new VFXPreview(p,tier){Zoom=zoom,Background=bg};
            if(r["focus"]!=null)view.Focus=Read<Vector3>(r["focus"]);
            if(r["from"]!=null)view.Endpoints(true,Read<Vector3>(r["from"]),Read<Vector3>(r["to"]),true);
            // Seek pauses the sampler and skips event history. Replay the same inputs as a live host.
            view.Play();
            int hit=r["hitTick"]==null?-1:Read<int>(r["hitTick"]);
            Require(r["hitTick"]==null||hit>=0&&hit<=tick,"Range","hitTick");
            for(int frame=0;frame<=tick;frame++)
            {
                if(frame!=0)view.Advance(1f/120);
                if(frame==hit)
                    Require(view.Instance.Send(VFXEvent.OnHit,new VFXPayload{position=Read<Vector3>(r["hit"]),strength=1}),
                        "EventRejected","OnHit");
            }
            var info=new JObject {["quality"]=tier.ToString(),["tick"]=tick,["time"]=view.Instance.Time,["state"]=view.Instance.State.ToString(),["particles"]=view.Instance.ParticleCount,
                ["center"]=Encode(view.Bounds().center),["size"]=Encode(view.Bounds().size)};
            if(!capture)return info;
            string folder="Documentation/UniversalVFXStudio/Phase6/";
            string path=folder+Slug(r)+".png";
            CheckOutput(path);
            Directory.CreateDirectory(folder);
            var image=view.Capture(640,360);
            try
            {
                byte[] bytes=image.EncodeToPNG();
                if(File.Exists(path))Require(File.ReadAllBytes(path).SequenceEqual(bytes),"AlreadyExists",path);
                else
                {
                    using var file=new FileStream(path,FileMode.CreateNew);
                    file.Write(bytes,0,bytes.Length);
                }
                info["path"]=path;
                return info;
            }
            finally{if(image)Object.DestroyImmediate(image);}
        }
    }
}
