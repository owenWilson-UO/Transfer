using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Rendering;

public sealed partial class WristDisplay
{
    AudioSource pointer,fieldTone;
    AudioClip online,offline;
    float drive,hoverAfter;
    bool emitting;
    int variation;

    void PrepareProjection()
    {
        arms=view.transform.parent.GetComponentsInChildren<AnimationStateController>(true);
        rest=new Vector3[arms.Length];
        var bones=view.transform.parent.GetComponentsInChildren<Transform>(true);
        joints=System.Array.FindAll(bones,t=>t.name.EndsWith(":LeftArm") || t.name.EndsWith(":RightArm")
            || t.name.EndsWith(":LeftForeArm") || t.name.EndsWith(":RightForeArm")
            || t.name.EndsWith(":LeftHand") || t.name.EndsWith(":RightHand"));
        held=new Pose[joints.Length];
        var mix=TransferAudio.Current;
        AudioSource Voice(string key)
        {
            var voice=pause.gameObject.AddComponent<AudioSource>();
            voice.playOnAwake=false;
            voice.bypassReverbZones=true;
            voice.outputAudioMixerGroup=mix.Group(TransferAudio.Bus.Interface);
            voice.priority=72;
            if(key!=null) voice.clip=Resources.Load<AudioClip>("ControlAudio/"+key);
            return voice;
        }
        pointer=Voice("WristFocus");
        pointer.volume=.26f;
        fieldTone=Voice(null);
        online=Resources.Load<AudioClip>("ControlAudio/WristOnline");
        offline=Resources.Load<AudioClip>("ControlAudio/WristOffline");
        speaker=mix.WristConfirmation;
        select=click=Resources.Load<AudioClip>("ControlAudio/WristAccept");
        foreach(var button in pause.GetComponentsInChildren<Button>(true))
            button.gameObject.AddComponent<WristButton>().Bind(this,button);
    }

    internal void FocusWristButton()
    {
        if(!open || progress<.86f || Time.unscaledTime<hoverAfter) return;
        hoverAfter=Time.unscaledTime+.068f;
        pointer.pitch=(variation++%3) switch { 0=>1, 1=>1.036f, _=>.978f };
        pointer.Play();
    }

    void ConfirmWristButton() => speaker.PlayOneShot(select);

    void PowerField(bool on)
    {
        if(emitting==on) return;
        emitting=on;
        fieldTone.clip=on?online:offline;
        fieldTone.volume=on?.31f:.25f;
        fieldTone.Play();
    }

    void AdvanceProjection()
    {
        if(progress==(open?1:0)) { drive=0; return; }
        // Ease through direction changes, even if pause is tapped mid-lift.
        // Follow real time during pause and bound the first frame after a hitch.
        float dt=Time.captureFramerate>0?1f/Time.captureFramerate:Mathf.Min(Time.unscaledDeltaTime,.05f);
        drive=Mathf.MoveTowards(drive,open?1/.57f:-1/.44f,dt*44);
        if(open && progress<.32f)
            for(int i=0;i<joints.Length;i++)
                if(joints[i]) joints[i].SetLocalPositionAndRotation(held[i].position,held[i].rotation);
        bool hiddenBefore=progress>=.32f;
        progress=Mathf.Clamp01(progress+dt*drive);
        if(wrist && hiddenBefore!=(progress>=.32f)) ShowHands(progress<.32f);
        if(open && progress>=.37f) PowerField(true);
        if(!open && progress<=.82f) PowerField(false);
    }

    // Slide the existing first-person rigs below the frame before replacing
    // them. Change only the rendered pose, never the throw or physics targets.
    AnimationStateController[] arms;
    Vector3[] rest;
    bool offsetApplied;
    Transform[] joints;
    Pose[] held;

    // Hold the reach that was visible just before the arm solver paused.
    void HoldReach()
    {
        for(int i=0;i<joints.Length;i++)
            if(joints[i]) held[i]=new Pose(joints[i].localPosition,joints[i].localRotation);
    }

    void BeginWristView(ScriptableRenderContext context,Camera camera)
    {
        if(camera!=view || offsetApplied || !wrist || progress<=0 || progress>=.32f) return;
        float dip=Mathf.SmoothStep(0,1,progress/.32f);
        for(int i=0;i<arms.Length;i++)
        {
            if(!arms[i]) continue;
            var root=arms[i].transform;
            rest[i]=root.localPosition;
            root.position-=camera.transform.up*(.36f*dip);
        }
        offsetApplied=true;
    }

    void EndWristView(ScriptableRenderContext context,Camera camera)
    {
        if(camera!=view || !offsetApplied) return;
        for(int i=0;i<arms.Length;i++)
            if(arms[i]) arms[i].transform.localPosition=rest[i];
        offsetApplied=false;
    }

    void OnEnable()
    {
        RenderPipelineManager.beginCameraRendering+=BeginWristView;
        RenderPipelineManager.endCameraRendering+=EndWristView;
    }

    void OnDisable()
    {
        RenderPipelineManager.beginCameraRendering-=BeginWristView;
        RenderPipelineManager.endCameraRendering-=EndWristView;
        EndWristView(default,view);
    }

    void ShowHands(bool visible)
    {
        if(visible)
        {
            foreach(var r in hidden) if(r) r.forceRenderingOff=false;
            hidden.Clear();
        }
        else
        {
            foreach(var r in view.transform.parent.GetComponentsInChildren<Renderer>(true))
                if(!r.forceRenderingOff && !r.transform.IsChildOf(wrist))
                {
                    hidden.Add(r);
                    r.forceRenderingOff=true;
                }
        }
    }

    void PoseWrist(float height,float depth,float x,float y)
    {
        float lift=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.025f,.78f,progress));
        float turn=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.12f,.84f,progress));
        float arc=4*lift*(1-lift);
        wrist.localPosition=new(height*(x-.51f*(1-lift)-.045f*arc),
            height*(y-.52f*(1-lift)+.046f*arc),depth);
        wrist.localRotation=Quaternion.Euler(-8+6*arc,-4-8*arc,5+37*(1-turn));
    }
}
