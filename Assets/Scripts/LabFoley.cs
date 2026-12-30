using UnityEngine;

// A small pool keeps the previous footfall's reflected energy alive during the
// next step. The tread mixes live in ControlAudio alongside the knife cues.
[RequireComponent(typeof(Rigidbody))]
[DefaultExecutionOrder(150)] // after the hands (90) and Unit 07 leg solve (120)
public sealed class LabFoley : MonoBehaviour
{
    public enum Cue { Walk,Run,Slide,Land,Arc,Shift,Pull,Clamp,Heat,Burn,Slow,Release,Settle,Takeoff }
    const int Steps=5,JumpTakes=3;
    // Leave room for weapon and traversal cues without changing player preferences.
    const float MovementTrim=.43f;
    const int FloorTakes=3;
    const int FloorCount=(int)FootstepSurface.Kind.Rubber+1;
    readonly AudioClip[,] responses=new AudioClip[FloorCount,FloorTakes];
    readonly int[] lastResponse=new int[FloorCount];
    public FootstepSurface.Kind LastSurface {get;private set;}
    static LabFoley listener;
    readonly AudioSource[] voices=new AudioSource[6];
    readonly AudioSource[] contacts=new AudioSource[5];
    int contactIndex;
    Transform field,view;
    WallRun wallRun;
    JointFoley joints;
    LabSoundscape lab;
    AudioReverbZone room;
    float size,enclosure,targetSize,targetEnclosure,firstReturn;
    readonly AudioClip[,,] bank=new AudioClip[(int)Cue.Takeoff+1,Steps,2];
    AudioSource glide,air;
    AudioClip glideBay,glideHall;
    float slideSpeed;
    readonly System.Random random=new System.Random();
    int voice,lastStep=-1,lastPush=-1,lastLanding=-1,side;
    float pushedAt=-1,steppedAt=-1;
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

    // Listen on the runner so a discarded knife cannot sound like a death.
    void OnTriggerEnter(Collider other)
    {
        if(other.TryGetComponent<DeathHandler>(out var hazard) && hazard.isActiveAndEnabled)
            audioRig.SuitFailure();
    }

    void Awake()
    {
        body=GetComponent<Rigidbody>();
        listener=this;
        audioRig=TransferAudio.Current;
        if(TryGetComponent<TransferThrowable>(out var blade))
        {
            audioRig.Equip(blade);
            view=blade.cam;
        }
        wallRun=GetComponent<WallRun>();
        foreach(Cue cue in System.Enum.GetValues(typeof(Cue)))
        for(int variant=0;variant<Variations(cue);variant++)
        for(int space=0;space<2;space++)
        {
            string name=cue.ToString()+(Variations(cue)>1?variant.ToString():"")+(space==1?"Hall":"Bay");
            var path=cue==Cue.Arc?"ControlAudio/Cast":
                IsMovement(cue) || cue==Cue.Shift
                    ?"ControlAudio/"+name:"Foley/"+name;
            var clip=Resources.Load<AudioClip>(path);
            if(clip) bank[(int)cue,variant,space]=clip;
            else Debug.LogError("Missing player cue "+name);
        }
        // HardFloor is the original tread, with no extra floor response.
        for(int floor=1;floor<FloorCount;floor++)
        {
            lastResponse[floor]=-1;
            for(int i=0;i<FloorTakes;i++)
            {
                string path="ControlAudio/Floor"+(FootstepSurface.Kind)floor+i;
                responses[floor,i]=Resources.Load<AudioClip>(path);
                if(!responses[floor,i]) Debug.LogError("Missing surface contact "+path);
            }
        }
        for(int i=0;i<voices.Length;i++) voices[i]=Voice(false);
        field=new GameObject("Lab contacts").transform;
        UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(field.gameObject,gameObject.scene);
        for(int i=0;i<contacts.Length;i++)
        {
            var point=new GameObject("Footfall "+i).transform;
            point.SetParent(field,false);
            var foot=contacts[i]=point.gameObject.AddComponent<AudioSource>();
            foot.playOnAwake=false;
            foot.spatialBlend=.93f;
            foot.spread=36;
            foot.minDistance=1.9f;
            foot.maxDistance=16;
            foot.dopplerLevel=0;
            // Bay and hall takes already contain the first short reflections.
            foot.reverbZoneMix=.68f;
        }
        room=gameObject.AddComponent<AudioReverbZone>();
        room.reverbPreset=AudioReverbPreset.User;
        room.minDistance=3;
        room.maxDistance=5;
        room.roomHF=-820;
        room.decayHFRatio=.55f;
        room.reflections=-720;
        room.reverb=-390;
        room.density=95;
        room.diffusion=91;
        glide=Voice(true);
        glide.bypassReverbZones=false;
        glide.spatialBlend=.58f;
        glide.dopplerLevel=0;
        glide.reverbZoneMix=.35f;
        air=Voice(true);
        glideBay=Resources.Load<AudioClip>("ControlAudio/GlideBay");
        glideHall=Resources.Load<AudioClip>("ControlAudio/GlideHall");
        air.clip=Resources.Load<AudioClip>("ControlAudio/SlideAir");
        if(!glideBay || !glideHall || !air.clip) Debug.LogError("Missing slide loop");
    }

