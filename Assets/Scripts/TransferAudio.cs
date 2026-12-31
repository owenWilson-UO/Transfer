using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.SceneManagement;

// Scene-independent so the start interlock can ring into the next scene.
public sealed class TransferAudio : MonoBehaviour
{
    public enum Bus { Master, Music, Interface, Ambience, Movement, Weapons, Teleportation, EnvironmentalEffects }
    static TransferAudio instance;
    public static TransferAudio Current {
        get {
            if (!instance && Application.isPlaying)
                instance=new GameObject("Transfer Audio").AddComponent<TransferAudio>();
            return instance;
        }
    }
    static readonly string[] names={"Master","Music","Interface","Ambience","Movement","Weapons","Teleportation","Environmental effects"};
    readonly AudioMixerGroup[] groups=new AudioMixerGroup[names.Length];
    readonly Dictionary<string,AudioClip> clips=new();
    readonly System.Random random=new();
    readonly AudioSource[] controls=new AudioSource[3];
    AudioSource hover, travel, start, room, vent, score, activity, flame, keyboard;
    readonly AudioClip[] taps=new AudioClip[4];
    AudioClip mouseClick;
    AudioMixer mixer;
    AudioMixerSnapshot normal, shift;
    MainMenuManager menu;
    IgnitionThrowable ignition;
    TransferThrowable blade;
    int nextControl,hoverIndex,selectIndex;
    readonly AudioSource[,] channel=new AudioSource[2,4];
    readonly int[] nextChannel=new int[2];
    static readonly string[] electric={"Converge","Condense","Catch","Flip","Catch","Electrical","ArcHold","Converge","Electrical"};
    static readonly string[] thermal={"SparkTip","Kindle","Cinders","Crucible","SparkTip","Fracture","Ignition","FireCast","Cinders"};
    static readonly float[] gains={.54f,.48f,.29f,.61f,.63f,.19f,.36f,.4f,.5f};
    AudioSource pulse,charge,fireCast,embers;
    public int FireCasts {get;private set;}
    float intensity;
    // Offline capture advances simulated time independently of editor wall time.
    static float Clock=>Time.captureFramerate>0?Time.time:Time.unscaledTime;
    static float Delta=>Time.captureFramerate>0?Time.deltaTime:Time.unscaledDeltaTime;
    bool leaving,ducked;
    float nextActivity,hoverAfter,restore,scoreIntensity=1;
    public bool InMenu => menu && !leaving;
    public bool FlameActive => flame && flame.isPlaying && flame.volume>.001f;
    public int Rolls {get;private set;}
    public int Catches {get;private set;}
    public int Shifts {get;private set;}
    public int Hovers {get;private set;}
    public int KeyPresses {get;private set;}
    public int MouseClicks {get;private set;}
    public int Launches {get;private set;}
    internal AudioSource WristConfirmation {get;private set;}
    AudioSource shutdown;
    readonly Dictionary<AbilityFX.Effect,(AudioSource dock,AudioSource hand)> modules=new();
    VisorFailure visor;

