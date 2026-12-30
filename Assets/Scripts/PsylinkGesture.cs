using UnityEngine;
using static UnityEngine.Mathf;

// One hand, three magnetic jaws. The projection is purely visual. The
// PsylinkDetection on the launched body remains the only source of contact.
internal sealed class PsylinkGesture
{
    readonly Transform view, disc, root, socket, distal, proximal;
    readonly Transform[] digits;
    readonly Vector3 closedPosition;
    readonly GripKeys poses;
    readonly AudioSource align, cast, seat, unlock, eject, seal;
    readonly SignalMesh field;
    readonly Light spill;
    PsylinkDetection flight;
    Vector3 target;
    float lift, blend, launched=-10, caught=-10, age, close;
    float intakeAt=-10;
    internal const float SeatAt=.795f;
    internal const float SeatedSize=.152f;
    float phase, demoUntil, aperture, castAperture, nextUnlock, nextEject;
    bool aiming, visible, quickCast, connected;
    const float OpenAt=.245f, PopAt=.465f, Ready=1.075f;

    public PsylinkGesture(Transform camera,Transform wrist)
    {
        view=camera;
        root=new GameObject("Psylink field").transform;
        root.SetParent(camera,false);
        disc=Object.Instantiate(Resources.Load<GameObject>("LabPsylink"),root,false).transform;
        disc.GetComponent<Renderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        disc.gameObject.SetActive(false);
        // The hardware is part of this test unit even before the first load.
        // Cancel the FBX rig's centimetre scale once, preserving wrist rotation.
        socket=Object.Instantiate(Resources.Load<GameObject>("PsySocket"),wrist,false).transform;
        float scale=1f/Abs(wrist.lossyScale.x);
        closedPosition=new Vector3(.003f,.054f,.0215f)*scale;
        socket.localPosition=closedPosition;
        socket.localScale=Vector3.one*scale;
        socket.localRotation=Quaternion.identity;
        distal=socket.Find("Distal");
        proximal=socket.Find("Proximal");
        foreach(var part in socket.GetComponentsInChildren<Renderer>())
        {
            part.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            part.gameObject.layer=wrist.gameObject.layer;
        }
        field=new SignalMesh(root);
        spill=new GameObject("Grasp light").AddComponent<Light>();
        spill.transform.SetParent(root,false);
        spill.color=new Color(.57f,.12f,1);
        spill.range=.39f;
        spill.shadows=LightShadows.None;
        spill.enabled=false;
        poses=Resources.Load<GripKeys>("ChannelHands");
        digits=new Transform[poses.bones.Length];
        foreach(var bone in wrist.GetComponentsInChildren<Transform>(true))
        {
            int j=System.Array.IndexOf(poses.bones,bone.name);
            if(j>0) digits[j]=bone;
        }
        unlock=Voice("PsyUnlock",.69f,-.31f);
        eject=Voice("PsyLift",.67f,-.26f);
        seal=Voice("PsySeal",.61f,-.32f);
        align=Voice("PsyAlign",.57f,-.26f);
        cast=Voice("PsyCast",.74f,-.15f);
        seat=Voice("PsySeat",.66f,0);
    }

    AudioSource Voice(string clip,float gain,float pan)
    {
        var source=root.gameObject.AddComponent<AudioSource>();
        source.playOnAwake=false;
        source.clip=Resources.Load<AudioClip>("PsylinkAudio/"+clip);
        source.outputAudioMixerGroup=TransferAudio.Current.Group(TransferAudio.Bus.Weapons);
        source.panStereo=pan;
        source.volume=gain;
        return source;
    }

    public void Clear()
    {
        aiming=false;
        intakeAt=-10;
        lift=blend=phase=demoUntil=nextUnlock=nextEject=0;
        Doors(0);
        launched=caught=-10;
        flight=null;
        if(!root) return;
        StopReveal(); cast.Stop(); seat.Stop();
        Hide();
    }

    void Hide()
    {
        connected=false;
        if(!visible) return;
        visible=false;
        disc.gameObject.SetActive(false);
        spill.enabled=false;
        field.Begin(view);
        field.End();
    }

