using UnityEngine;
using static UnityEngine.Mathf;

// The visual clock follows scaled game time, including pause and slow motion.
[DefaultExecutionOrder(150)]
public sealed class AbilityFX : MonoBehaviour
{
    public enum Effect { Transfer, Ignition, Psylink, Arrival, Scorch, LinkPulse }
    public Effect Kind { get; private set; }
    public float Formed=1,Power=1;
    internal Renderer Coating;
    public bool Linked { get; private set; }
    const float Tau = PI * 2;
    static readonly Color Blue = new(.008f,.28f,1.35f);
    static readonly Color Ice = new(.08f,.71f,1.4f);
    static readonly Color Violet = new(.52f,.055f,1.32f);
    static readonly Color Orange = new(1.55f,.17f,.008f);
    SignalMesh draw;
    Transform view;
    TransferThrowable owner;
    IgnitionThrowable burner;
    PsylinkDetection link;
    Transform emitter;
    Light spill;
    public float TrailDelay { private get; set; } = .07f;
    float born, lifetime, size, linkedAt;
    Vector3 normal, previous, travel;
    bool launched, sampled;

    public static AbilityFX Attach(GameObject model, Effect type, bool projectile)
    {
        var fx = model.AddComponent<AbilityFX>();
        fx.Kind = type;
        fx.launched = projectile;
        fx.emitter = model.transform;
        fx.link = model.GetComponentInParent<PsylinkDetection>(true);
        fx.owner = model.GetComponentInParent<TransferThrowable>(true);
        if (!fx.owner) fx.owner = FindAnyObjectByType<TransferThrowable>();
        if (fx.owner) fx.burner = fx.owner.GetComponent<IgnitionThrowable>();
        return fx;
    }

    public static void Burst(Effect type, Vector3 position, Vector3 surface, float radius,
                             float duration, Transform follow = null)
    {
        var o = new GameObject(type.ToString());
        o.transform.position = position;
        if (follow) o.transform.SetParent(follow, true);
        var fx = Attach(o,type,false);
        fx.normal = surface.sqrMagnitude < .001f ? Vector3.up : surface.normalized;
        fx.lifetime = Max(.05f,duration);
        fx.size = radius;
        Destroy(o,fx.lifetime);
    }

    void Start()
    {
        born = Time.time;
        if (owner) view = owner.cam;
        if (!view)
        {
            var camera = FindAnyObjectByType<Camera>();
            if (!camera) { enabled = false; return; }
            view = camera.transform;
        }
        draw = new SignalMesh(transform);
        if (Kind is Effect.Scorch or Effect.Arrival or Effect.LinkPulse || launched)
        {
            spill = gameObject.AddComponent<Light>();
            spill.type = LightType.Point;
            spill.shadows = LightShadows.None;
            spill.range = lifetime > 0 ? Clamp(size*2,1.6f,5) : 1.35f;
            spill.color = Kind switch
            {
                Effect.Scorch or Effect.Ignition => new Color(1,.36f,.04f),
                Effect.Psylink or Effect.LinkPulse => new Color(.62f,.22f,1),
                _ => new Color(.08f,.58f,1)
            };
        }
    }

    void OnDestroy() => draw?.Dispose();
    void OnDisable() => sampled = false;

    static Color Fade(Color c,float alpha) { c.a = Clamp01(alpha); return c; }
    static float Hash(float x) => Repeat(Sin(x*41.35f+2.7f)*4374.4f,1);
    static Vector3 Orbit(Vector3 a, Vector3 b, float t) => Cos(t)*a + Sin(t)*b;

    void LateUpdate()
    {
        if (!view) return;
        float t = Time.time;
        if (lifetime == 0 && (Formed<=0 || Abs(emitter.lossyScale.y) < .001f))
        {
            draw.Begin(view);
            draw.End();
            sampled = false;
            return;
        }
        draw.Begin(view);
        if (lifetime > 0)
        {
            Impact(t,Clamp01((t-born)/lifetime));
            draw.End();
            return;
        }
        Vector3 p = emitter.position;
        float scale = Abs(emitter.lossyScale.y);
        if (sampled && (p-previous).sqrMagnitude > .000001f) travel = (p-previous).normalized;
        previous = p;
        sampled = true;
        if (spill) spill.intensity = .55f + .17f*Sin(t*23);
        if (Kind == Effect.Transfer) Electricity(t,scale);
        else if (Kind == Effect.Ignition) Fire(t,scale);
        else Magnetic(t,scale);
        draw.End();
    }

