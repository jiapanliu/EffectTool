using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace UniversalVFXStudio
{
    // Never infer availability from a global texture left bound by another camera.
    public sealed class ScreenInputs : IDisposable
    {
        readonly Renderer renderer;
        readonly MaterialPropertyBlock block;
        VFXContext context;
        VFXQualityPolicy policy;
        static readonly int Inputs=Shader.PropertyToID("_UVFXInputs");
        public static Vector2 Available(Camera camera)
        {
            if(!camera || camera.cameraType!=CameraType.Game ||
               !(GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset asset))return Vector2.zero;
            if(camera.TryGetComponent<UniversalAdditionalCameraData>(out var data))
            {
                if(data.renderType!=CameraRenderType.Base || !(data.scriptableRenderer is UniversalRenderer))return Vector2.zero;
                return new Vector2(data.requiresColorTexture?1:0,data.requiresDepthTexture?1:0);
            }
            return asset.scriptableRenderer is UniversalRenderer?
                new Vector2(asset.supportsCameraOpaqueTexture?1:0,asset.supportsCameraDepthTexture?1:0):Vector2.zero;
        }
        internal ScreenInputs(Renderer r,MaterialPropertyBlock properties,VFXContext ctx)
        {
            renderer=r;block=properties;Bind(ctx);
        }
        internal void Bind(VFXContext ctx)
        {
            if(context!=null)RenderPipelineManager.beginCameraRendering-=Prepare;
            context=ctx;
            if(ctx!=null)
            {
                policy=new VFXQualityPolicy(ctx.quality);
                RenderPipelineManager.beginCameraRendering+=Prepare;
            }
        }
        void Prepare(ScriptableRenderContext _,Camera camera)
        {
            if(!renderer || !renderer.enabled)return;
            var flags=Available(camera);
            if(!context.allowDistortion || !policy.distortion)flags.x=0;
            if(!policy.depth)flags.y=0;
            block.SetVector(Inputs,new Vector4(flags.x,flags.y,0,0));
            renderer.SetPropertyBlock(block);
        }
        public void Dispose()=>Bind(null);
    }
}