    public void Dispose()
    {
        field.Dispose();
        if(socket) Object.Destroy(socket.gameObject);
        if(root) Object.Destroy(root.gameObject);
    }

    // The first pickup demonstrates the new load even away from a target.
    // No synthetic target or gameplay projectile is created for the demo.
    public Vector3 Inlet=>socket.position+socket.forward*.008f;
    internal Vector3 Normal=>socket.forward;
    internal Quaternion SeatedRotation=>socket.rotation*Quaternion.Euler(0,180,124-Time.time*48);
    internal bool Installing=>Time.time-intakeAt<1.28f;
    bool Docking=>Time.time-intakeAt<SeatAt;

    internal void BeginIntake()
    {
        intakeAt=Time.time;
        phase=0;
        connected=false;
    }

    public void Load()=>demoUntil=Docking?intakeAt+SeatAt+1.02f:Time.time+1.28f;

    public void Aim(bool ready,Vector3 point,bool loaded)
    {
        if(!loaded) demoUntil=0;
        aiming=ready;
        if(ready) target=point;
    }

    public void Launch(PsylinkDetection body)
    {
        aiming=false;
        demoUntil=0;
        intakeAt=-10;
        castAperture=aperture;
        launched=Time.time;
        caught=-10;
        flight=body;
        // A tap bypasses the lid animation. Project the small bearing straight
        // out of the socket through a brief field pulse on the input frame.
        quickCast=!disc.gameObject.activeSelf;
        if(quickCast)
        {
            disc.position=socket.position+socket.forward*.021f;
            disc.localRotation=Quaternion.Euler(14,-17,0);
        }
        body.FromProjection(this,disc.position,disc.rotation,quickCast?.172f:disc.localScale.x);
        StopReveal();
        if(castAperture>.35f) seal.Play();
        cast.Play();
        disc.gameObject.SetActive(false);
    }

    public void Contact(PsylinkDetection body)
    {
        if(body!=flight) return;
        caught=Time.time;
        seat.Play();
    }

    static float Ease(float a,float b,float v)=>SmoothStep(0,1,InverseLerp(a,b,v));
    static Vector3 Rest=>new(-.217f,-.038f,.481f);

    void StopReveal()
    {
        unlock.Stop(); eject.Stop(); seal.Stop(); align.Stop();
    }

    void Doors(float value)
    {
        if(!socket) return;
        aperture=value;
        // Flush when the glove closes. The carrier lifts to clear the skin
        // before either cover pivots, including during reverse playback.
        socket.localPosition=closedPosition+Vector3.forward*(.0075f*socket.localScale.x*blend);
        distal.localRotation=Quaternion.AngleAxis(-97*value,Vector3.right);
        proximal.localRotation=Quaternion.AngleAxis(97*value,Vector3.right);
    }

    // Reversing the same clock puts an unused disc back under the hatches.
    // Trigger audio on crossing, never by testing for a particular frame.
    void Advance(bool present,float limit=Ready)
    {
        float before=phase;
        phase=MoveTowards(phase,present?limit:0,Time.deltaTime*(present?1:2.8f));
        if(before==phase) return;
        // Stagger the initial pickup only. A completed grip releases as a unit.
        if(phase>=.792f) connected=true;
        else if(phase<=.591f) connected=false;
        if(!present)
        {
            if(before>=PopAt && phase<PopAt) { align.Stop(); eject.Stop(); }
            if(before>=.37f && phase<.37f) { unlock.Stop(); seal.Play(); }
            return;
        }
        if(before<OpenAt && phase>=OpenAt && Time.time>=nextUnlock)
        {
            unlock.Play();
            nextUnlock=Time.time+.48f;
        }
        if(before<PopAt && phase>=PopAt && Time.time>=nextEject)
        {
            eject.Play();
            nextEject=Time.time+.43f;
        }
        if(before<.59f && phase>=.59f) seal.Play();
        if(before<.623f && phase>=.623f && !align.isPlaying) align.Play();
    }

