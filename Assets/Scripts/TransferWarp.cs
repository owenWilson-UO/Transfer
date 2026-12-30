using UnityEngine;
using UnityEngine.Rendering.Universal;
using static UnityEngine.Mathf;

// The displacement happens in gameplay. This is a single camera-relative
// mesh for the short luminous wake, independent of the two world impacts.
internal sealed class TransferWarp
{
    readonly Camera camera;
    readonly Transform view;
    readonly LensDistortion lens;
    readonly GameObject root;
    readonly SignalMesh mesh;
    readonly float[] seed=new float[256];
    float start, duration, glow, strength, rest;
    int offset;
    bool active;
    public bool Active=>active;
    public float Distortion=>lens?lens.intensity.value:0;

    public TransferWarp(Camera camera,LensDistortion lens)
    {
        this.camera=camera;
        view=camera.transform;
        this.lens=lens;
        root=new GameObject("Transfer wake");
        root.transform.SetParent(view,false);
        mesh=new SignalMesh(root.transform);
        root.SetActive(false);
        // A private sequence keeps the VFX independent of gameplay random calls.
        var random=new System.Random(731);
        for(int i=0;i<seed.Length;i++) seed[i]=(float)random.NextDouble();
    }

    public void Play(float seconds,float intensity,float sparkBrightness)
    {
        if(seconds<=0){Clear();return;}
        if(!active) rest=Distortion;
        start=Time.time;
        duration=seconds;
        glow=sparkBrightness;
        strength=intensity;
        offset=(offset+37)&255;
        active=true;
        root.SetActive(true);
    }

    public void Clear()
    {
        if(!active) return;
        if(lens) lens.intensity.value=rest;
        if(root) root.SetActive(false);
        active=false;
    }

    public void Dispose()
    {
        Clear();
        mesh.Dispose();
        if(root) Object.Destroy(root);
    }

    static float Ease(float a,float b,float x)=>SmoothStep(0,1,InverseLerp(a,b,x));
    float Sample(int i)=>seed[(offset+i)&255];

    public void Tick()
    {
        if(!active) return;
        float u=(Time.time-start)/duration;
        if(u>=1){Clear();return;}
        // Rush, then a much smaller opposing impulse as the image settles.
        float rush=(.58f+.42f*Ease(0,.105f,u))*(1-Ease(.105f,.56f,u));
        float settle=Ease(.4f,.58f,u)*(1-Ease(.58f,.93f,u));
        if(lens) lens.intensity.value=rest+strength*(-.78f*rush+.095f*settle);

        mesh.Begin(view);
        if(glow>0)
        {
            float depth=Max(.095f,camera.nearClipPlane*1.5f);
            float half=depth*Tan(camera.fieldOfView*Deg2Rad*.5f);
            var origin=view.position+view.forward*depth;
            float aspect=camera.aspect;
            for(int i=0;i<54;i++)
            {
                // Stagger the flight of individual sparks. The first wave
                // stretches into rays, the second drifts out as hot flecks.
                int j=i*4;
                float speed=Sample(j);
                bool fleck=i>=32;
                float age=u-(fleck?.14f+.36f*Sample(j+1):.17f*Sample(j+1)-.095f);
                float t=age/(fleck?.47f:.36f);
                if(t<0 || t>=1) continue;
                float alpha=glow*Ease(0,.12f,t)*(1-Ease(.51f,1,t));
                float twist=(speed-.5f)*(fleck?.36f:.085f);
                float angle=i*2.399963f+Sample(j+2)*.25f+twist*t;
                var radial=view.right*(Cos(angle)*aspect)+view.up*Sin(angle);
                float radius=(fleck?.54f:.4f)+.27f*Sample(j+3);
                float distance=fleck?.42f*t:(.68f+speed*.43f)*t*t;
                float span=fleck?.012f+.037f*(1-t):(.09f+.33f*speed)*Sin(PI*t);
                float head=radius+distance;
                if(head-span>1.48f) continue;
                var drift=view.up*(fleck?.092f*t*(1-t):0);
                var p=origin+half*(radial*head+drift);
                float width=half*(fleck?.022f:.026f)*(.62f+.83f*speed);
                var tangent=radial+Vector3.Cross(view.forward,radial)*twist;
                mesh.Streak(p,half*tangent*Min(span,head-.35f),width,alpha);
                if(fleck || i%3==0)
                    mesh.Glow(p,width*2.6f,new Color(.025f,.49f,1.95f,alpha*(fleck?.56f:.36f)));
            }

            // Short, broken branches ride the moving front. No geometry
            // crosses the reticle, even during the release of the lens.
            for(int i=0;i<7;i++)
            {
                float t=(u-.055f*Sample(219+i))/.45f;
                if(t<=0 || t>=1) continue;
                float power=glow*Sin(PI*t);
                float angle=i*(2*PI/7)+Sample(226+i)*.55f;
                float radius=.57f+.65f*t+.11f*Sample(233+i);
                for(int k=0;k<=12;k++)
                {
                    float q=k/12f;
                    float a=angle+q*(.15f+.21f*Sample(241+i))+.06f*t;
                    float r=radius+.075f*(Sample(i*13+k)-.5f)+.015f*Sin(q*13+17*t);
                    var axis=aspect*view.right*Cos(a)+view.up*Sin(a);
                    var tangent=-aspect*view.right*Sin(a)+view.up*Cos(a);
                    var p=origin+half*r*axis;
                    float fade=Sin(q*PI);
                    mesh.Stroke(p,tangent,half*(.009f+.015f*fade),
                        new Color(.02f,.65f,2.5f,power*fade),k==0);
                    if(k==6) mesh.Glow(p,.14f*half,new Color(.01f,.36f,1.6f,power*.44f));
                }
            }
        }
        mesh.End();
    }
}
