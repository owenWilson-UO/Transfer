using UnityEngine;
using static UnityEngine.Mathf;

// The visual clock follows scaled game time, including pause and slow motion.
[DefaultExecutionOrder(150)]
public sealed class AbilityFX : MonoBehaviour
{
    public enum Effect { Transfer, Ignition, Psylink, Arrival, Scorch, LinkPulse, Puncture }
    public Effect Kind { get; private set; }
    public float Formed=1,Power=1;
    internal Renderer Coating;
    internal FirstPersonMotion TransferSource { private get; set; }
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
        if(type==Effect.Puncture) o.transform.rotation=Quaternion.LookRotation(fx.normal);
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
    void OnDisable()
    {
        sampled=false;
        nextSpark=0;
        sparkAt=-1;
    }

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

    // Runs after the arm solve and ThrowableDetection's visual handoff.
    // All three strands terminate on the visible steel, not the physics origin.
    void TransferBolt(Vector3 from,Vector3 to,float seed,float power)
    {
        float near=Vector3.Dot(from-view.position,view.forward);
        float far=Vector3.Dot(to-view.position,view.forward);
        if(near<.035f || far<.035f) return;
        var sight=(to-view.position)/far-(from-view.position)/near;
        float span=sight.magnitude;
        if(span<.005f) return;
        // Preserve the original fan of sparks as the blade recedes. Narrow
        // it while the tip and finger still overlap during the handoff.
        float spread=Min(.082f,span*.55f);
        draw.Glow(to,Min(.115f,.012f*far),Fade(Ice,power));
        var tint=new Color(.015f,.53f,1.8f,power);
        for(int strand=0;strand<3;strand++)
        {
            float phase=seed+17*strand;
            for(int j=0;j<=12;j++)
            {
                float u=j/12f;
                // Space the bends evenly in the image as the knife recedes.
                float t=u*near/((1-u)*far+u*near);
                float depth=Lerp(near,far,t);
                var p=Vector3.Lerp(from,to,t);
                if(j>0 && j<12)
                {
                    var jitter=view.right*(Hash(phase+j)-.5f)+view.up*(Hash(phase+j+71)-.5f);
                    p+=jitter*(depth*spread*Sin(PI*u));
                }
                draw.Stroke(p,sight,depth*(strand==0?.0045f:.0027f),tint,j==0);
            }
        }
    }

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
        if(launched && TransferSource && TransferSource.TransferArc(out var finger,out float elapsed,out float power))
        {
            // Conduct the arc down the bevel into the cyan inlay. The very
            // thin tip disappears edge-on as the blade recedes.
            var contact=Vector3.Lerp(tip,emitter.TransformPoint(0,.045f,0),
                SmoothStep(0,1,InverseLerp(.012f,.067f,elapsed)));
            TransferBolt(finger,contact,Floor(t*27),power);
        }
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
    int hotSlot=-1,steelSlot=-1;
    float sparkAt=-1,nextSpark,seedAtStrike;
    static readonly int HeatLevel=Shader.PropertyToID("_Heat");

    // Local +X is the imported cutting edge. Interpolate the same
    // sections as the EmberKnife grind so sparks leave the sharpened lip.
    Vector3 CuttingEdge(float u)
    {
        float z=.016f+.141f*u;
        float x=z<.091f?Lerp(.017f,.016f,InverseLerp(.012f,.091f,z)):
            z<.11f?Lerp(.016f,.015f,InverseLerp(.091f,.11f,z)):
            z<.132f?Lerp(.015f,.012f,InverseLerp(.11f,.132f,z)):
            Lerp(.012f,.007f,InverseLerp(.132f,.158f,z));
        return emitter.TransformPoint(1.74f*x,.013f+1.68f*(z-.013f),0);
    }

