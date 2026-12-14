using NUnit.Framework;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using UniversalVFXStudio.Editor;

namespace UniversalVFXStudio.Tests
{
    public class PhaseTwoIntegrationTests
    {
        static VFXProfile Example(string label)=>AssetDatabase.LoadAssetAtPath<VFXProfile>(
            VFXCommands.Root+"Samples/Examples/"+label+".asset");

        static Color ReadTint(MeshRenderer mesh)
        {
            var block=new MaterialPropertyBlock();
            mesh.GetPropertyBlock(block);
            return block.GetColor("_Tint");
        }

        [Test] public void RenderShowcaseInIsolation()
        {
            int before=EditorSceneManager.previewSceneCount;
            var active=SceneManager.GetActiveScene();
            var report=LibraryVerification.Verify();
            StringAssert.Contains("profiles=60",report);
            Assert.AreEqual(before,EditorSceneManager.previewSceneCount);
            Assert.AreEqual(active,SceneManager.GetActiveScene());
        }

        [Test] public void PowerLinksAndSeedReplayAreInstanceLocal()
        {
            var profile=Example("Power Link");
            var scene=EditorSceneManager.NewPreviewScene();
            int leases=VFXGeometry.CachedCount;
            try
            {
                var a=new GameObject("Low");var b=new GameObject("High");
                SceneManager.MoveGameObjectToScene(a,scene);
                SceneManager.MoveGameObjectToScene(b,scene);
                using(var low=new VFXInstance(profile,a.transform))
                using(var high=new VFXInstance(profile,b.transform))
                {
                    low.Play();high.Play();
                    low.SetParameter("Power",.5f);high.SetParameter("Power",1.5f);
                    low.Advance(.1f);high.Advance(.1f);
                    var ma=a.GetComponentInChildren<MeshRenderer>();
                    var mb=b.GetComponentInChildren<MeshRenderer>();
                    Assert.AreSame(ma.GetComponent<MeshFilter>().sharedMesh,mb.GetComponent<MeshFilter>().sharedMesh);
                    Assert.AreSame(ma.sharedMaterial,mb.sharedMaterial);
                    Assert.AreEqual(.165f,ma.transform.localPosition.magnitude,.0001f);
                    Assert.AreEqual(.495f,mb.transform.localPosition.magnitude,.0001f);
                    Assert.AreEqual(1.55f/.65f,ReadTint(mb).b/ReadTint(ma).b,.001f);
                    Assert.AreEqual(10,low.ParticleCount);Assert.AreEqual(30,high.ParticleCount);
                    Assert.AreEqual(1,profile.parameters[0].number);
                    Assert.Throws<System.ArgumentException>(()=>low.SetParameter("Power",true));
                    Assert.Throws<System.ArgumentException>(()=>low.SetParameter("Power",2.1f));
                    var particles=new ParticleSystem.Particle[10];
                    var ps=a.GetComponentInChildren<ParticleSystem>();
                    ps.GetParticles(particles);
                    var first=particles[0];
                    low.Play();low.Advance(.1f);ps.GetParticles(particles);
                    Assert.AreEqual(first.randomSeed,particles[0].randomSeed);
                    Assert.Less(Vector3.Distance(first.position,particles[0].position),.00001f);
                    low.Seek(profile.duration*2+.25f);
                    Assert.AreEqual(.25f,low.Time,.00001f);
                }
            }
            finally{EditorSceneManager.ClosePreviewScene(scene);}
            Assert.AreEqual(leases,VFXGeometry.CachedCount);
        }

        [Test] public void BindingValidationAndClosedPath()
        {
            var p=Example("Power Link");
            var m=new LayerMotion();
            m.steps.Add(new MotionStep{kind=MotionKind.ShaderFloat,property="_Rotate"});
            Assert.IsNull(m.Check(p.parameters,p.layers[0].Output));
            m.links.Add(new ParameterLink{target=Channel.ShaderFloat,property="_Rotate"});
            Assert.IsNotNull(m.Check(p.parameters,p.layers[0].Output));
            var link=new ParameterLink{remap=true,outputRange=new Vector2(1,4),multiplier=3,offset=-1};
            Assert.AreEqual(6.5f,link.Evaluate(p.parameters[0]));
            var path=new VFXPath();
            path.Build(null,PathKind.Circular,32);
            var a=path.At(0);var b=path.At(path.Length);
            Assert.Greater(Vector3.Dot(a.side,b.side),.9999f);
            Assert.Greater(Vector3.Dot(a.tangent,b.tangent),.9999f);
            var config=new MeshOutput{shape=Shape.Cylinder,profile=AnimationCurve.Linear(0,1,1,.3f)};
            using(var lease=VFXGeometry.Acquire(config))
            {
                var v=lease.Mesh.vertices;
                Assert.AreEqual(.3f,Vector3.ProjectOnPlane(v[config.sides],Vector3.up).magnitude,.0001f);
            }
        }

