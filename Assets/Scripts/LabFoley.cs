using UnityEngine;

// A small pool keeps the previous footfall's reflected energy alive during the
// next step. The tread mixes live in ControlAudio alongside the knife cues.
[RequireComponent(typeof(Rigidbody))]
public sealed class LabFoley : MonoBehaviour
{
    public enum Cue { Walk,Run,Slide,Land,Arc,Shift,Pull,Clamp,Heat,Burn,Slow,Release,Settle }
    const int Steps=5;
    static LabFoley listener;
    readonly AudioSource[] voices=new AudioSource[10];
    readonly AudioClip[,,] bank=new AudioClip[(int)Cue.Settle+1,Steps,2];
    AudioSource glide,air;
    AudioClip glideBay,glideHall;
    float slideSpeed;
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
                IsStep(cue) || cue==Cue.Shift || cue==Cue.Slide || cue==Cue.Settle
                    ?"ControlAudio/"+name:"Foley/"+name;
            var clip=Resources.Load<AudioClip>(path);
            if(clip) bank[(int)cue,variant,space]=clip;
            else Debug.LogError("Missing player cue "+name);
        }
        for(int i=0;i<voices.Length;i++) voices[i]=Voice(false);
        glide=Voice(true);
        air=Voice(true);
        glideBay=Resources.Load<AudioClip>("ControlAudio/GlideBay");
        glideHall=Resources.Load<AudioClip>("ControlAudio/GlideHall");
        air.clip=Resources.Load<AudioClip>("ControlAudio/SlideAir");
        if(!glideBay || !glideHall || !air.clip) Debug.LogError("Missing slide loop");
    }

    AudioSource Voice(bool loop)
    {
        var source=gameObject.AddComponent<AudioSource>();
        source.playOnAwake=false;
        source.loop=loop;
        source.spatialBlend=0;
        source.bypassReverbZones=true;
        if(loop)
        {
            source.outputAudioMixerGroup=audioRig.Group(TransferAudio.Bus.Movement);
            source.volume=0;
            source.priority=135;
        }
        return source;
    }

    // Stride supplies ground contact once per movement update. If movement
    // pauses or the controller is disabled, the loops also release.
    void LateUpdate()
    {
        float speed=slideSpeed;
        slideSpeed=0;
        if(speed<=0 && !glide.isPlaying) return;
        float t=Mathf.InverseLerp(3,19,speed);
        if(speed>0 && !glide.isPlaying)
        {
            if(Time.time>=nextProbe) Probe();
            glide.clip=Hall?glideHall:glideBay;
            if(!glide.clip || !air.clip) return;
            StartLoop(glide,.78f+.34f*t);
            StartLoop(air,.91f+.16f*t);
        }
        float dt=Time.captureFramerate>0?1f/Time.captureFramerate:Time.unscaledDeltaTime;
        float weight=1-Mathf.Exp(-dt*32);
        if(speed>0)
        {
            glide.pitch=Mathf.Lerp(glide.pitch,.78f+.34f*t,weight);
            air.pitch=Mathf.Lerp(air.pitch,.91f+.16f*t,weight);
        }
        float contact=Mathf.InverseLerp(.35f,4,speed);
        glide.volume=Mathf.MoveTowards(glide.volume,contact*(.32f+.29f*t),dt*11);
        air.volume=Mathf.MoveTowards(air.volume,.56f*t*t,dt*10);
        if(speed<=0 && glide.volume==0 && air.volume==0) StopSlide();
    }

    void StartLoop(AudioSource source,float pitch)
    {
        source.pitch=pitch;
        source.timeSamples=random.Next(source.clip.samples);
        source.Play();
    }

    void StopSlide()
    {
        glide.Stop();
        air.Stop();
        glide.volume=air.volume=slideSpeed=0;
    }

    void OnDisable() { if(glide && air) StopSlide(); }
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
            step || cue==Cue.Land || cue==Cue.Slide || cue==Cue.Settle?TransferAudio.Bus.Movement:TransferAudio.Bus.Weapons;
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
        if(sliding && grounded && !body.isKinematic && speed>.35f) slideSpeed=speed;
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
