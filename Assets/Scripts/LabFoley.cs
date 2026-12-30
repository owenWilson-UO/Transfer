using UnityEngine;

// A small pool keeps the previous footfall's reflected energy alive during the
// next step. The tread mixes live in ControlAudio alongside the knife cues.
[RequireComponent(typeof(Rigidbody))]
public sealed class LabFoley : MonoBehaviour
{
    public enum Cue { Walk,Run,Slide,Land,Arc,Shift,Pull,Clamp,Heat,Burn,Slow,Release }
    const int Steps=5;
    static LabFoley listener;
    readonly AudioSource[] voices=new AudioSource[10];
    readonly AudioClip[,,] bank=new AudioClip[(int)Cue.Release+1,Steps,2];
    readonly System.Random random=new System.Random();
    int voice,last=-1,side;
    float nextProbe,phase,airTime,fallSpeed;
    bool moving;
    Rigidbody body;
    TransferAudio audioRig;
    // A full arm cycle spans two alternating footfalls.
    public bool Stepping => moving;
    public float StrideAngle => (phase+side)*Mathf.PI;
    public bool Hall {get;private set;}
    public int Played {get;private set;}
    public Cue LastCue {get;private set;}
    public bool Has(Cue cue) => (playedMask & (1<<(int)cue))!=0;
    int playedMask;

    void Awake()
    {
        body=GetComponent<Rigidbody>();
        listener=this;
        audioRig=TransferAudio.Current;
        if(TryGetComponent<TransferThrowable>(out var blade)) audioRig.Equip(blade);
        foreach(Cue cue in System.Enum.GetValues(typeof(Cue)))
        for(int variant=0;variant<(IsStep(cue)?Steps:1);variant++)
        for(int space=0;space<2;space++)
        {
            string name=cue.ToString()+(IsStep(cue)?variant.ToString():"")+(space==1?"Hall":"Bay");
            var path=cue==Cue.Arc?"ControlAudio/Cast":
                IsStep(cue) || cue==Cue.Shift?"ControlAudio/"+name:"Foley/"+name;
            var clip=Resources.Load<AudioClip>(path);
            if(clip) bank[(int)cue,variant,space]=clip;
            else Debug.LogError("Missing player cue "+name);
        }
        for(int i=0;i<voices.Length;i++)
        {
            var source=gameObject.AddComponent<AudioSource>();
            source.playOnAwake=false;
            source.loop=false;
            source.spatialBlend=0;
            source.bypassReverbZones=true;
            voices[i]=source;
        }
    }

    void OnDestroy() { if(listener==this) listener=null; }

    static bool IsStep(Cue cue) => cue==Cue.Walk || cue==Cue.Run;
    public static void Emit(Cue cue,float gain=1)
    {
        if(listener) listener.Play(cue,gain);
    }

    // Estimate the smaller horizontal span to distinguish long narrow runs from
    // open basins. Don't let trigger volumes or the player's body define a room.
    float Distance(Vector3 direction)
    {
        if(Physics.Raycast(body.worldCenterOfMass,direction,out var hit,12,
            Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore) && hit.rigidbody!=body)
            return hit.distance;
        return 12;
    }

    void Probe()
    {
        float width=Distance(Vector3.right)+Distance(Vector3.left);
        float depth=Distance(Vector3.forward)+Distance(Vector3.back);
        float span=Mathf.Min(width,depth);
        Hall=span>(Hall?8.1f:9.2f) || (span>5.5f && Distance(Vector3.up)>5.6f);
        nextProbe=Time.time+.18f;
    }

    void Play(Cue cue,float gain)
    {
        if(Time.time>=nextProbe || cue==Cue.Shift) Probe();
        bool step=IsStep(cue);
        int index=0;
        if(step)
        {
            index=random.Next(0,last<0?Steps:Steps-1);
            if(last>=0 && index>=last) index++;
            last=index;
            side=1-side;
        }
        var clip=bank[(int)cue,index,Hall?1:0];
        if(!clip) return;
        var src=voices[voice];
        voice=(voice+1)%voices.Length;
        var bus=cue==Cue.Shift?TransferAudio.Bus.Teleportation:
            step || cue==Cue.Land || cue==Cue.Slide?TransferAudio.Bus.Movement:TransferAudio.Bus.Weapons;
        src.outputAudioMixerGroup=audioRig.Group(bus);
        src.priority=cue==Cue.Shift?24:step?155:80;
        if(cue==Cue.Shift){ audioRig.Displace(); gain*=.9f; }
        if(cue==Cue.Arc) gain*=.87f;
        src.clip=clip;
        src.pitch=step?.967f+(float)random.NextDouble()*.066f:1;
        src.panStereo=step?(side==0?-.12f:.12f):cue==Cue.Arc?.14f:0;
        src.volume=Mathf.Clamp01(gain);
        src.Play();
        LastCue=cue;
        playedMask|=1<<(int)cue;
        Played++;
    }

    public void Stride(bool grounded,bool sprint,bool sliding,bool crouched,bool hasInput)
    {
        if(Time.deltaTime<=0) return;
        var v=body.linearVelocity;
        bool wall=!body.useGravity && !body.isKinematic;
        if(!grounded && !wall)
        {
            airTime+=Time.deltaTime;
            fallSpeed=Mathf.Max(fallSpeed,-v.y);
        }
        else
        {
            if(grounded && !sliding && airTime>.17f && fallSpeed>3.1f)
            {
                Play(Cue.Land,Mathf.Clamp(fallSpeed*.073f,.42f,.91f));
                phase=0;
                moving=true;
            }
            airTime=fallSpeed=0;
        }
        float speed=Mathf.Sqrt(v.x*v.x+v.z*v.z);
        if(!(grounded || wall) || !hasInput || speed<.52f || sliding || crouched)
        {
            moving=false;
            return;
        }
        if(!moving) phase=1;
        moving=true;
        float rate=Mathf.Lerp(1.66f,3.97f,Mathf.InverseLerp(1.5f,12,speed));
        phase+=Time.deltaTime*rate;
        if(phase>=1)
        {
            phase%=1;
            Play((sprint || wall || speed>7)?Cue.Run:Cue.Walk,wall?.76f:.84f);
        }
    }
}
