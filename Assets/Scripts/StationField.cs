using UnityEngine;
using static UnityEngine.Mathf;

[DefaultExecutionOrder(180)]
public sealed class StationField : MonoBehaviour
{
    SignalMesh rings;
    Transform instrument,view;
    FirstPersonMotion motion;
    AbilityFX.Effect kind;
    Vector3 start,scale,centre;
    Quaternion facing;
    AudioSource catchSound;
    bool seated;
    float birth;
    Color tint;
    bool receiving;
    public static void Create(Transform parent,Color color)
    {
        var effect=parent.gameObject.AddComponent<StationField>();
        var actor=FindAnyObjectByType<TransferThrowable>();
        if(actor) effect.view=actor.cam;
        effect.tint=color;
        effect.rings=new SignalMesh(parent);
    }
    public static void Receive(Transform camera,FirstPersonMotion motion,AbilityFX.Effect kind,Transform model)
    {
        motion.Receive(kind);
        var field=new GameObject("Module reception").AddComponent<StationField>();
        field.transform.SetParent(camera,false);
        field.receiving=true;
        field.birth=Time.time;
        field.motion=motion;
        field.view=camera;
        field.kind=kind;
        field.instrument=model;
        field.start=camera.position+camera.forward*.93f;
        if(model)
        {
            field.centre=model.GetComponent<MeshFilter>().sharedMesh.bounds.center;
            field.start=model.TransformPoint(field.centre);
            field.facing=model.rotation;
            field.scale=model.localScale;
            model.SetParent(field.transform,true);
        }
        field.tint=kind==AbilityFX.Effect.Transfer?new(.08f,.79f,1.8f):
            kind==AbilityFX.Effect.Psylink?new(.85f,.22f,1.8f):new(1.8f,.42f,.07f);
        field.rings=new SignalMesh(field.transform);
        field.catchSound=field.gameObject.AddComponent<AudioSource>();
        field.catchSound.clip=Resources.Load<AudioClip>("Cues/"+(kind==AbilityFX.Effect.Transfer?"Contact":
            kind==AbilityFX.Effect.Ignition?"Tick":"Link"));
        field.catchSound.volume=.31f;
        field.catchSound.pitch=kind==AbilityFX.Effect.Ignition?.74f:1.16f;
    }
    static float Rise(float a,float b,float t)=>SmoothStep(0,1,InverseLerp(a,b,t));
    void Intake(float age)
    {
        bool arc=kind==AbilityFX.Effect.Transfer, heat=kind==AbilityFX.Effect.Ignition;
        bool link=kind==AbilityFX.Effect.Psylink;
        float contact=arc?.482f:heat?.47f:PsylinkGesture.SeatAt;
        float approach=link?contact-.24f:contact;
        float u=Rise(.036f,approach,age);
        var end=motion.IssueContact;
        float lift=4*u*(1-u);
        var pos=Vector3.Lerp(start,end,u)+view.up*(lift*(arc?.196f:heat?.096f:.108f))
            +view.right*(lift*(arc?.071f:heat?-.06f:-.037f));
        float shrink=Rise(.124f,approach,age);
        if(link)
        {
            float depth=1-Rise(approach,contact,age);
            pos+=motion.Receiver.Normal*(.059f*u*depth);
        }
        if(instrument)
        {
            var rotation=link?motion.Receiver.SeatedRotation:view.rotation*Quaternion.Euler(0,0,arc?-126:-182);
            instrument.rotation=Quaternion.Slerp(facing,rotation,u);
            instrument.localScale=link?Vector3.Lerp(scale,Vector3.one*PsylinkGesture.SeatedSize,shrink):scale*(1-shrink);
            instrument.position=pos-instrument.TransformVector(centre);
            if(age>=contact) {instrument.gameObject.SetActive(false);Destroy(instrument.gameObject);instrument=null;}
        }
        if(!seated && age>=contact)
        {
            seated=true;
            if(catchSound.clip) catchSound.Play();
        }
        float fade=1-Rise(contact+.045f,contact+.37f,age);
        if(link) fade*=1-Rise(.29f,contact,age);
        if(fade<=0 && (!link || age>=contact+.27f)) return;
        var x=view.right;var y=view.up;
        float radius=Lerp(arc?.205f:heat?.132f:.09f,.024f,shrink);
        if(arc)
        {
            // The two polarities spiral into the first capacitor.
            for(int i=0;i<2;i++)
            {
                float angle=age*11+i*PI;
                var p=pos+radius*(x*Cos(angle)+y*Sin(angle));
                rings.Arc(pos,x,y,radius,.003f,angle,1.61f,tint*fade,19);
                for(int j=0;j<=10;j++)
                {
                    float f=j*.1f;
                    var q=Vector3.Lerp(p,end,f)+.012f*Sin(PI*f)*(x*Cos(34*j+age*58)+y*Sin(27*j+age*76));
                    rings.Stroke(q,end-p,.0024f,tint*(fade*Rise(.105f,.235f,age)),j==0);
                }
            }
        }
        else if(heat)
        {
            float flash=Sin(PI*Rise(.235f,.822f,age));
            rings.Flame(end,y*(.079f*flash),.018f,flash,.75f);
            for(int i=0;i<14;i++)
            {
                float f=Repeat(i*.713f+age*2,1);
                var tail=y*(.08f*f)+x*(.045f*Cos(i*2.4f+f));
                rings.Spark(pos+tail*fade,tail*.32f,.003f,tint*(fade*(1-f)));
            }
        }
        else
        {
            for(int i=0;i<3;i++)
            {
                float a=age*9+i*2*PI/3;
                var d=x*Cos(a)+y*Sin(a);
                rings.Arc(pos,x,y,radius,.0028f,a,1.28f,tint*fade,12);
                rings.Glow(pos+d*radius,.023f,tint*fade);
            }
        }
        rings.Glow(pos,radius*1.5f,tint*(fade*.34f));
        float impact=Rise(contact,contact+.27f,age);
        if(impact>0 && impact<1)
            rings.Arc(end,x,y,.016f+.058f*impact,.0025f,age,PI*2,tint*(1-impact),32);
    }
    void LateUpdate()
    {
        if(!view) return;
        float age=Time.time-birth;
        if(receiving && (!motion || !motion.Receiving(kind) || age>1.18f))
        {
            gameObject.SetActive(false);
            Destroy(gameObject);return;
        }
        rings.Begin(view);
        if(receiving) Intake(age);
        else
        {
            var p=transform.position;
            var direction=Vector3.ProjectOnPlane(view.position-p,Vector3.up).normalized;
            Vector3 axis=Vector3.Cross(direction,Vector3.up);
            for(int i=0;i<3;i++)
            {
                float phase=2*PI*i/3;
                rings.Arc(p,axis,Vector3.up,.57f,.017f,phase+age*.63f,1.78f,tint,24);
                rings.Arc(p,axis,Vector3.up,.63f,.006f,phase-age*.38f,1.37f,tint,18);
                rings.Arc(p-Vector3.up*.72f,Vector3.right,Vector3.forward,.78f,.031f,phase+age*.74f,1.94f,tint,18);
            }
            for(int i=0;i<20;i++)
            {
                float a=i*2.4f+age*.53f,u=Repeat(age*.62f+i*.173f,1);
                Vector3 spot=p+new Vector3(.52f*Cos(a),u*1.52f-.7f,.52f*Sin(a));
                rings.Spark(spot,Vector3.up*.067f,.009f,tint*Sin(u*PI));
            }
        }
        rings.End();
    }
    void OnDestroy()=>rings?.Dispose();
}