    // Re-seed every 50 ms. The fine branches move independently of the main arc.
    void Bolt(Vector3 from,Vector3 to,float amplitude,float width,float seed,Color color)
    {
        Vector3 delta = to-from;
        Vector3 side = Vector3.Cross(delta,view.forward).normalized;
        if (side.sqrMagnitude < .25f) side = view.right;
        Vector3 fork = default, branch = default;
        for (int i=0;i<=14;i++)
        {
            float u=i/14f;
            float f=seed+i*2.73f;
            Vector3 v=side*(Hash(f)-.5f) + view.up*(Hash(f+17)-.5f)*.56f;
            Vector3 q = from + delta*u + v*(amplitude*Sin(PI*u));
            draw.Stroke(q,delta,width*(.54f+.58f*Hash(f+5)),color,i==0);
            if (i==6 && Hash(seed)>.43f)
            {
                branch = delta*.2f - v*amplitude;
                fork = q + branch;
            }
        }
        if (branch.sqrMagnitude > 0) draw.Spark(fork,branch,width*.68f,color);
    }

    // Bring a ribbon forward on its own sightline. A common camera-forward
    // offset shifts the projection sideways near the edges of the view.
    Vector3 OnBlade(Vector3 point,float scale)
        =>point+(view.position-point).normalized*(.024f*scale);

    void Electricity(float t, float s)
    {
        float pulse = owner && owner.isPreparingThrow ? 1 : .5f+.15f*Sin(8*t);
        pulse*=Formed*Power;
        float seed = Floor(t*20);
        Vector3 tip=emitter.TransformPoint(0,.21908f,0);
        Vector3 hilt=emitter.TransformPoint(0,.013f,0);
        Vector3 axis=(tip-hilt).normalized;
        // Follow the tapered steel in ArcKnife's local coordinates, including
        // the flip. Both arcs end at the same physical tip.
        for(int i=0;i<2;i++)
        {
            float sign=i==0?1:-1;
            for(int j=0;j<=24;j++)
            {
                float u=j/24f;
                float y=Lerp(.013f,.21908f,u);
                float width=y<.10644f?Lerp(.02244f,.02112f,InverseLerp(.013f,.10644f,y)):
                    y<.14356f?Lerp(.02112f,.01782f,InverseLerp(.10644f,.14356f,y)):
                    y<.18068f?Lerp(.01782f,.01056f,InverseLerp(.14356f,.18068f,y)):
                    Lerp(.01056f,0,InverseLerp(.18068f,.21908f,y));
                float jitter=Hash(seed+j*2.73f+i*31);
                width+=Sin(PI*u)*(.001f+.008f*jitter);
                var point=emitter.TransformPoint(sign*width,y,0);
                draw.Stroke(OnBlade(point,s),axis,(.0025f+.002f*jitter)*s,Fade(Blue,pulse),j==0);
            }
        }
        var charge=Vector3.Lerp(hilt,tip,Repeat(t*1.8f,1));
        draw.Glow(OnBlade(charge,s),.025f*s,Fade(Blue,pulse*.51f));
        draw.Glow(OnBlade(tip,s),.018f*s,Fade(Ice,pulse*.78f));
        // The Transfer blade rides the grip during the first part of the flick.
        float flight = t-born-TrailDelay;
        if (launched && flight>0 && travel.sqrMagnitude>.1f)
        {
            float length = Min(flight*11,.43f);
            Bolt(hilt,hilt-travel*length,.048f,.012f,seed,Blue);
            Bolt(tip,tip-travel*length*.78f,.035f,.008f,seed+14,Ice);
        }
    }

    MaterialPropertyBlock heat;
    Renderer heater;
    PlayerMovement movement;
    int hotSlot=-1;
    float ignition,airflow;

