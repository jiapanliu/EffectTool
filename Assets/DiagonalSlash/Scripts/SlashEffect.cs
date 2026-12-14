using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace EffectTest.Slashes
{
    public enum SlashLayers { Trail, Arc, Both }

    public sealed class SlashEffect : MonoBehaviour
    {
        public const int MaxSplashCount = 200;
        public const float MinGlowSize = .5f;
        public const float MaxGlowSize = 2f;
        public const float MaxGlowBrightness = 2.5f;
        public Material surface;
        [Min(.02f)] public float trailLifetime = .13f;
        [Min(.02f)] public float arcLifetime = .19f;
        [Range(-300f, 300f)] public float sweepDegrees = -190f;
        [Range(.05f, .5f)] public float crescentWidth = .24f;
        [InspectorName("元素大小"), Range(.35f, 1.8f)] public float flameSize = 1f;
        [InspectorName("飞溅数量"), Range(0, MaxSplashCount)] public int sparkCount = 18;
        [SerializeField, InspectorName("泛光大小"), Range(MinGlowSize, MaxGlowSize)] float glowSize = 1.35f;
        [SerializeField, InspectorName("泛光亮度"), Range(0, MaxGlowBrightness)] float glowBrightness = 1.2f;

        public float GlowSize => glowSize;
        public float GlowBrightness => glowBrightness;

        struct BladeSample
        {
            public Vector3 root, tip;
            public float time, progress;
        }

        static readonly int Stroke = Shader.PropertyToID("_Stroke");
        static readonly int Glow = Shader.PropertyToID("_Glow");
        readonly List<BladeSample> history = new List<BladeSample>(64);
        readonly List<Vector3> vertices = new List<Vector3>(160);
        readonly List<Vector2> uvs = new List<Vector2>(160);
        readonly List<Color> colors = new List<Color>(160);
        readonly List<int> triangles = new List<int>(480);
        MaterialPropertyBlock properties;
        GameObject strokeSpace;
        Mesh ribbon, crescent;
        MeshRenderer ribbonRenderer, crescentRenderer;
        ParticleSystem sparks;
        ParticleSystemRenderer sparkRenderer;
        Vector3 origin, axisX, axisY;
        float radius, progress, elapsed, decay;
        int emitted;
        System.Random random;
        SlashLayers layers = SlashLayers.Both;
        bool started;
        bool fiery, watery, electric;
        // Fixed positions on the arc make paused comparisons and timeline scrubbing repeatable.
        static readonly float[] crestPositions = { .065f,.18f,.31f,.39f,.54f,.68f,.75f,.84f,.89f,.95f };
        float strokePattern;

        void Awake()
        {
            // All stroke geometry lives in world space, even when the wielder turns away.
            strokeSpace = new GameObject(name + " (world stroke)");
            strokeSpace.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            float element = surface ? surface.GetFloat("_Flame") : 0f;
            electric = element > 2.5f;
            watery = element > 1.5f && !electric;
            fiery = element > .5f && element < 1.5f;
            properties = new MaterialPropertyBlock();
            ribbon = CreateStrip("Blade trail", 1, out ribbonRenderer);
            crescent = CreateStrip("Slash arc", 2, out crescentRenderer);
            ribbon.MarkDynamic();
            if (watery) crescent.MarkDynamic();
            var sparkObject = new GameObject(watery ? "Water droplets" : "Arc sparks");
            sparkObject.transform.SetParent(strokeSpace.transform, false);
            sparks = sparkObject.AddComponent<ParticleSystem>();
            sparks.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = sparks.main;
            main.playOnAwake = false;
            main.loop = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.gravityModifier = watery ? .95f : .20f;
            main.maxParticles = MaxSplashCount;
            var emission = sparks.emission;
            emission.enabled = false;
            var shape = sparks.shape;
            shape.enabled = false;
            var size = sparks.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.EaseInOut(0,1,1,0));
            sparks.useAutoRandomSeed = false;
            sparks.randomSeed = 81;
            sparkRenderer = sparks.GetComponent<ParticleSystemRenderer>();
            sparkRenderer.sharedMaterial = surface;
            sparkRenderer.renderMode = watery ? ParticleSystemRenderMode.Billboard : ParticleSystemRenderMode.Stretch;
            sparkRenderer.lengthScale = watery ? 1.1f : 1.8f;
            sparkRenderer.velocityScale = .065f;
            sparkRenderer.sortingOrder = 3;
            ApplyStroke(sparkRenderer, 2);
            Clear();
        }

        Mesh CreateStrip(string label, int order, out MeshRenderer renderer)
        {
            var part = new GameObject(label);
            part.transform.SetParent(strokeSpace.transform, false);
            var mesh = new Mesh { name = label };
            part.AddComponent<MeshFilter>().sharedMesh = mesh;
            renderer = part.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = surface;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.sortingOrder = order;
            return mesh;
        }

        public void Clear()
        {
            started = false;
            history.Clear();
            if (!strokeSpace) return;
            ribbon.Clear();
            crescent.Clear();
            sparks.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
            SetLayers(layers);
        }

        public void BeginSwing(Transform swingPlane, Vector3 firstTip)
        {
            BeginSwing(swingPlane, firstTip, (watery || electric) ? UnityEngine.Random.value : 0f);
        }

        public void BeginSwing(Transform swingPlane, Vector3 firstTip, float pattern)
        {
            Clear();
            origin = swingPlane.position;
            Vector3 radial = Vector3.ProjectOnPlane(firstTip - origin, swingPlane.forward);
            radius = Mathf.Max(.01f, radial.magnitude);
            axisX = radial.sqrMagnitude > .00001f ? radial.normalized : swingPlane.right;
            axisY = Vector3.Cross(swingPlane.forward, axisX);
            emitted = 0;
            strokePattern = pattern;
            random = new System.Random(81);
            elapsed = progress = decay = 0;
            started = true;
            BuildCrescent();
            SetLayers(layers);
        }

        // Supply the post-animation blade anchors until release ends, then tick to drain the tail.
        public void Sample(float swingTime, float releaseDuration, float deltaTime, Vector3 root, Vector3 tip)
        {
            if (!started) return;
            elapsed = swingTime;
            decay = Mathf.Clamp01((elapsed - releaseDuration) / arcLifetime);
            if (elapsed <= releaseDuration + .0001f)
            {
                Vector3 radial = tip - origin;
                float angle = Mathf.Atan2(Vector3.Dot(radial, axisY), Vector3.Dot(radial, axisX))
                            * Mathf.Rad2Deg * Mathf.Sign(sweepDegrees);
                if (angle < -2f) angle += 360f;
                progress = Mathf.Max(progress, Mathf.Clamp01(angle / Mathf.Max(1f, Mathf.Abs(sweepDegrees))));
                history.Add(new BladeSample { root = root, tip = tip, time = elapsed, progress = progress });
            }
            while (history.Count > 0 && elapsed - history[0].time >= trailLifetime)
                history.RemoveAt(0);
            RebuildTrail();
            if (fiery && decay < 1f) BuildCrescent();
            ApplyStroke(ribbonRenderer, 0);
            ApplyStroke(crescentRenderer, 1);
            if (deltaTime > 0 && sparks.particleCount > 0)
                sparks.Simulate(deltaTime, false, false, false);
            EmitArcSparks();
            SetLayers(layers);
            if (decay >= 1 && history.Count == 0 && sparks.particleCount == 0) started = false;
        }

        public void SetLayers(SlashLayers value)
        {
            layers = value;
            if (!strokeSpace) return;
            ribbonRenderer.enabled = started && history.Count >= 2 && value != SlashLayers.Arc;
            crescentRenderer.enabled = started && decay < 1 && value != SlashLayers.Trail;
            sparkRenderer.enabled = started && value != SlashLayers.Trail && sparks.particleCount > 0;
        }

        public void SetGlow(float size, float brightness)
        {
            glowSize = Mathf.Clamp(size, MinGlowSize, MaxGlowSize);
            glowBrightness = Mathf.Clamp(brightness, 0, MaxGlowBrightness);
            if (!ribbonRenderer) return;
            ApplyStroke(ribbonRenderer, 0);
            ApplyStroke(crescentRenderer, 1);
        }

        void ApplyStroke(Renderer target, float layer)
        {
            properties.SetVector(Stroke, new Vector4(Mathf.Min(1.06f, progress * 1.06f), elapsed, layer, decay));
            properties.SetVector(Glow, new Vector4(glowSize, glowBrightness, 0, 0));
            target.SetPropertyBlock(properties);
        }

        void ClearBuffers()
        {
            vertices.Clear(); colors.Clear(); uvs.Clear(); triangles.Clear();
        }

        void AppendPair(Vector3 inner, Vector3 outer, float u, float alpha)
        {
            int i = vertices.Count;
            if (fiery)
            {
                // Keep the incandescent edge on the sweep. Let the body rise off the sword plane.
                float envelope = Mathf.Sin(Mathf.PI * Mathf.Clamp01(u));
                Vector3 normal = Vector3.Cross(axisX, axisY);
                float phase = 28f * u - 12f * elapsed + Mathf.Sin(9f * u + 5f * elapsed);
                Vector3 roll = Vector3.up * (.22f + .085f * Mathf.Sin(phase))
                             + normal * (.075f * Mathf.Cos(phase));
                inner = Vector3.LerpUnclamped(outer, inner, flameSize)
                      + roll * (radius * envelope * flameSize);
            }
            // Keep the original blade strip at v=0..1 and give the halo room past its edges.
            float innerPadding = electric ? .18f : 0f;
            const float outerPadding = .44f;
            Vector3 across = outer - inner;
            vertices.Add(inner - across * innerPadding);
            vertices.Add(outer + across * outerPadding);
            uvs.Add(new Vector2(u, -innerPadding));
            uvs.Add(new Vector2(u, 1f + outerPadding));
            Color tint = new Color(1,(watery || electric) ? strokePattern : 1f,1,alpha);
            colors.Add(tint); colors.Add(tint);
            if (i < 2) return;
            triangles.Add(i-2); triangles.Add(i-1); triangles.Add(i);
            triangles.Add(i); triangles.Add(i-1); triangles.Add(i+1);
        }

        void Upload(Mesh target)
        {
            target.Clear();
            target.SetVertices(vertices);
            target.SetUVs(0, uvs);
            target.SetColors(colors);
            target.SetTriangles(triangles, 0);
        }

        void RebuildTrail()
        {
            ClearBuffers();
            foreach (var p in history)
            {
                float alpha = 1 - Mathf.SmoothStep(0, 1, (elapsed - p.time) / trailLifetime);
                Vector3 inner = electric ? Vector3.LerpUnclamped(p.tip,p.root,.58f*flameSize) : watery ? Vector3.LerpUnclamped(p.tip, p.root, .36f * flameSize) : p.root;
                AppendPair(inner, p.tip, p.progress, alpha);
            }
            Upload(ribbon);
        }

        Vector3 Direction(float u)
        {
            float a = u * sweepDegrees * Mathf.Deg2Rad;
            return axisX * Mathf.Cos(a) + axisY * Mathf.Sin(a);
        }

        void BuildCrescent()
        {
            ClearBuffers();
            const int segments = 72;
            for (int i = 0; i <= segments; i++)
            {
                float u = (float)i / segments;
                float belly = Mathf.Pow(Mathf.Max(0, Mathf.Sin(Mathf.PI * u)), .74f);
                float outer = radius * (1f + .14f * belly);
                float width = electric ? crescentWidth * flameSize : watery ? crescentWidth * .48f * flameSize : crescentWidth;
                float inner = outer - radius * (width * belly + .006f);
                Vector3 radial = Direction(u);
                AppendPair(origin + radial * inner, origin + radial * outer, u, 1);
            }
            Upload(crescent);
        }

        float Range(float min, float max) => Mathf.Lerp(min, max, (float)random.NextDouble());

        void EmitArcSparks()
        {
            int count = Mathf.FloorToInt(progress * sparkCount + .001f);
            while (emitted < (watery ? sparkCount : count))
            {
                float u;
                if (watery)
                {
                    float group = (emitted + .5f) * crestPositions.Length / sparkCount;
                    int crest = Mathf.Min((int)group, crestPositions.Length - 1);
                    u = crestPositions[crest] + .028f * (group - crest);
                    if (u > progress) break;
                }
                else u = (emitted + 1 - Range(.15f,.85f)) / sparkCount;
                emitted++;
                Vector3 ray = Direction(u);
                Vector3 tangent = Vector3.Cross(Vector3.Cross(axisX, axisY), ray) * Mathf.Sign(sweepDegrees);
                var p = new ParticleSystem.EmitParams
                {
                    position = origin + ray * radius * Range(.87f,1.13f),
                    velocity = tangent * Range(.9f,2.9f) + ray * Range(.35f,1.3f)
                             + Vector3.Cross(axisX,axisY) * Range(-.45f,.45f),
                    startSize = Range(.013f,.039f) * radius,
                    startLifetime = Range(.12f,.32f) + arcLifetime * .55f,
                    startColor = Color.white
                };
                if (watery)
                {
                    float scale = radius * flameSize;
                    p.position = origin + ray * radius * (1f + .105f * Mathf.Sin(Mathf.PI*u))
                               + (ray * Range(.01f,.12f) + tangent * Range(-.065f,.065f)) * scale;
                    p.velocity += (Vector3.up * Range(.4f,1.5f) + ray * Range(.55f,1.7f)) * flameSize;
                    p.startLifetime += .12f;
                    p.startSize *= flameSize * Range(.65f,1.55f);
                }
                sparks.Emit(p, 1);
            }
        }

        void OnDisable() { if (strokeSpace) Clear(); }
        void OnDestroy()
        {
            if (strokeSpace) Destroy(strokeSpace);
            if (ribbon) Destroy(ribbon);
            if (crescent) Destroy(crescent);
        }
    }
}