    void Awake()
    {
        instance=this;
        DontDestroyOnLoad(gameObject);
        mixer=Resources.Load<AudioMixer>("TransferMix");
        for(int i=0;i<names.Length;i++)
            groups[i]=System.Array.Find(mixer.FindMatchingGroups(names[i]),g=>g.name==names[i]);
        normal=mixer.FindSnapshot("Normal");
        shift=mixer.FindSnapshot("Shift");
        hover=Voice(Bus.Interface);
        WristConfirmation=Voice(Bus.Interface);
        WristConfirmation.volume=.36f;
        shutdown=Voice(Bus.EnvironmentalEffects);
        shutdown.priority=72;
        shutdown.clip=Get("SuitFailure");
        visor=gameObject.AddComponent<VisorFailure>();
        keyboard=Voice(Bus.EnvironmentalEffects);
        keyboard.panStereo=.24f;
        for(int i=0;i<controls.Length;i++) controls[i]=Voice(Bus.Interface);
        travel=Voice(Bus.Interface);
        start=Voice(Bus.Interface);
        room=Voice(Bus.Ambience);
        vent=Voice(Bus.Ambience);
        score=Voice(Bus.Music);
        flame=Voice(Bus.Weapons);
        charge=Voice(Bus.Weapons);
        fireCast=Voice(Bus.Weapons);
        embers=Voice(Bus.Weapons);
        for(int i=0;i<2;i++) for(int j=0;j<4;j++) channel[i,j]=Voice(Bus.Weapons);
        activity=Voice(Bus.EnvironmentalEffects);
        activity.spatialBlend=.78f;
        activity.minDistance=3;
        activity.maxDistance=24;
        activity.dopplerLevel=0;
        SceneManager.sceneLoaded+=Loaded;
    }
    void OnDestroy()
    {
        SceneManager.sceneLoaded-=Loaded;
        if(instance==this) instance=null;
    }
    void Loaded(Scene scene, LoadSceneMode mode)
    {
        if(mode!=LoadSceneMode.Single) return;
        // Short confirmations and power loss can outlast an immediate reload.
        foreach(var v in GetComponentsInChildren<AudioSource>())
            if(v!=start && v!=WristConfirmation && v!=shutdown) v.Stop();
        normal.TransitionTo(.02f);
        ducked=false;
        menu=null;
        blade=null;
        ignition=null;
    }
    void Start()
    {
        for(int i=0;i<names.Length;i++) Apply((Bus)i,Level((Bus)i));
    }
    static string Parameter(Bus bus)=>names[(int)bus].Replace(" ","")+"Gain";
    public static float Level(Bus bus)=>PlayerPrefs.GetFloat("Transfer.Audio."+bus,bus==Bus.Master?.79f:1f);
    void Apply(Bus bus,float value)=>mixer.SetFloat(Parameter(bus),value<=.0001f?-80:20*Mathf.Log10(value));
    public static void SetLevel(Bus bus,float value)
    {
        value=Mathf.Clamp01(value);
        PlayerPrefs.SetFloat("Transfer.Audio."+bus,value);
        if(instance) instance.Apply(bus,value);
    }
    public AudioMixerGroup Group(Bus bus)=>groups[(int)bus];
    AudioSource Voice(Bus bus)
    {
        var t=new GameObject(bus.ToString()).transform;
        t.SetParent(transform,false);
        var v=t.gameObject.AddComponent<AudioSource>();
        v.playOnAwake=false;
        // Keep the close mix (including the music and UI) out of the lab acoustics.
        v.bypassReverbZones=true;
        v.outputAudioMixerGroup=Group(bus);
        v.priority=bus==Bus.Interface?72:128;
        return v;
    }
    AudioClip Get(string key)
    {
        if(!clips.TryGetValue(key,out var clip)){
            clip=Resources.Load<AudioClip>("ControlAudio/"+key);
            if(!clip) Debug.LogError("Missing Transfer audio "+key);
            clips[key]=clip;
        }
        return clip;
    }
    void Play(AudioSource v,string key,float gain,float pan=0,float jitter=0)
    {
        v.clip=Get(key);
        v.panStereo=pan;
        v.volume=gain;
        v.pitch=1+jitter*((float)random.NextDouble()*2-1);
        v.Play();
    }
    void Bed(AudioSource v,string key,float pan=0)
    {
        v.clip=Get(key);
        v.loop=true;
        v.panStereo=pan;
        v.volume=0;
        v.Play();
    }
    static void Fade(AudioSource v,float target,float rate)
    {
        v.volume=Mathf.MoveTowards(v.volume,target,rate*Delta);
        if(target==0 && v.volume==0 && v.isPlaying) v.Stop();
    }
    public void Enter(MainMenuManager owner)
    {
        menu=owner;
        leaving=false;
        hoverAfter=Clock+.25f;
        owner.speaker.outputAudioMixerGroup=Group(Bus.EnvironmentalEffects);
        Bed(room,"Facility");
        Bed(vent,"Ventilation",.14f);
        Bed(score,"InsideGlass");
        taps[0]=Get("KeyA");
        taps[1]=Get("KeyB");
        taps[2]=Get("KeyC");
        taps[3]=Get("KeySpace");
        mouseClick=Get("MouseClick");
        scoreIntensity=1;
        nextActivity=Clock+5;
    }
    public void KeyDown(int digit,int stroke)
    {
        if(!InMenu || menu.home.alpha<=0 || menu.opening.enabled) return;
        int clip=digit==8?3:(digit+stroke)%3;
        float gain=digit==8?.155f:.105f+.012f*((digit*3+stroke)%4);
        keyboard.PlayOneShot(taps[clip],gain*menu.home.alpha);
        KeyPresses++;
    }
    public void MouseDown()
    {
        if(!InMenu || menu.home.alpha<=0 || menu.opening.enabled) return;
        keyboard.PlayOneShot(mouseClick,.16f*menu.home.alpha);
        MouseClicks++;
    }
    public void SuitFailure()
    {
        // Several overlapping triggers can report the same fall.
        if(blade && blade.cam) visor.CutPower(blade.cam.GetComponent<Camera>());
        if(shutdown.isPlaying) return;
        shutdown.volume=.36f;
        shutdown.Play();
    }

