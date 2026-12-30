using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

// The runner can move to a checkpoint in the same Update as the hit.
// Retain one view from before the move. The visor lives alongside the
// failure voice so the same transition also covers a Relay scene cut.
[DisallowMultipleComponent]
public sealed class VisorFailure : MonoBehaviour
{
    static readonly int Elapsed=Shader.PropertyToID("_Elapsed");
    readonly UniversalRenderPipeline.SingleCameraRequest capture=new();
    Material dropout;
    RawImage image;
    RenderTexture frame;
    float age;
    int started;

    void Awake()
    {
        enabled=false;
        var shader=Resources.Load<Shader>("VisorFailure");
        if(!shader || !shader.isSupported) return;
        dropout=CoreUtils.CreateEngineMaterial(shader);
        var screen=new GameObject("Visor power loss",typeof(Canvas)).GetComponent<Canvas>();
        screen.transform.SetParent(transform,false);
        screen.renderMode=RenderMode.ScreenSpaceOverlay;
        screen.sortingOrder=short.MaxValue;
        image=new GameObject("Failed signal",typeof(RawImage)).GetComponent<RawImage>();
        var rect=image.rectTransform;
        rect.SetParent(screen.transform,false);
        rect.anchorMin=Vector2.zero;
        rect.anchorMax=Vector2.one;
        rect.sizeDelta=Vector2.zero;
        image.raycastTarget=false;
        image.material=dropout;
        image.enabled=false;
    }

    public void CutPower(Camera lens)
    {
        if(enabled || !lens || !dropout || lens.pixelWidth<1 || lens.pixelHeight<1) return;
        // No camera copies during normal play. Cap the failing display's
        // resolution and release it as soon as the image goes dark.
        float scale=Mathf.Min(1,1280f/lens.pixelWidth,900f/lens.pixelHeight);
        frame=RenderTexture.GetTemporary(Mathf.Max(1,Mathf.RoundToInt(lens.pixelWidth*scale)),
            Mathf.Max(1,Mathf.RoundToInt(lens.pixelHeight*scale)),24);
        frame.wrapMode=TextureWrapMode.Clamp;
        frame.filterMode=FilterMode.Bilinear;
        capture.destination=frame;
        if(RenderPipeline.SupportsRenderRequest(lens,capture))
        {
            try { RenderPipeline.SubmitRenderRequest(lens,capture); }
            catch(System.Exception error)
            {
                // A failed visual capture must never interrupt a checkpoint reset.
                Debug.LogException(error,this);
                ReleaseFrame();
            }
        }
        else ReleaseFrame();
        image.texture=frame?(Texture)frame:Texture2D.blackTexture;
        started=Time.frameCount;
        age=0;
        dropout.SetFloat(Elapsed,0);
        image.enabled=enabled=true;
    }

    void LateUpdate()
    {
        if(Time.frameCount==started) return;
        // A synchronous level load may take longer than the whole effect.
        // Keep the collapse visible across that gap.
        age+=Time.captureDeltaTime>0?Time.captureDeltaTime:Mathf.Min(Time.unscaledDeltaTime,.05f);
        dropout.SetFloat(Elapsed,age);
        if(age>=.18f && frame) ReleaseFrame();
        if(age>=.32f) enabled=false;
    }

    void ReleaseFrame()
    {
        if(!frame) return;
        if(image) image.texture=Texture2D.blackTexture;
        capture.destination=null;
        RenderTexture.ReleaseTemporary(frame);
        frame=null;
    }

    void OnDisable()
    {
        if(image) image.enabled=false;
        ReleaseFrame();
    }

    void OnDestroy() => CoreUtils.Destroy(dropout);
}