        [Test] public void ExternalMeshAndGpuBounds()
        {
            var external=LibraryAssets.Get<Mesh>("Shard.asset");
            var input=external.vertices;
            using(var lease=VFXGeometry.Acquire((MeshOutput)Example("Custom").layers[0].Output))
            {
                Assert.AreNotSame(external,lease.Mesh);
                Assert.IsNull(MeshAudit.Error(lease.Mesh));
            }
            CollectionAssert.AreEqual(input,external.vertices);
            var scene=EditorSceneManager.NewPreviewScene();
            try
            {
                var go=new GameObject("GPU");SceneManager.MoveGameObjectToScene(go,scene);
                using(var instance=new VFXInstance(Example("GPU Wave"),go.transform))
                {
                    instance.Play();
                    var r=go.GetComponentInChildren<MeshRenderer>();
                    float d=Mathf.Abs(r.sharedMaterial.GetVector("_Wave").x);
                    Assert.Greater(d,0);
                    Assert.AreEqual(r.GetComponent<MeshFilter>().sharedMesh.bounds.extents.y+d,r.localBounds.extents.y,.001f);
                }
            }
            finally{EditorSceneManager.ClosePreviewScene(scene);}
        }

        [Test] public void TrailPreviewSeekAndRelease()
        {
            int before=EditorSceneManager.previewSceneCount;
            using(var preview=new VFXPreview(Example("World Trail")))
            {
                preview.Seek(.3f);
                Assert.AreEqual(.3f,preview.Instance.Time,.0001f);
                var capture=preview.Capture(180,180);
                try
                {
                    var pixels=capture.GetPixels32();
                    Assert.IsTrue(System.Array.Exists(pixels,p=>Mathf.Abs(p.b-pixels[0].b)>20));
                }
                finally{Object.DestroyImmediate(capture);}
            }
            Assert.AreEqual(before,EditorSceneManager.previewSceneCount);
        }

        [Test] public void TextureImportSeamsAndDirection()
        {
            var tex=new Texture2D(2,2,TextureFormat.RGB24,false,true);
            try
            {
                foreach(string name in new[]{"VectorFlow","RippleNormal","Hexagon","Erosion","Streak","EmberRamp","PulseSheet","Ring","Impact","Soft"})
                {
                    string file=LibraryAssets.Dir+name+".png";
                    var imp=(TextureImporter)AssetImporter.GetAtPath(file);
                    Assert.IsFalse(imp.sRGBTexture||imp.isReadable,name);
                    Assert.AreEqual(TextureImporterCompression.Uncompressed,imp.textureCompression,name);
                    Assert.AreEqual(name!="PulseSheet",imp.mipmapEnabled,name);
                    Assert.IsTrue(tex.LoadImage(System.IO.File.ReadAllBytes(file)));
                    if(name=="Streak")Assert.Greater(tex.GetPixel(188,128).r,tex.GetPixel(128,188).r+.2f);
                    if(name=="EmberRamp")Assert.Greater(tex.GetPixel(251,128).g,tex.GetPixel(4,128).g+.8f);
                    if(imp.wrapMode!=TextureWrapMode.Repeat)continue;
                    float seam=0;
                    for(int i=0;i<256;i++)for(int c=0;c<2;c++)
                        seam+=Mathf.Abs(tex.GetPixel(0,i)[c]-tex.GetPixel(255,i)[c])+
                            Mathf.Abs(tex.GetPixel(i,0)[c]-tex.GetPixel(i,255)[c]);
                    Assert.Less(seam/1024,.10f,name);
                }
            }
            finally{Object.DestroyImmediate(tex);}
        }
    }
}