    public void Hover()
    {
        if(!InMenu || hover.isPlaying || Clock<hoverAfter) return;
        hoverIndex=(hoverIndex+random.Next(1,3))%3;
        Play(hover,"Hover"+(char)('A'+hoverIndex),.57f,0,.028f);
        hoverAfter=Clock+.125f;
        Hovers++;
    }
    public void Select(bool back=false)
    {
        hover.Stop();
        hoverAfter=Clock+.16f;
        var v=controls[nextControl];
        nextControl=(nextControl+1)%controls.Length;
        // The heavier double contact is reserved for the carriage. Cycle the
        // other two switch mechanisms during repeated terminal navigation.
        Play(v,back?"Back":selectIndex==0?"SelectA":"SelectC",.72f,0,.024f);
        if(!back) selectIndex=1-selectIndex;
    }
    public void Pan(bool forward)
    {
        Select(!forward);
        scoreIntensity=forward?.68f:1;
        if(forward) Play(travel,"Traverse",.48f);
        else travel.Stop();
    }
    public void Launch()
    {
        leaving=true;
        hover.Stop();
        activity.Stop();
        Play(start,"Start",.75f);
        Launches++;
    }
    public void Equip(TransferThrowable tool)
    {
        blade=tool;
        PrepareModule(AbilityFX.Effect.Transfer);
        PrepareModule(AbilityFX.Effect.Ignition);
        PrepareModule(AbilityFX.Effect.Psylink);
        foreach(var key in electric) Get(key);
        foreach(var key in thermal) Get(key);
        foreach(var key in new[]{"Timber","FlareHit","Splinter","Buckle","Char"}) Get(key);
        ignition=tool.GetComponent<IgnitionThrowable>();
        // Prefab fire emitters would otherwise double the held flame.
        foreach(var v in tool.transform.root.GetComponentsInChildren<AudioSource>(true))
            if(v.clip && v.clip.name.StartsWith("SFX_Fire") && v.loop){
                v.Stop();
                v.playOnAwake=false;
                v.enabled=false;
            }
    }
    // Each dock can issue once. Separate voices let several elevator
    // unlocks overlap without cutting off an earlier module's decay.
    (AudioSource dock,AudioSource hand) PrepareModule(AbilityFX.Effect kind)
    {
        if(modules.TryGetValue(kind,out var pair)) return pair;
        var dock=Voice(Bus.Weapons);
        dock.clip=Get("Dock"+kind+"Release");
        dock.spatialBlend=.6f;
        dock.minDistance=2.5f;
        dock.maxDistance=14;
        dock.dopplerLevel=0;
        dock.volume=.38f;
        var hand=Voice(Bus.Weapons);
        hand.clip=Get("Dock"+kind+"Seat");
        hand.panStereo=kind==AbilityFX.Effect.Transfer?.21f:-.21f;
        hand.volume=.4f;
        return modules[kind]=(dock,hand);
    }
    internal void ReleaseModule(AbilityFX.Effect kind,Vector3 point)
    {
        var source=PrepareModule(kind).dock;
        source.transform.position=point;
        source.Play();
    }
    internal void SeatModule(AbilityFX.Effect kind,float delay=0)
    {
        var source=PrepareModule(kind).hand;
        if(delay>0) source.PlayDelayed(delay);
        else source.Play();
    }

