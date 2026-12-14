using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace UniversalVFXStudio
{
    public static class VFXGeometry
    {
        sealed class Entry { public Mesh mesh; public int users; }
        static readonly Dictionary<string,Entry> Cache=new Dictionary<string,Entry>();
        public static int CachedCount => Cache.Count;
        public sealed class Lease : IDisposable
        {
            string key;
            public Mesh Mesh { get; private set; }
            internal Lease(string k,Mesh mesh){key=k;Mesh=mesh;}
            public void Dispose()
            {
                if(key==null) return;
                if(--Cache[key].users==0)
                {
                    Cache.Remove(key);
                    if(Application.isPlaying) UnityEngine.Object.Destroy(Mesh);
                    else UnityEngine.Object.DestroyImmediate(Mesh);
                }
                key=null; Mesh=null;
            }
        }
        public static Lease Acquire(MeshOutput config)
        {
            string error=config.GeometryError();
            if(error!=null) throw new ArgumentException(error);
            string key=JsonUtility.ToJson(config);
            // Identity, material and layer bindings do not change topology.
            if(!string.IsNullOrEmpty(config.id)) key=key.Replace(config.id,"");
            if(!Cache.TryGetValue(key,out var e)) Cache.Add(key,e=new Entry{mesh=Build(config)});
            e.users++;
            return new Lease(key,e.mesh);
        }

        static Mesh Build(MeshOutput c) => MeshFactory.Create(c);
    }
}
