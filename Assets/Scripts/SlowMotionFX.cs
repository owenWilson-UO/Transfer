using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.RenderGraphModule.Util;
using UnityEngine.Rendering.Universal;

// Lives on the gameplay camera with its AudioListener. The ability supplies
// the envelope so menu pauses and the end-screen time ramp never trigger it.
[DisallowMultipleComponent]
public sealed class SlowMotionFX : MonoBehaviour
{
    Camera lens;
    UniversalAdditionalCameraData pipeline;
    EchoPass echoes;
    Material surface;
    float strength;
    volatile float audioDepth;
    volatile Diffusion diffusion;
    static readonly int Depth = Shader.PropertyToID("_SlowDepth");

    void Awake()
    {
        lens = GetComponent<Camera>();
        pipeline = GetComponent<UniversalAdditionalCameraData>();
        var shader = Resources.Load<Shader>("SlowEcho");
        if(shader && shader.isSupported && pipeline)
        {
            surface = CoreUtils.CreateEngineMaterial(shader);
            echoes = new EchoPass(surface);
        }
    }

    void OnEnable()
    {
        ConfigureAudio(false);
        AudioSettings.OnAudioConfigurationChanged += ConfigureAudio;
        RenderPipelineManager.beginCameraRendering += BeforeCamera;
    }

    void OnDisable()
    {
        RenderPipelineManager.beginCameraRendering -= BeforeCamera;
        AudioSettings.OnAudioConfigurationChanged -= ConfigureAudio;
        strength = audioDepth = 0;
        diffusion = null;
        echoes?.Release();
    }

    void OnDestroy() => CoreUtils.Destroy(surface);

    public void SetDepth(float fraction, float visual, float sound)
    {
        float ease = Mathf.SmoothStep(0, 1, fraction);
        strength = ease * visual;
        audioDepth = ease * sound;
        if(strength <= 0) echoes?.Forget();
    }

    void BeforeCamera(ScriptableRenderContext context, Camera camera)
    {
        if(camera != lens || strength <= 0 || echoes == null) return;
        surface.SetFloat(Depth, strength);
        pipeline.scriptableRenderer.EnqueuePass(echoes);
    }

    // Use the unmodified scene for both exposures. Feeding the composite
    // back into history would smear the reticle and magnify highlights.
    sealed class EchoPass : ScriptableRenderPass
    {
        static readonly int Recent = Shader.PropertyToID("_Recent");
        static readonly int Early = Shader.PropertyToID("_Early");
        readonly Material surface;
        RTHandle recent, early;
        float sampleTime;
        bool primed;

        public EchoPass(Material material)
        {
            surface = material;
            renderPassEvent = RenderPassEvent.BeforeRenderingPostProcessing;
            requiresIntermediateTexture = true;
        }

        public void Forget() => primed = false;

        public void Release()
        {
            recent?.Release();
            early?.Release();
            recent = early = null;
            Forget();
        }

        public override void RecordRenderGraph(RenderGraph graph, ContextContainer frame)
        {
            var targets = frame.Get<UniversalResourceData>();
            if(targets.isActiveTargetBackBuffer) return;
            var source = targets.activeColorTexture;
            var size = frame.Get<UniversalCameraData>().cameraTargetDescriptor;
            size.width = Mathf.Max(1, size.width / 2);
            size.height = Mathf.Max(1, size.height / 2);
            size.msaaSamples = 1;
            size.depthBufferBits = 0;
            if(RenderingUtils.ReAllocateHandleIfNeeded(ref recent, size, FilterMode.Bilinear,
                TextureWrapMode.Clamp, name: "Time exposure") |
               RenderingUtils.ReAllocateHandleIfNeeded(ref early, size, FilterMode.Bilinear,
                TextureWrapMode.Clamp, name: "Time exposure")) Forget();

            var a = graph.ImportTexture(recent);
            var b = graph.ImportTexture(early);
            float now = Time.unscaledTime;
#if UNITY_EDITOR
            if(Time.captureDeltaTime > 0) now = Time.frameCount * Time.captureDeltaTime;
#endif
            if(!primed || now - sampleTime > .2f)
            {
                graph.AddBlitPass(source, a, Vector2.one, Vector2.zero, passName: "Prime recent exposure");
                graph.AddBlitPass(source, b, Vector2.one, Vector2.zero, passName: "Prime early exposure");
                sampleTime = now;
                primed = true;
            }
            surface.SetTexture(Recent, recent.rt);
            surface.SetTexture(Early, early.rt);
            var output = graph.GetTextureDesc(source);
            output.name = "Slow motion";
            output.clearBuffer = false;
            var result = graph.CreateTexture(output);
            var blit = new RenderGraphUtils.BlitMaterialParameters(source, result, surface, 0);
            using(var builder = graph.AddBlitPass(blit, "Transfer time echoes", returnBuilder: true))
            {
                builder.UseTexture(a);
                builder.UseTexture(b);
            }
            targets.cameraColor = result;
            if(now - sampleTime < .055f) return;
            graph.AddBlitPass(source, b, Vector2.one, Vector2.zero, passName: "Store time exposure");
            (recent, early) = (early, recent);
            sampleTime = now;
        }
    }

    void ConfigureAudio(bool changed) => diffusion = new Diffusion(AudioSettings.outputSampleRate);

    // Process the mixed signal, leaving individual cue pitches, user gain
    // controls and the independent teleport mixer snapshot intact.
    void OnAudioFilterRead(float[] data, int channels) => diffusion?.Process(data, channels, audioDepth);

    // Owned by the DSP thread after setup. The tails are short, offset in
    // stereo and attenuated on each pass. No ambient loop or generated hiss.
    sealed class Diffusion
    {
        const int MaxChannels = 8;
        readonly float[] smooth = new float[MaxChannels];
        readonly float[] delay;
        readonly int length, offset;
        readonly float pole, response;
        int cursor, valid;
        float wet;

        public Diffusion(int sampleRate)
        {
            sampleRate = Mathf.Max(8000, sampleRate);
            length = Mathf.RoundToInt(.119f * sampleRate);
            offset = Mathf.RoundToInt(.022f * sampleRate);
            delay = new float[length * MaxChannels];
            pole = Mathf.Exp(-2 * Mathf.PI * 1150 / sampleRate);
            response = 1 - Mathf.Exp(-1f / (.016f * sampleRate));
        }

        public void Process(float[] samples, int channels, float target)
        {
            if(channels < 1 || channels > MaxChannels) return;
            if(target == 0 && wet < .0001f)
            {
                wet = 0;
                valid = 0;
                return;
            }
            for(int i = 0; i < samples.Length; i += channels)
            {
                wet += (target - wet) * response;
                float lowPass = pole * wet;
                int other = cursor + offset;
                if(other >= length) other -= length;
                for(int c = 0; c < channels; c++)
                {
                    int slot = cursor * MaxChannels + c;
                    int tap = (c & 1) == 0 ? slot : other * MaxChannels + c;
                    float echo = valid >= length ? delay[tap] : 0;
                    float input = samples[i + c];
                    float filtered = input + (smooth[c] - input) * lowPass;
                    smooth[c] = filtered;
                    delay[slot] = filtered + .38f * echo;
                    samples[i + c] = filtered * (1 - .59f * wet) + .19f * wet * echo;
                }
                if(++cursor == length) cursor = 0;
                if(valid < length) valid++;
            }
        }
    }
}