    // Future zones can supply aligned exports. Never derive pseudo-stems from
    // the stereo menu master. Silent layers stay in phase on the DSP clock.
    public void PlayAdaptiveScore(AudioClip bed, AudioClip detail)
    {
        if(!bed || !detail || bed.frequency!=detail.frequency || bed.samples!=detail.samples)
            throw new System.ArgumentException("Supply two sample-aligned music loops.");
        if(!pulse) pulse=Voice(Bus.Music);
        double at=AudioSettings.dspTime+.2;
        foreach(var v in new[]{score,pulse})
        {
            v.Stop();
            v.clip=v==score?bed:detail;
            v.volume=0;
            v.loop=true;
            v.PlayScheduled(at);
        }
        intensity=0;
    }
    public void SetIntensity(float amount)=>intensity=Mathf.Clamp01(amount);
    // Contact and collapse originate at the obstacle, not inside the helmet.
    public AudioSource BurnVoice(GameObject emitter,string key,float gain)
    {
        var voice=emitter.AddComponent<AudioSource>();
        voice.playOnAwake=false;
        voice.outputAudioMixerGroup=Group(Bus.EnvironmentalEffects);
        voice.spatialBlend=.94f;
        voice.rolloffMode=AudioRolloffMode.Linear;
        voice.minDistance=4;
        voice.maxDistance=29;
        voice.dopplerLevel=0;
        Play(voice,key,gain);
        return voice;
    }
    static readonly float[] fireGains={.72f,.42f,.42f,.58f,.36f,.41f,.42f,.73f,.58f};
    public void Channel(bool arc,int cue)
    {
        var keys=arc?electric:thermal;
        float pan=arc?.22f:-.25f;
        if(cue==6)
        {
            Bed(arc?charge:flame,keys[cue],pan);
            return;
        }
        // A committed cast outlives the hand's recovery. Cancelling a
        // wind-up still stops its voices and ready loop immediately.
        if(!arc && cue>=7)
        {
            if(cue==7) FireCasts++;
            Play(cue==7?fireCast:embers,keys[cue],fireGains[cue],pan,.035f);
            return;
        }
        if(arc && cue==3) Rolls++;
        if(arc && cue==4) Catches++;
        int hand=arc?1:0;
        var source=channel[hand,nextChannel[hand]];
        nextChannel[hand]=(nextChannel[hand]+1)%4;
        Play(source,keys[cue],arc?gains[cue]:fireGains[cue],pan,.045f);
        if(arc && cue==2) source.pitch*=1.45f;
    }

    public void StopChannel(bool arc)
    {
        var loop=arc?charge:flame;
        if(loop && loop.isPlaying) loop.Stop();
        for(int i=0;i<4;i++)
        {
            var v=channel[arc?1:0,i];
            if(v && v.isPlaying) v.Stop();
        }
    }

    public void Displace()
    {
        shift.TransitionTo(.032f);
        restore=Clock+.2f;
        ducked=true;
        Shifts++;
    }
    void Update()
    {
        bool on=InMenu;
        float rate=on?.48f:3.2f;
        if(pulse && pulse.isPlaying && !on && blade)
        {
            score.volume=Mathf.MoveTowards(score.volume,.42f,.36f*Delta);
            pulse.volume=Mathf.MoveTowards(pulse.volume,.34f*intensity,.28f*Delta);
        }
        else Fade(score,on?.44f*scoreIntensity:0,rate);
        Fade(room,on?.45f:0,rate);
        Fade(vent,on?.25f:0,rate);
        if(on && Clock>=nextActivity)
        {
            var view=menu.view.transform;
            bool left=random.Next(2)==0;
            activity.transform.position=view.position+view.forward*4+view.right*(left?-3.7f:3.7f);
            Play(activity,left?"Valve":"Rail",.16f,0,.075f);
            nextActivity=Clock+10+15*(float)random.NextDouble();
        }
        bool running=blade && blade.isActiveAndEnabled && Time.timeScale>0 && !blade.upgradeManagerUI.isPaused;
        bool hot=running && ignition && ignition.BladeReady && ignition.GripModel && ignition.GripModel.gameObject.activeInHierarchy;
        if(charge.isPlaying) charge.volume=Mathf.MoveTowards(charge.volume,running && blade.isPreparingThrow?.34f:0,Delta*2);
        if(flame.isPlaying) flame.volume=Mathf.MoveTowards(flame.volume,hot?.47f:0,Delta*2);
        if(ducked && Clock>=restore){normal.TransitionTo(.26f);ducked=false;}
    }
}