    void Start()
    {
        if(view) joints=new JointFoley(transform.root,view,audioRig.Group(TransferAudio.Bus.Movement),random);
        if(view) lab=new LabSoundscape(field,view,audioRig);
        Probe();
        UpdateRoom(1);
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
        if(Time.deltaTime>0)
        {
            if(Time.time>=nextProbe) Probe();
            UpdateRoom(1-Mathf.Exp(-Time.deltaTime*6));
            joints?.Follow(Time.deltaTime);
        }
        else joints?.Stop();
        lab?.Mix(size,enclosure,body.linearVelocity);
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
        glide.volume=Mathf.MoveTowards(glide.volume,MovementTrim*contact*(.32f+.29f*t),MovementTrim*dt*11);
        air.volume=Mathf.MoveTowards(air.volume,MovementTrim*.56f*t*t,MovementTrim*dt*10);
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

    void OnEnable()
    {
        if(room) room.enabled=true;
        lab?.Resume();
    }
    void OnDisable()
    {
        if(glide && air) StopSlide();
        if(room) room.enabled=false;
        foreach(var foot in contacts) if(foot) foot.Stop();
        joints?.Stop();
        lab?.Stop();
    }
    void OnDestroy()
    {
        if(listener==this) listener=null;
        if(field) Destroy(field.gameObject);
        if(room) Destroy(room);
        joints?.Dispose();
    }

    static bool IsStep(Cue cue) => cue==Cue.Walk || cue==Cue.Run;
    static bool IsMovement(Cue cue) => IsStep(cue) || cue==Cue.Takeoff || cue==Cue.Land || cue==Cue.Slide || cue==Cue.Settle;
    static int Variations(Cue cue) => IsStep(cue)?Steps:cue==Cue.Takeoff || cue==Cue.Land?JumpTakes:1;

    int Pick(int count,ref int previous)
    {
        int index=random.Next(previous<0?count:count-1);
        if(previous>=0 && index>=previous) index++;
        previous=index;
        return index;
    }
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
        float east=Distance(Vector3.right),west=Distance(Vector3.left);
        float north=Distance(Vector3.forward),south=Distance(Vector3.back),roof=Distance(Vector3.up);
        float width=east+west,depth=north+south;
        float span=Mathf.Min(width,depth);
        Hall=span>(Hall?8.1f:9.2f) || (span>5.5f && roof>5.6f);
        float nearest=Mathf.Min(Mathf.Min(east,west),Mathf.Min(north,south));
        firstReturn=Mathf.Clamp(2*Mathf.Min(nearest,roof)/343,.005f,.06f);
        targetSize=Mathf.InverseLerp(3,16,.55f*span+.25f*Mathf.Max(width,depth)+.4f*roof);
        // A missing roof and long unobstructed rays let energy escape.
        targetEnclosure=.4f*Boundary(roof)+.15f*(Boundary(east)+Boundary(west)+Boundary(north)+Boundary(south));
        nextProbe=Time.time+.18f;
    }

    static float Boundary(float distance)=>Mathf.InverseLerp(12,8,distance);

    void UpdateRoom(float blend)
    {
        size=Mathf.Lerp(size,targetSize,blend);
        enclosure=Mathf.Lerp(enclosure,targetEnclosure,blend);
        // A corridor can be open at both ends and still have strong returns.
        float escape=1-enclosure;
        room.room=Mathf.RoundToInt(-830-2370*escape*escape);
        room.decayTime=.24f+size*.96f*enclosure;
        room.reflectionsDelay=Mathf.Lerp(room.reflectionsDelay,firstReturn,blend);
        room.reverbDelay=.009f+.022f*size;
    }

