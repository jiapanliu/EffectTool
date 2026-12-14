using System;
using System.Collections;
using System.IO;
using System.Text;
using Unity.Profiling;
using UnityEngine;
using Stopwatch = System.Diagnostics.Stopwatch;

namespace UniversalVFXStudio.Samples
{
    // All cases use the same camera and the same prefix of the 10 x 5 grid.
    public sealed class ConcurrencyStage : MonoBehaviour
    {
        public Camera view;
        public VFXQuality quality;
        public VFXPlayer[] prefabs;
        readonly int[] workloads = { 2, 1, 3, 5 };
        readonly int[] counts = { 1, 10, 30, 50 };
        const int Frames = 48;
        readonly ProfilerRecorder[] counters = new ProfilerRecorder[9];
        readonly StringBuilder rows = new StringBuilder(400000);
        readonly long[,] samples = new long[Frames*3,12];
        RenderTexture target;
        readonly VFXInstance[] effects = new VFXInstance[50];
        readonly Transform[] ends = new Transform[50];
        bool batch;

        void Counter(int slot, ProfilerCategory category, string name)
        {
            counters[slot] = ProfilerRecorder.StartNew(category, name);
        }
        IEnumerator Start()
        {
            batch = !Application.isEditor && Array.IndexOf(Environment.GetCommandLineArgs(), "-uvfxMeasure") >= 0;
            if(batch)
            {
                var args=Environment.GetCommandLineArgs();
                if(Array.IndexOf(args,"-uvfxLow")>=0)quality=VFXQuality.Low;
                else if(Array.IndexOf(args,"-uvfxMedium")>=0)quality=VFXQuality.Medium;
                Application.runInBackground = true;
                view.enabled=false;
                target=RenderTexture.GetTemporary(1280,720,24,RenderTextureFormat.ARGB32);
                view.targetTexture=target;
            }
            Counter(0, ProfilerCategory.Internal, "Main Thread");
            Counter(1, ProfilerCategory.Render, "GPU Frame Time");
            Counter(2, ProfilerCategory.Memory, "GC Allocated In Frame");
            Counter(3, ProfilerCategory.Render, "Draw Calls Count");
            Counter(4, ProfilerCategory.Render, "Batches Count");
            Counter(5, ProfilerCategory.Render, "SetPass Calls Count");
            Counter(6, ProfilerCategory.Render, "Vertices Count");
            Counter(7, ProfilerCategory.Render, "Triangles Count");
            Counter(8, ProfilerCategory.Memory, "Total Used Memory");
            rows.AppendLine("case,count,cycle,frame,stepTicks,rootParticles,children,mainNs,gpuNs,gcBytes,draws,batches,setPass,vertices,triangles,usedBytes");
            Debug.Log($"UVFX run {Application.unityVersion} {SystemInfo.processorType} {SystemInfo.graphicsDeviceName} {SystemInfo.graphicsDeviceType} {Screen.width}x{Screen.height} {QualitySettings.names[QualitySettings.GetQualityLevel()]} quality={quality} frequency={Stopwatch.Frequency}");
            foreach(var prefab in prefabs)
            {
                if(!prefab || !prefab.profile || prefab.profile.Error()!=null)throw new InvalidDataException("Prefab dependency");
                var sample = Instantiate(prefab);
                yield return null;
                foreach(var r in sample.GetComponentsInChildren<Renderer>(true))
                    if(!r.sharedMaterial || !r.sharedMaterial.shader.isSupported)throw new InvalidDataException(prefab.name);
                Destroy(sample.gameObject);
            }
            yield return null;
            yield return Run(-1,0);
            foreach(int workload in workloads)
                foreach(int count in counts)yield return Run(workload,count);
            Release();
            Debug.Log("UVFX complete, leases=" + VFXGeometry.CachedCount);
            if(batch)
            {
                File.WriteAllText(Path.Combine(Application.dataPath,"..","frames.csv"), rows.ToString());
                Application.Quit();
            }
        }
        IEnumerator Run(int workload,int count)
        {
            string label = count==0 ? "Empty" : prefabs[workload].profile.name;
            for(int i=0;i<count;i++)
            {
                int cell = i*17%50;
                var center = new Vector3((cell%10-4.5f)*7, (cell/10-2)*7, 0);
                var context = new VFXContext { quality=quality, camera=view, position=center, seed=(uint)(1729+i), clock=VFXClock.Manual };
                if(workload==2) context.position.x-=3.2f;
                if(workload==5)
                {
                    ends[i]=new GameObject("Moving endpoint").transform;
                    ends[i].SetParent(transform,false);
                    context.endpoint=ends[i];
                }
                effects[i] = new VFXInstance(prefabs[workload].profile,transform,context);
            }
            for(int cycle=0;cycle<3;cycle++)
                for(int frame=0;frame<Frames;frame++)
                {
                    long begin=Stopwatch.GetTimestamp();
                    for(int i=0;i<count;i++)
                    {
                        var fx=effects[i];
                        if(ends[i])
                        {
                            int cell=i*17%50;
                            ends[i].position=new Vector3((cell%10-4.5f)*7+2.5f,(cell/10-2)*7+Mathf.Sin(frame*.14f),0);
                        }
                        if(frame==0 && (cycle==0 || workload==2))fx.Play();
                        if(frame==30 && (workload==2 || workload==1))
                        {
                            int cell=i*17%50;
                            fx.Send(VFXEvent.OnHit,new VFXPayload{strength=1,position=new Vector3((cell%10-4.5f)*7,(cell/10-2)*7,-1)});
                        }
                        fx.Advance(1/60f);
                    }
                    long step=Stopwatch.GetTimestamp()-begin;
                    int particles=0,children=0;
                    for(int i=0;i<count;i++){particles+=effects[i].ParticleCount;children+=effects[i].ChildCount;}
                    if(batch)view.Render();
                    yield return null; // Read last completed frame. Counters can have backend-specific latency.
                    int row=cycle*Frames+frame;
                    samples[row,0]=step;samples[row,1]=particles;samples[row,2]=children;
                    for(int k=0;k<counters.Length;k++)
                    {
                        var c=counters[k];
                        samples[row,k+3]=c.Valid && c.Count>0 ? c.LastValue : -1;
                    }
                }
            for(int row=0;row<Frames*3;row++)
            {
                rows.Append(label).Append(',').Append(count).Append(',').Append(row/Frames).Append(',').Append(row%Frames);
                for(int k=0;k<12;k++)rows.Append(',').Append(samples[row,k]);
                rows.AppendLine();
            }
            ClearCase();
            yield return null;
            yield return null;
        }
        void ClearCase()
        {
            for(int i=0;i<effects.Length;i++)
            {
                effects[i]?.Dispose();effects[i]=null;
                if(ends[i])Destroy(ends[i].gameObject);
                ends[i]=null;
            }
        }
        void Release()
        {
            ClearCase();
            for(int i=0;i<counters.Length;i++)counters[i].Dispose();
            if(target)
            {
                if(view)view.targetTexture=null;
                RenderTexture.ReleaseTemporary(target);
                target=null;
            }
        }
        void OnDisable(){StopAllCoroutines();Release();}
    }
}
