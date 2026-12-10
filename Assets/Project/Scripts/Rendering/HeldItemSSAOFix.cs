using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;

// The held candle is drawn by the "HeldItem" Render Objects features with its own FOV, so it is left
// out of the depth prepass. SSAO is built from that prepass, so without this the candle would pick up
// the ambient occlusion of the world behind it and look see-through.
// This switches SSAO sampling off right before the held items are drawn. The SSAO pass switches it
// back on every frame, and nothing drawn after the opaque pass samples it.
public class HeldItemSSAOFix : ScriptableRendererFeature
{
    class DisableSSAOPass : ScriptableRenderPass
    {
        static readonly GlobalKeyword ssaoKeyword = GlobalKeyword.Create(ShaderKeywordStrings.ScreenSpaceOcclusion);

        class PassData { }

        public DisableSSAOPass()
        {
            // one step before the HeldItem Opaque Render Objects pass (AfterRenderingOpaques)
            renderPassEvent = RenderPassEvent.AfterRenderingOpaques - 1;
        }

        public override void RecordRenderGraph(RenderGraph renderGraph, ContextContainer frameData)
        {
            using (var builder = renderGraph.AddUnsafePass<PassData>("Disable SSAO For Held Items", out _))
            {
                builder.AllowPassCulling(false);
                builder.AllowGlobalStateModification(true);
                builder.SetRenderFunc((PassData _, UnsafeGraphContext ctx) =>
                {
                    ctx.cmd.SetKeyword(ssaoKeyword, false);
                });
            }
        }
    }

    DisableSSAOPass pass;

    public override void Create()
    {
        pass = new DisableSSAOPass();
    }

    public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData)
    {
        if (renderingData.cameraData.cameraType == CameraType.Preview) return;
        renderer.EnqueuePass(pass);
    }
}