    AudioSource Contact(Collider floor,bool step)
    {
        var source=contacts[contactIndex];
        contactIndex=(contactIndex+1)%contacts.Length;
        var right=view?Vector3.ProjectOnPlane(view.right,Vector3.up).normalized:transform.right;
        var origin=body.position+right*(step?(side==0?-.15f:.15f):0);
        var position=origin-Vector3.up;
        if(wallRun && wallRun.ContactSide!=0 && wallRun.ContactCollider==floor)
            position=wallRun.ContactPoint;
        else if(floor && floor.Raycast(new Ray(origin,Vector3.down),out var hit,1.6f))
            position=hit.point;
        source.transform.position=position;
        return source;
    }

    void Play(Cue cue,float gain,Collider contact=null)
    {
        if(Time.time>=nextProbe || cue==Cue.Shift) Probe();
        bool step=IsStep(cue);
        int index=0;
        if(step)
        {
            index=Pick(Steps,ref lastStep);
            steppedAt=Time.time;
            side=1-side;
        }
        else if(cue==Cue.Takeoff)
        {
            index=Pick(JumpTakes,ref lastPush);
            pushedAt=Time.time;
            if(Time.time-steppedAt<.09f) gain*=.68f;
        }
        else if(cue==Cue.Land) index=Pick(JumpTakes,ref lastLanding);
        var clip=bank[(int)cue,index,Hall?1:0];
        if(!clip) return;
        bool movement=IsMovement(cue);
        var src=movement?Contact(contact,step):voices[voice];
        if(!movement) voice=(voice+1)%voices.Length;
        var bus=cue==Cue.Shift?TransferAudio.Bus.Teleportation:
            movement?TransferAudio.Bus.Movement:TransferAudio.Bus.Weapons;
        src.outputAudioMixerGroup=audioRig.Group(bus);
        src.priority=cue==Cue.Shift?24:step?155:80;
        if(cue==Cue.Shift){ audioRig.Displace(); gain*=.9f; }
        if(cue==Cue.Arc) gain*=.87f;
        src.clip=clip;
        src.pitch=step?.967f+(float)random.NextDouble()*.066f:
            cue==Cue.Land?Mathf.Lerp(1.04f,.94f,Mathf.InverseLerp(.44f,.94f,gain)):1;
        src.panStereo=cue==Cue.Arc?.14f:0;
        AudioClip response=null;
        if(step || cue==Cue.Land)
        {
            LastSurface=FootstepSurface.Resolve(contact);
            int floor=(int)LastSurface;
            if(floor>0 && floor<FloorCount)
                response=responses[floor,Pick(FloorTakes,ref lastResponse[floor])];
            if(response) gain*=TreadGain(LastSurface);
        }
        src.volume=Mathf.Clamp01(gain)*(movement?MovementTrim:1);
        src.Play();
        // Share the tread's pan, pitch and bus. The steel joint ring stays
        // in the original room-specific clip at every surface transition.
        if(response) src.PlayOneShot(response,ResponseGain(LastSurface,cue));
        LastCue=cue;
        playedMask|=1<<(int)cue;
        Played++;
    }

    public static float TreadGain(FootstepSurface.Kind floor) =>
        floor==FootstepSurface.Kind.HardFloor?1:floor==FootstepSurface.Kind.Rubber?.8f:.89f;

    public static float ResponseGain(FootstepSurface.Kind floor,Cue cue)
    {
        float level=floor switch
        {
            FootstepSurface.Kind.Steel=>.44f,
            FootstepSurface.Kind.Grate=>.78f,
            FootstepSurface.Kind.Tile=>.7f,
            FootstepSurface.Kind.Glass=>.68f,
            FootstepSurface.Kind.Rubber=>.72f,
            _=>0
        };
        return level*(cue==Cue.Walk?.84f:cue==Cue.Land?1.12f:1);
    }

    public void Stride(bool grounded,bool sprint,bool sliding,bool crouched,bool hasInput,Collider contact=null)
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
            if(grounded && !sliding && Time.time-pushedAt>.09f && airTime>.17f && fallSpeed>3.1f)
            {
                Play(Cue.Land,Mathf.Lerp(.44f,.94f,Mathf.InverseLerp(3.1f,11,fallSpeed)),contact);
                phase=0;
                moving=true;
            }
            airTime=fallSpeed=0;
        }
        float speed=Mathf.Sqrt(v.x*v.x+v.z*v.z);
        if(sliding && grounded && !body.isKinematic && speed>.35f) slideSpeed=speed;
        // The impulse precedes the first airborne physics tick. The toe
        // release already accounts for the last planted foot.
        if(Time.time-pushedAt<.09f || !(grounded || wall) || !hasInput || speed<.52f || sliding || crouched)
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
            Play((sprint || wall || speed>7)?Cue.Run:Cue.Walk,wall?.76f:.84f,contact);
        }
    }
}
