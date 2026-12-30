using UnityEngine;
using static UnityEngine.Mathf;

// One permanent, collider-free coating on the source mesh. The metal is
// revealed underneath it by depth-tested holes, never an alpha crossfade.
internal sealed class SummonFX
{
    readonly Transform blade,view;
    readonly Renderer metal,coat;
    readonly AbilityFX edge;
    readonly Light lamp;
    readonly SignalMesh ribbons;
    readonly SummonSettings tune;
    readonly bool arc;
    readonly MaterialPropertyBlock props=new();
    readonly TransferAudio audio;
    readonly GameObject emitter;
    static readonly int Stage=Shader.PropertyToID("_Stage"),Erosion=Shader.PropertyToID("_Erosion");
    internal float Discharge { get; private set; }
    float previous,inspectBuild;
    bool active;

    public SummonFX(Transform knife,Transform camera,bool electric,SummonSettings config)
    {
        blade=knife;view=camera;arc=electric;tune=config;
        // Keep the full pommel and tip inside the 80 degree view.
        if(!electric) knife.localScale*=.735f;
        metal=knife.GetComponent<MeshRenderer>();
        metal.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.On;
        edge=knife.GetComponent<AbilityFX>();
        coat=Coat(knife);
        edge.Coating=coat;
        emitter=new GameObject(electric?"Finger discharge":"Fingertip crucible");
        emitter.transform.SetParent(camera,false);
        lamp=emitter.AddComponent<Light>();
        lamp.type=LightType.Point;
        lamp.range=.32f;
        lamp.shadows=LightShadows.None;
        lamp.color=electric?new Color(.01f,.66f,1):new Color(1,.25f,.008f);
        lamp.enabled=false;
        ribbons=new SignalMesh(emitter.transform);
        audio=TransferAudio.Current;
        Clear();
    }

    internal static Renderer Coat(Transform knife)
    {
        var shell=new GameObject("Formation surface");
        shell.layer=knife.gameObject.layer;
        shell.transform.SetParent(knife,false);
        var geometry=knife.GetComponent<MeshFilter>().sharedMesh;
        shell.AddComponent<MeshFilter>().sharedMesh=geometry;
        var surface=shell.AddComponent<MeshRenderer>();
        surface.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        var mats=new Material[geometry.subMeshCount];
        System.Array.Fill(mats,Resources.Load<Material>("ChannelSurfaceMaterial"));
        surface.sharedMaterials=mats;
        return surface;
    }

    public void Clear()
    {
        if(blade) blade.gameObject.SetActive(false);
        if(edge) edge.Formed=0;
        if(lamp) lamp.enabled=false;
        if(active && view) { ribbons.Begin(view); ribbons.End(); }
        if(audio) audio.StopChannel(arc);
        Discharge=0;
        previous=0; active=false;
    }
    public void Dispose()
    {
        ribbons.Dispose();
        if(emitter) Object.Destroy(emitter);
        if(coat) Object.Destroy(coat.gameObject);
    }
    public void Launch()
    {
        previous=0;
        audio.StopChannel(arc);
        audio.Channel(arc,7);
    }
    static float Ease(float a,float b,float x)=>SmoothStep(0,1,InverseLerp(a,b,x));
    static float Random01(float seed)=>Repeat(Sin(seed*24.723f+9.1f)*17252.93f,1);
    public void Tick(KnifePerformance hand,float t,float age,bool held,float inspection=-1,bool carried=false)
    {
        bool inspecting=inspection>=0;
        if(inspecting)
        {
            held=true;
            t=Mathf.Min(inspection,KnifePerformance.InspectDuration-inspection)*.72f;
            inspectBuild=t;
        }
        if(!held && (age<0 || age>.32f))
        {
            if(active) Clear();
            return;
        }
        active=true;
        if(blade.gameObject.activeSelf!=held) blade.gameObject.SetActive(held);
        float duration=arc?.155f:.72f;
        float start=arc?.047f:.272f;
        // Keep a contiguous coating even at the slowest materialization setting.
        float formedAt=Min(duration-(arc?.026f:.116f),start+(arc?.064f:.195f)/tune.materializationSpeed);
        float materialTime=carried && held?t+inspectBuild:t;
        float build=Ease(start,formedAt,materialTime);
        float peel=Ease(Max(arc?.106f:.49f,formedAt),duration,materialTime);
        if(held)
        {
            coat.enabled=build>0 && peel<1;
            metal.enabled=build>=1;
            edge.Formed=peel;
            edge.Power=arc?tune.electricalIntensity:tune.flameIntensity;
            props.SetVector(Stage,new Vector4(build,peel,arc?1:0,arc?tune.electricalIntensity:tune.magmaIntensity));
            props.SetVector(Erosion,new Vector4(tune.dissolveDirection,tune.dissolveNoise,Time.time,tune.emissiveStrength));
            coat.SetPropertyBlock(props);
            for(int i=carried?3:0;!inspecting && i<7;i++)
            {
                float at=arc?ArcCues[i]:FireCues[i];
                if(previous<=at && t>at) audio.Channel(arc,i);
            }
        }
        else if(previous<=.115f && age>.115f) audio.Channel(arc,8);
        previous=inspecting?0:held?t:age;
        float energy=held?(arc?1-.78f*Ease(.13f,.25f,t):Ease(.078f,.134f,t)*(1-.74f*peel)):
            1-Ease(.115f,.295f,age);
        var tip=hand.Tip;
        emitter.transform.position=tip-view.forward*.039f;
        lamp.enabled=energy>.01f;
        lamp.intensity=energy*(arc?.078f*tune.electricalIntensity:.115f*tune.flameIntensity);
        ribbons.Begin(view);
        if(arc) Electric(hand,t,age,energy);
        else Forge(tip,t,age,energy,peel);
        ribbons.End();
    }
    static readonly float[] ArcCues={0,.058f,.116f,.155f,.35f,.41f,.54f};
    static readonly float[] FireCues={.084f,.125f,.201f,.316f,.437f,.536f,.72f};

