using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

// Visual and acoustic tail outlive the blocking collider. No simulated debris
// bodies, no second hit and no change to the time at which the lane opens.
public sealed class IgnitionBurn : MonoBehaviour
{
    static readonly HashSet<Collider> burning=new();
    Collider obstacle;
    Transform view;
    Material crust;
    MeshRenderer[] faces;
    Light spill;
    SignalMesh fx;
    AudioSource impact,bed,breakup;
    Vector3 side,normal,centre,hit;
    float born,duration,width,height,scale;
    bool seal,replaced,cracked,fxVisible=true;
    public bool Burning=>obstacle && Time.time-born<duration;
    public bool HasBurnAudio=>impact && impact.clip && bed && bed.clip;

    public static void Ignite(Collider target,ContactPoint contact,float seconds)
    {
        if(!burning.Add(target)) return;
        var fire=new GameObject("Ignition | burn through").AddComponent<IgnitionBurn>();
        fire.Begin(target,contact,Max(.05f,seconds));
    }

    void Begin(Collider target,ContactPoint contact,float seconds)
    {
        obstacle=target;
        born=Time.time;
        duration=seconds;
        hit=contact.point;
        normal=Vector3.ProjectOnPlane(contact.normal,Vector3.up).normalized;
        if(normal.sqrMagnitude<.5f) normal=-target.transform.forward;
        side=Vector3.Cross(Vector3.up,normal).normalized;
        var bounds=target.bounds;
        centre=bounds.center+Vector3.Project(hit-bounds.center,normal);
        height=bounds.extents.y;
        width=Abs(side.x)*bounds.extents.x+Abs(side.z)*bounds.extents.z;
        scale=Clamp(Min(width,height),.55f,2.45f);
        seal=target is BoxCollider;
        transform.position=hit+normal*.32f;
        var player=FindAnyObjectByType<TransferThrowable>();
        view=player?player.cam:Camera.main?Camera.main.transform:null;
        spill=gameObject.AddComponent<Light>();
        spill.color=new Color(1,.27f,.026f);
        spill.range=2.7f*scale;
        spill.shadows=LightShadows.None;
        fx=new SignalMesh(transform);
        var audio=TransferAudio.Current;
        impact=audio.BurnVoice(gameObject,"FlareHit",.81f);
        bed=audio.BurnVoice(gameObject,"Timber",seal?.34f:.86f);
        var shader=Resources.Load<Shader>("Firebreak");
        if(shader && shader.isSupported)
        {
            crust=new Material(shader){hideFlags=HideFlags.HideAndDontSave};
            var offset=centre-hit;
            float radius=new Vector2(width+Abs(Vector3.Dot(side,offset)),height+Abs(offset.y)).magnitude;
            float inv=1/Max(radius,.01f);
            crust.SetVector("_Scale",new Vector4(inv,inv,1.42f/scale,0));
            crust.SetVector("_Side",side);
            faces=target.GetComponentsInChildren<MeshRenderer>();
            // Both the slats and the legacy wooden barricade use single-slot
            // meshes. Keep the original visible under the spreading burn.
            foreach(var face in faces)
            {
                var mats=face.sharedMaterials;
                if(mats.Length!=1) continue;
                face.sharedMaterials=new[]{mats[0],crust};
            }
        }
        Destroy(gameObject,duration+2.35f);
    }

    void OnDestroy()
    {
        burning.Remove(obstacle);
        fx?.Dispose();
        if(crust) Destroy(crust);
    }

    static float Hash(int i)=>Repeat(Sin(4.71f*i+2.2f)*15632.28f,1);
    static float Ease(float a,float b,float t)=>SmoothStep(0,1,InverseLerp(a,b,t));
    void LateUpdate()
    {
        float t=Time.time-born, u=t/duration;
        if(!cracked && t>=Max(0,duration-.177f))
        {
            cracked=true;
            breakup=TransferAudio.Current.BurnVoice(gameObject,seal?"Buckle":"Splinter",.86f);
        }
        if(impact) impact.pitch=Time.timeScale;
        if(bed)
        {
            bed.pitch=Time.timeScale;
            bed.volume=(seal?.34f:.86f)*(1-Ease(duration-.07f,duration+.55f,t));
        }
        if(breakup) breakup.pitch=Time.timeScale;
        if(crust && obstacle)
        {
            crust.SetVector("_Origin",new Vector4(hit.x,hit.y,hit.z,u));
            // Only remove the original once even the far corners are carbon.
            if(!replaced && u>=.79f)
            {
                replaced=true;
                foreach(var face in faces)
                    if(face) face.sharedMaterials=new[]{crust};
            }
        }
        if(!fxVisible) return;
        if(!view) { spill.enabled=false; return; }
        float flash=Exp(-t*11)+.66f*Exp(-Abs(u-.93f)*34);
        float fade=1-Ease(duration-.18f,duration+.28f,t);
        float grow=Ease(0,.65f,u);
        spill.intensity=(2.2f+4*grow+11*flash+Sin(21*t)+.64f*Sin(43*t))*fade;
        fx.Begin(view);
        if(t<duration+.88f) Draw(t,u,flash,fade,grow);
        else { fxVisible=false; spill.enabled=false; }
        fx.End();
    }