    // Applied before the shared two-bone arm solve. Push the open palm out,
    // then close around the weight of the platform only on confirmed contact.
    public void Pose(ref Vector3 p,ref Quaternion rotation,ref float extension,ref float support,bool occupied)
    {
        age=Time.time-launched;
        bool push=age<.41f && !occupied;
        bool presenting=aiming || Time.time<demoUntil;
        bool casting=age<.61f;
        if(casting && !occupied)
        {
            if(!push) phase=0;
            lift=MoveTowards(lift,push?1:0,Time.deltaTime/(push?.116f:.19f));
        }
        else if(!occupied)
        {
            // Open on approach, hold both doors clear until the station
            // model seats. Continue the existing eject from the same pose.
            if(Docking) Advance(true,.41f);
            else Advance(presenting);
            lift=Clamp01(phase/.246f);
        }
        blend=Ease(0,1,lift);
        if(occupied)
        {
            // Ignition snapshots the previous wrist on the transition frame.
            // Its own handoff controls the wrist while the knuckles relax.
            if(phase>0 || age<.61f) StopReveal();
            intakeAt=-10;
            phase=demoUntil=lift=blend=0;
            Doors(0);
            aiming=false;
            launched=caught=-10;
            Hide();
            return;
        }
        if(blend==0)
        {
            phase=0;
            if(visible || aperture>0) Doors(0);
            Hide();
            return;
        }
        Doors(casting?castAperture*(1-Ease(.001f,.096f,age)):
            Ease(OpenAt,.41f,phase)*(1-Ease(.592f,.714f,phase)));
        float tug=Time.time-caught;
        close=Ease(.005f,.147f,tug)*(1-Ease(.213f,.375f,tug));
        float reach=Ease(.018f,.142f,age)*(1-Ease(.248f,.52f,age));
        float draw=Sin(PI*Ease(0,.092f,age));
        float pulse=Sin(Time.time*3);
        var hand=new Vector3(-.38f,-.236f+.004f*pulse,.401f);
        // Cup the cartridge toward the lens, then roll the wrist back to
        // the original three-jaw grasp as the last filament attaches.
        float present=Presentation;
        float kick=Sin(PI*Ease(PopAt,.631f,phase))*present;
        float settle=Ease(.17f,.46f,phase);
        var cup=new Vector3(-.245f+.006f*settle,-.16f+.005f*settle-.012f*kick,.315f+.006f*kick);
        hand=Vector3.Lerp(hand,cup,present);
        hand+=new Vector3(.184f,.097f,.079f)*reach;
        hand-=new Vector3(.039f,.017f,.036f)*draw+new Vector3(.075f,.035f,.084f)*close;
        hand+=new Vector3(.012f,-.017f,.014f)*Sin(PI*lift);
        var receive=Quaternion.LookRotation(new Vector3(.86f,.37f,-.29f),new Vector3(.24f,.6f,1));
        var palm=Quaternion.LookRotation(new Vector3(.52f,.67f,-.59f),new Vector3(.25f,.54f,.85f));
        palm*=Quaternion.Euler(3.2f*kick,0,3.5f*(1-settle));
        receive=Quaternion.Slerp(receive,palm,present);
        if(Installing)
        {
            float angle=1-Ease(SeatAt-.04f,SeatAt+.22f,Time.time-intakeAt);
            receive=Quaternion.Slerp(receive,Quaternion.LookRotation(new(.61f,.54f,-.64f),new(.18f,.84f,.58f)),angle);
        }
        var press=Quaternion.LookRotation(new Vector3(.51f,.05f,.86f),new Vector3(.14f,.91f,.46f));
        var grip=Quaternion.Slerp(receive,press,reach*(1-.53f*close));
        p=Vector3.Lerp(p,hand,blend);
        rotation=Quaternion.Slerp(rotation,grip,blend);
        extension=Max(extension,.49f*reach*blend);
        support=Max(support,blend);
    }

    float Presentation=>(1-Ease(.55f,.915f,phase))*(1-Ease(0,.122f,age));