    void Electric(KnifePerformance hand,float t,float age,float energy)
    {
        var tip=hand.Tip;
        float pulse=(.9f+.1f*Sin(Time.time*37))*tune.electricalIntensity;
        var blue=new Color(.015f,.53f,1.8f,energy*pulse);
        ribbons.Glow(tip,.047f,blue);
        // Use the original release window and fingertip pulse. The projectile
        // reads this after its visible mesh has been positioned for the frame.
        Discharge=age>=.096f && age<=.208f?blue.a:0;
        if(age>=0 || t>.184f) return;
        var end=hand.Thumb;
        for(int i=0;i<3;i++)
        {
            float seed=Floor(Time.time*27)+17*i;
            var to=end;
            if(i>0 && t>.05f) to=blade.TransformPoint(0,i==1?-.114f:.17f,0);
            for(int j=0;j<=12;j++)
            {
                float u=j/12f;
                var p=Vector3.Lerp(tip,to,u);
                p+=(view.right*(Random01(seed+j)-.5f)+view.up*(Random01(seed+j+71)-.5f))
                    *Sin(PI*u)*.024f;
                ribbons.Stroke(p,to-tip,i==0?.0045f:.0027f,blue,j==0);
            }
        }
    }

    void Forge(Vector3 tip,float t,float age,float power,float peel)
    {
        float now=Time.time;
        float gain=power*tune.flameIntensity;
        var orange=new Color(2.3f,.31f,.012f,gain);
        var up=age>=0?Vector3.Slerp(view.up,view.forward,Ease(0,.15f,age)):view.up;
        var root=tip+up*.008f;
        ribbons.Glow(root,.058f,orange);
        // A pilot flame connects the raised fingertip to the pommel.
        if(age<0 && peel>.01f)
        {
            float gap=Max(.003f,Vector3.Dot(blade.position-tip,view.up)-.1605f*Abs(blade.lossyScale.y));
            ribbons.Flame(root,up*gap*(1.31f+.17f*Sin(now*31)),.008f,peel*.82f*tune.flameIntensity,1.4f);
        }
        if(age>=0)
        {
            float snap=Ease(0,.082f,age)*(1-Ease(.109f,.28f,age));
            for(int i=0;i<16;i++)
            {
                float a=i*2.4f;
                var v=(view.right*Cos(a)+view.up*Sin(a))*.078f+view.forward*(.15f+.17f*Random01(i));
                var q=root+v*Ease(.018f,.245f,age);
                ribbons.Spark(q,v*.15f,.004f,new Color(3.4f,.61f,.024f,snap*gain));
            }
        }
        float height=age>=0?.075f:(.045f+.203f*Ease(.17f,.38f,t))*(1-Ease(.33f,.49f,t));
        for(int i=0;i<5 && height>.001f;i++)
        {
            float v=Sin(i*7+now*19);
            var draft=view.right*(.118f*v)+view.up*(.115f*Cos(i*5+now*14));
            ribbons.Flame(root,(up+draft)*height*(1.22f+.27f*v),.012f+height*.124f,gain*.66f,i*1.73f);
        }
        for(int i=0;i<12*tune.particleDensity && (age>=0 || peel<1);i++)
        {
            float life=Repeat(now*(1.8f+Random01(i))+i*.618f,1);
            var drift=up*(.08f+.064f*Random01(31+i))+view.right*(Random01(i)-.5f)*.13f;
            var p=root+drift*life;
            var c=orange;c.a*=(1-life)*(age>=0?1:1-peel);
            ribbons.Spark(p,drift*.056f,.0023f,c);
        }
        if(age>=0 || t<.48f || t>.92f) return;
        // Chips detach along the moving fracture front, then cool in flight.
        for(int i=0;i<32*tune.particleDensity;i++)
        {
            float h=Random01(i+48);
            float u=(t-.49f-.23f*(tune.dissolveDirection<0?1-h:h))/.20f;
            if(u<0 || u>=1) continue;
            float side=i%2==0?1:-1;
            Vector3 p=blade.TransformPoint(.013f*side,Lerp(-.157f,.2566f,h),0);
            p+=view.right*(side*u*(.041f+.067f*Random01(i)))+view.up*(.089f*u-.124f*u*u)-view.forward*.017f;
            float size=(.003f+.005f*Random01(i+104))*(1-u);
            ribbons.Chip(p,size,now*12+i,new Color(2-.86f*u,.39f*(1-u),.008f,1-u));
            ribbons.Glow(p,size*1.82f,new Color(1.5f,.24f,.004f,gain*.37f));
        }
    }
}