    // Local +X is the imported cutting edge. Interpolate the same
    // sections as the EmberKnife grind so fire follows the rising tip.
    Vector3 CuttingEdge(float u)
    {
        float z=.016f+.141f*u;
        float x=z<.091f?Lerp(.017f,.016f,InverseLerp(.012f,.091f,z)):
            z<.11f?Lerp(.016f,.015f,InverseLerp(.091f,.11f,z)):
            z<.132f?Lerp(.015f,.012f,InverseLerp(.11f,.132f,z)):
            Lerp(.012f,.007f,InverseLerp(.132f,.158f,z));
        return emitter.TransformPoint(1.32f*x,.013f+1.38f*(z-.013f),0);
    }

    void Fire(float t,float s)
    {
        if(heat==null)
        {
            heater=emitter.GetComponent<Renderer>();
            heat=new MaterialPropertyBlock();
            if(owner) movement=owner.GetComponent<PlayerMovement>();
            if(heater)
            {
                var slots=heater.sharedMaterials;
                hotSlot=System.Array.FindIndex(slots,m=>m && m.name=="Kiln");
            }
        }
        float dt=Time.deltaTime;
        bool attacking=launched;
        float target=attacking?1:0;
        ignition=Lerp(ignition,target,1-Exp(-dt*(attacking?19:6)));
        airflow=Lerp(airflow,movement && movement.isSprinting?1:0,1-Exp(-dt*9));
        float pulse=(.95f+.046f*Sin(17*t)+.023f*Sin(31*t))*Formed*Power;
        if(hotSlot>=0)
        {
            heat.SetColor("_BaseColor",new Color(3.8f,.52f,.016f,1)*(pulse+.74f*ignition));
            heater.SetPropertyBlock(heat,hotSlot);
        }
        for(int slot=0;slot<4;slot++)
        {
            var p=emitter.TransformPoint(0,.0365f+slot*.02622f,0)-view.forward*.014f*s;
            draw.Glow(p,.021f*s,Fade(Orange,(.26f+.25f*ignition)*pulse));
        }
        var draft=launched?-travel*.052f:-view.forward*(.019f*airflow)+view.right*(.016f*airflow);
        // The heated bevel runs along +X in the imported mesh. Every tongue
        // begins on that edge, including when the blade is upside down.
        for(int i=0;i<23;i++)
        {
            float u=(i+.45f)/23;
            float seed=i*4.71f;
            float wave=.5f+.29f*Sin(t*(10+Hash(i)*11)+seed)+.21f*Sin(31*t-seed);
            var edge=CuttingEdge(u);
            float length=(.008f+.019f*wave)*(.68f+.34f*Sin(u*PI))*(1+.48f*ignition+.18f*airflow);
            Vector3 plume=(emitter.right*.64f+Vector3.up*.36f+emitter.up*(.32f*Sin(t*7+seed)-.24f))*length;
            draw.Flame(edge,(plume+draft*(.32f+.45f*wave))*s,(.006f+.0045f*wave)*s,.79f*Formed*Power,seed);
            draw.Glow(edge,.017f*s,Fade(Orange,.12f*pulse));
        }
        for(int i=0;i<4;i++)
        {
            float life=Repeat(t*(1.05f+.41f*Hash(i))+i*.41f,1);
            if(life>.55f+.45f*ignition) continue;
            Vector3 v=Vector3.up*.083f+emitter.up*Sin(t+i)*.025f+draft*2;
            Vector3 q=CuttingEdge(Hash(i+21))+s*v*life;
            draw.Spark(q,v*(.035f+.12f*ignition)*s,.0023f*s,Fade(Orange,.83f*(1-life)*Formed*Power));
        }
    }

    void Embers(Vector3 p,float radius,float t,int count,float gain,Vector3 draft)
    {
        for(int i=0;i<count;i++)
        {
            float u = Repeat(t*(1.3f+Hash(i)*1.9f)+i*.618f,1);
            Vector3 v = view.right*((Hash(i+3)-.5f)*1.25f) + Vector3.up*(.64f+Hash(i+31)) + draft;
            var q=p+radius*(v*u+view.right*.054f*Sin(i+t*7));
            draw.Spark(q,v*(.09f*radius),.027f*radius,Fade(Orange,gain*(1-u)));
        }
    }