    void Draw(float t,float u,float flash,float fade,float grow)
    {
        var up=Vector3.up;
        var source=hit+normal*.27f;
        fx.Glow(source,scale*(.38f+flash),new Color(3,.5f,.02f,.72f*flash));
        float soot=Ease(.12f,.46f,u)*(1-Ease(duration-.26f,duration+.65f,t));
        if(soot>0)
        {
            for(int i=0;i<9;i++)
            {
                float a=Repeat(t*.68f+Hash(i),1);
                var p=centre+normal*.39f+side*width*(Hash(i+28)-.5f)*1.5f+
                    up*(a*1.58f-.18f)*height;
                fx.Ash(p,(.27f+.43f*a)*scale,(seal?.22f:.35f)*Sin(PI*a)*soot,i*1.38f);
            }
        }
        for(int i=0;i<(seal?38:31) && fade>0;i++)
        {
            float x=Hash(i)*1.78f-.89f;
            float y=Hash(i+107)*1.50f-.75f;
            if(seal)
            {
                // The two lock rails vent before the outer shell breaks.
                x=(i%2==0?1:-1)*(.34f+.115f*x);
                y=Floor(y*4)*.25f+.10f;
            }
            var seat=centre+side*x*width+up*y*height+normal*(.19f+.14f*Hash(i+31));
            float delay=Min(.59f,(seat-source).magnitude*.215f/scale);
            float spread=Ease(delay-.08f,delay+.16f,u);
            float seed=i*4.57f;
            float flicker=.55f+.32f*Sin(t*11+seed)+.13f*Cos(t*23-seed);
            float surge=.74f+.26f*Sin(t*8+seed+2*Cos(t*4-i));
            float power=fade*spread*surge*(1-.86f*Ease(.70f,.98f,u));
            if(power<.005f) continue;
            float length=scale*(.24f+.64f*flicker)*(.52f+.53f*grow)*spread*
                (1-.38f*Ease(.62f,.94f,u))*(seal?.81f:1);
            var rise=up+side*(.29f*Sin(seed+t*5)-x*.23f)+normal*.1f;
            fx.Flame(seat,rise*length,scale*(.12f+.18f*flicker),.86f*power,seed);
            fx.Glow(seat+up*length*.23f,.32f*scale,new Color(2.1f,.19f,.006f,.32f*power));
        }
        // Two volleys of sparks, on strike and fracture, plus lifting cinders.
        for(int i=0;i<100;i++)
        {
            float r=Hash(i+137), x=Hash(i+317)*2-1, y=Hash(i+411)*2-1;
            bool pop=i<18, chip=i>=68;
            float life=pop?t*2.24f:chip?(t-duration+.23f-r*.21f)*1.19f:Repeat(t*(.72f+r)+Hash(i+45),1);
            if(life<0 || life>=1) continue;
            float gain=(1-life)*(pop || chip?1:fade*grow);
            if(gain<=0) continue;
            var basePoint=pop?source:centre+side*x*width*.87f+up*y*height*.83f+normal*.32f;
            Vector3 velocity=side*x*(pop?1.45f:.24f)+up*(pop?y+.43f:chip?.52f+y*.31f:.8f+r)+normal*(.12f+.53f*r);
            var v=velocity-up*(life*(chip?2.6f:pop?.83f:0));
            var p=basePoint+(v*life+side*(.04f*Sin(t*6+i)))*scale;
            var fire=new Color(3.5f,.23f+.63f*r,.013f,gain);
            if(chip)
            {
                // Dark slivers tumble out of the bright breach and cool as they fall.
                var coal=Color.Lerp(new Color(.068f,.035f,.024f),fire,Max(0,1-life*3.5f)*r);
                coal.a=1-Ease(.49f,.98f,life);
                fx.Chip(p,scale*(.026f+.074f*r)*(1-life),t*11+i,coal);
            }
            else fx.Spark(p,v*scale*(pop?.145f:.059f),scale*.018f,fire);
            fx.Glow(p,scale*.048f,new Color(2,.17f,.006f,.51f*gain));
        }
    }
}