    // Blend the baked open and grasp keys on each individual phalanx. The
    // last two fingers start curling first, leaving index and thumb spread.
    public void Draw(float weight)
    {
        if(blend<=0 || weight<=0) { Hide(); return; }
        float open=Ease(.024f,.101f,age)*(1-Ease(.2f,.29f,age));
        for(int i=1;i<digits.Length;i++)
        {
            var joint=digits[i];
            if(!joint) continue;
            float curl=i<=3?.23f:i<=6?.38f:i<=12?.59f:.14f;
            curl+=.036f*Sin(2*Time.time+.41f*i);
            var key=Quaternion.Slerp(poses.Sample(i,28),poses.Sample(i,20),curl*(1-open));
            float stagger=i<=3?0:i<=6?.014f:i<=9?.044f:i<=12?.03f:.022f;
            float spread=Ease(.078f+stagger,.257f+stagger,phase);
            var unfurl=Quaternion.Slerp(poses.Sample(i,20),poses.Sample(i,28),spread);
            key=Quaternion.Slerp(key,unfurl,Presentation);
            key=Quaternion.Slerp(key,poses.Sample(i,25),close*(i<=3?.54f:.82f));
            joint.localRotation=Quaternion.Slerp(joint.localRotation,key,weight*blend);
        }
        bool inCast=age<.61f;
        visible=true;
        float size=Ease(.528f,.746f,phase);
        float t=Time.time;
        field.Begin(view);
        if(!inCast)
        {
            PresentDisc(size,t);
            if(aiming) Brackets(target,blend,t);
        }
        float gain=inCast?blend*(1-Ease(.28f,.44f,age)):Ease(.591f,.792f,phase);
        Vector3 centre=inCast && flight ? flight.Focus : disc.position;
        if(inCast && !flight) gain=0;
        if(inCast && quickCast && age<.119f)
        {
            float u=Ease(0,.119f,age);
            field.Glow(socket.position+socket.forward*.016f,.067f,Tint(.92f*(1-u)));
            field.Arc(centre,view.right,view.up,.022f+.056f*u,.004f,t,PI*2,Tint(1-u),26);
        }
        if(gain>0)
        {
            for(int i=0;i<5;i++)
            {
                int tip=i==0?3:i==1?6:i==2?15:i==3?12:9;
                int order=i==2?0:i<2?i+1:i;
                float start=.591f+order*.026f;
                float contact=inCast || connected?gain:Ease(start,start+.089f,phase);
                if(contact<=0) continue;
                var digit=digits[tip];
                if(!digit) continue;
                var from=digit.position+digit.up*.023f;
                // The five fingertip anchors are independent of the three
                // rotating jaw arcs. Keep the fan separated throughout the hold.
                from+=.011f*(view.position-from).normalized;
                float fan=2.91f+.49f*order+.075f*Sin(t*2.6f);
                float angle=fan;
                if(inCast) angle+=Ease(0,.074f,age)*((order-2)*(2*PI/5-.49f)+age*2.6f);
                var radial=view.right*Cos(angle)+view.up*Sin(angle);
                var to=centre+radial*(inCast?.061f:.055f*size);
                Filament(from,Vector3.Lerp(from,to,contact),radial,contact);
                float pulse=inCast || connected && phase<.792f?0:1-Ease(start+.09f,start+.27f,phase);
                field.Glow(from,.017f+.009f*pulse,Tint(contact*(.76f+.51f*pulse)));
                field.Glow(from,.006f+.003f*pulse,new Color(2.5f,1.1f,3,contact));
                field.Glow(to,.015f,Tint(contact));
            }
            float radius=inCast?Lerp(.077f,.176f,Ease(.015f,.118f,age)):.077f*size;
            for(int jaw=0;jaw<3;jaw++)
                field.Arc(centre,view.right,view.up,radius,.064f*radius,jaw*(2*PI/3)+t*2.6f,1.23f,Tint(gain),12);
            field.Glow(centre,.048f,Tint(.76f*gain));
        }
        float heat=inCast?0:aperture;
        spill.enabled=Max(heat,gain)>.015f;
        spill.intensity=.15f*gain+.032f*heat;
        spill.transform.position=inCast?Vector3.Lerp(disc.position,centre,Ease(.001f,.16f,age)):
            Vector3.Lerp(socket.position+socket.forward*.064f,disc.position,size);
        field.End();
    }