    void Fire(float t,float s)
    {
        if(launched && t-born>TrailDelay && travel.sqrMagnitude>.1f)
        {
            // Start beyond the fingertip. Trace only the last 0.95 m of the
            // actual world-space flight, so a turn cannot drag fire across the lens.
            float age=t-born-TrailDelay;
            float strength=SmoothStep(0,1,age/.045f)*Formed*Power;
            float span=Min(.95f,age*11);
            Vector3 point=emitter.position;
            var side=Vector3.Cross(travel,Abs(travel.y)>.94f?Vector3.forward:Vector3.up).normalized;
            var radial=Vector3.Cross(side,travel);
            draw.Glow(point,.155f,Fade(Orange,.82f*strength));
            for(int i=0;i<19;i++)
            {
                float k=Repeat(i*.618f+age*4.3f,1);
                var drift=Orbit(side,radial,i*2.39996f)*(.034f+k*.084f);
                var q=point-travel*(span*k)+drift+Vector3.up*(.069f*k*k);
                var tail=travel*.16f-drift*.48f;
                var color=new Color(3.4f,.29f+.83f*(1-k),.016f,(1-k)*strength);
                draw.Spark(q,tail,.013f,color);
                draw.Glow(q,.046f,Fade(Orange,.51f*color.a));
            }
        }
        if(heat==null)
        {
            heater=emitter.GetComponent<Renderer>();
            heat=new MaterialPropertyBlock();
            if(heater)
            {
                var slots=heater.sharedMaterials;
                hotSlot=System.Array.FindIndex(slots,m=>m && m.name=="Kiln");
                steelSlot=System.Array.FindIndex(slots,m=>m && m.name=="WhiteHeat");
            }
        }
        // Leave the handle cool. The four slots and the solid grind have
        // separate materials and meet the coating at the same temperature.
        float pulse=(.95f+.055f*Sin(4.6f*t)+.022f*Sin(9.3f*t))*Power;
        if(hotSlot>=0)
        {
            heat.SetColor("_BaseColor",new Color(3.8f,.455f,.013f,1)*pulse);
            heater.SetPropertyBlock(heat,hotSlot);
        }
        if(steelSlot>=0)
        {
            heat.SetFloat(HeatLevel,pulse*(launched?1.35f:1));
            heater.SetPropertyBlock(heat,steelSlot);
        }
        for(int i=0;i<15;i++)
        {
            var edge=CuttingEdge((i+.5f)/15);
            draw.Glow(edge,.028f*s,Fade(Orange,.115f*pulse*Formed));
        }
        if(launched || Formed<.999f) return;
        if(nextSpark==0) nextSpark=t+.175f;
        if(t>=nextSpark)
        {
            sparkAt=t;
            seedAtStrike=Hash(t);
            nextSpark=t+.51f+.82f*Hash(t+15);
        }
        float elapsed=t-sparkAt;
        if(elapsed>.37f) return;
        float seed=seedAtStrike*75;
        Vector3 source=CuttingEdge(.1f+.82f*seedAtStrike);
        draw.Glow(source,.021f*s,Fade(new Color(2.8f,.81f,.043f),Exp(-elapsed*35)*Power*.48f));
        int count=2+(int)(3*Hash(seed+2));
        for(int i=0;i<count;i++)
        {
            float age=elapsed-.014f*i;
            float life=age/(.16f+.155f*Hash(seed+i+7));
            if(life<0 || life>=1) continue;
            var v=emitter.right*(.25f+.4f*Hash(seed+i))+
                emitter.up*(.57f*Hash(seed+i+23)-.14f)-view.forward*.048f;
            var q=source+s*age*(v-view.up*(age*.89f));
            var tint=new Color(4.1f,1.81f*(1-life)+.14f,.13f,pulse*(1-life*life));
            draw.Spark(q,(v-view.up*(age*1.78f))*s*Min(age,.031f),.0031f*s,tint);
            draw.Glow(q,.006f*s,Fade(Orange,.57f*tint.a));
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
        if(Kind==Effect.Puncture)
        {
            draw.Puncture(p,emitter.right*size,emitter.up*size,u);
            return;
        }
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