    void Magnetic(float t,float s)
    {
        Vector3 p = emitter.position;
        Vector3 axis = -view.forward;
        if (link && link.targetHit)
        {
            if (!Linked)
            {
                Linked = true;
                linkedAt = t;
                normal = link.ContactNormal;
                Burst(Effect.LinkPulse,p+normal*.07f,normal,.94f,.44f,transform.parent);
            }
            axis = normal;
            p += normal*.095f;
        }
        else if (launched && travel.sqrMagnitude>.1f) axis = travel;
        Vector3 a = Vector3.Cross(axis,Abs(axis.y)>.92f ? Vector3.right : Vector3.up).normalized;
        Vector3 b = Vector3.Cross(axis,a);
        float r = Linked ? .34f : .138f*s;
        if (Linked)
        {
            float u=Repeat((t-linkedAt)*1.15f,1);
            draw.Arc(p,a,b,r*(1+u*1.9f),.036f,0,Tau,Fade(Violet,(1-u)*.7f),54);
            if (spill) spill.intensity = .58f+.36f*Sin(t*7);
        }
        for (int i=0;i<3;i++)
        {
            float angle = i*Tau/3+t*3.4f;
            var q=p+Orbit(a,b,angle)*r;
            draw.Arc(p,a,b,r,.091f*r,angle,1.52f,Violet,16);
            draw.Arc(p,a,b,r*.77f,.05f*r,-angle,.65f,Ice,9);
            draw.Glow(q,.26f*r,Violet);
            if (!launched || Linked) continue;
            float span=Min((t-born)*36,2.5f);
            for(int j=0;j<=34;j++)
            {
                float u=j/34f;
                var along = Orbit(a,b,angle+u*7);
                var v = p-axis*span*u+along*r*(1+u);
                draw.Stroke(v,axis,.041f,Fade(Violet,1-u),j==0);
            }
        }
        draw.Glow(p,.86f*r,Fade(Violet,.46f));
    }

    void Impact(float t,float u)
    {
        Vector3 p=emitter.position;
        Vector3 a=Vector3.Cross(normal,Abs(normal.y)>.9f?Vector3.right:Vector3.up).normalized;
        Vector3 b=Vector3.Cross(normal,a);
        float fade=1-u;
        spill.intensity = 4*fade*fade;
        if (Kind==Effect.Scorch)
        {
            float reach = size*SmoothStep(.12f,1,u*2);
            var lateral = Abs(normal.y)>.9f ? view.right : a;
            for(int i=0;i<17;i++)
            {
                float offset=(i-8)/8f;
                var basePoint=p+lateral*(offset*reach) - Vector3.up*(.12f+.16f*Sin(i*17.8f))*reach;
                var rise=Vector3.up*(.8f+.31f*Sin(7*t+i)+.55f*(1-Abs(offset)))+normal*.21f;
                draw.Glow(basePoint,.37f*reach,Fade(Orange,.47f*fade));
                draw.Flame(basePoint,rise*reach,.33f*reach,Clamp01(fade*4),i*3.77f);
            }
            draw.Glow(p,reach,Fade(Orange,.58f*fade));
            Embers(p,reach,t,40,fade,normal*.2f);
            return;
        }
        float r=size*(1-fade*fade*fade);
        var tint=Kind==Effect.Arrival?Blue:Violet;
        draw.Arc(p,a,b,r,.08f*size,0,Tau,Fade(tint,fade),54);
        for(int i=0;i<9;i++)
        {
            float theta=i*Tau/9;
            var along=Orbit(a,b,theta);
            if (Kind==Effect.Arrival)
                Bolt(p+along*r*.63f,p+along*(r+.3f*size),size*.26f,size*.052f,i+Floor(t*26),Fade(Blue,fade));
            else
                draw.Arc(p,a,b,r*.71f,size*.032f,theta+u*2,.44f,Fade(Ice,fade),6);
        }
    }
}