    void PresentDisc(float size,float t)
    {
        var normal=socket.forward;
        var origin=Inlet;
        var end=view.TransformPoint(Rest+Vector3.up*(.005f*Sin(t*3)));
        float pop=Ease(.522f,.736f,phase);
        float arc=4*pop*(1-pop);
        float piston=Ease(PopAt,.546f,phase);
        disc.gameObject.SetActive(!Docking && phase>OpenAt+.027f);
        // Clear both 26 mm doors along their normal before unfolding the jaws.
        var seatPoint=origin+normal*(.048f*piston);
        disc.position=Vector3.Lerp(seatPoint,end,pop)+arc*(normal*.027f+view.up*.032f);
        // Settle into the existing continuous spin without a frame-dependent
        // shortest-path flip. Keep the seated disc inside the closed covers.
        var face=Quaternion.Euler(14,-17,0);
        disc.localRotation=Quaternion.Slerp(Quaternion.Inverse(view.rotation)*socket.rotation*Quaternion.Euler(0,180,0),face,pop)
            *Quaternion.AngleAxis(124*(1-size)-t*48,Vector3.forward);
        disc.localScale=Vector3.one*Lerp(SeatedSize,.55f,size)*Ease(OpenAt+.027f,.329f,phase);
        if(aperture>0)
        {
            field.Glow(origin+normal*.005f,.039f,Tint(aperture*(Docking?.12f:.28f)));
            for(int j=0;j<3;j++)
                field.Arc(origin,socket.right,socket.up,.0215f,.0025f,t*4+j*2*PI/3,1.64f,Tint(aperture),10);
        }
        if(arc<=0) return;
        // A pulse leaves the chamber and sheds a handful of violet sparks.
        for(int j=0;j<12;j++)
        {
            float a=j*2.4f;
            var ray=socket.right*Cos(a)+socket.up*Sin(a);
            var p=origin+ray*(.012f+pop*(.022f+.013f*(j%3)))+normal*pop*(.047f+.021f*(j%5));
            field.Spark(p,ray*.006f+normal*.015f,.0025f,Tint(arc));
            field.Glow(p,.007f,Tint(arc));
        }
        for(int j=0;j<3;j++)
            field.Arc(origin+normal*(.005f+.032f*pop),socket.right,socket.up,.022f+.049f*pop,
                .0028f,j*2*PI/3+pop,1.95f,Tint(.8f*arc),16);
        field.Glow(disc.position,.086f,Tint(.38f*arc));
        field.Glow(origin+normal*.011f,.019f,new Color(1.6f,.38f,3,arc));
    }

    static Color Tint(float alpha)=>new(.53f,.048f,2.8f,alpha);

    void Filament(Vector3 from,Vector3 to,Vector3 radial,float gain)
    {
        var axis=to-from;
        float span=Min(.25f,axis.magnitude*.17f);
        for(int j=0;j<=16;j++)
        {
            float u=j/16f;
            float d=PI*u;
            var point=from+axis*u+radial*(span*Sin(d));
            float width=Clamp(Vector3.Distance(view.position,point)*.008f,.0022f,.035f);
            float pulse=Pow(Max(0,Cos(d*2-Time.time*14)),8);
            field.Stroke(point,axis+radial*(span*PI*Cos(d)),width,Tint((.5f+.29f*u+.3f*pulse)*gain),j==0);
        }
    }

    void Brackets(Vector3 p,float gain,float t)
    {
        // Pull the sight toward the camera on the aiming ray. Shallow floor
        // angles would otherwise bury the lower bracket behind the tread.
        p=Vector3.Lerp(view.position,p,.28f);
        float radius=Clamp(Vector3.Distance(view.position,p)*.041f,.05f,.95f);
        for(int i=0;i<3;i++)
        {
            float a=i*(PI*2/3)+.25f*Sin(2*t)+(1-gain);
            field.Arc(p,view.right,view.up,radius*(1.55f-.55f*gain),radius*.084f,a,.95f,Tint(gain),13);
        }
    }
}
