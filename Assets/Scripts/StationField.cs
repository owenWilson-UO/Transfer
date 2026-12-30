using UnityEngine;
using static UnityEngine.Mathf;

[DefaultExecutionOrder(180)]
public sealed class StationField : MonoBehaviour
{
    SignalMesh rings;
    Transform target,view;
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
    public static void Receive(Transform camera,Transform wrist,AbilityFX.Effect kind)
    {
        if(!wrist) return;
        var field=new GameObject("Module reception").AddComponent<StationField>();
        field.transform.SetParent(camera,false);
        field.receiving=true;
        field.birth=Time.time;
        field.target=wrist;
        field.view=camera;
        field.tint=kind==AbilityFX.Effect.Transfer?new(.08f,.79f,1.8f):
            kind==AbilityFX.Effect.Psylink?new(.85f,.22f,1.8f):new(1.8f,.42f,.07f);
        field.rings=new SignalMesh(field.transform);
    }
    void LateUpdate()
    {
        if(!view) return;
        float age=Time.time-birth;
        if(receiving && (!target || age>.78f)){Destroy(gameObject);return;}
        rings.Begin(view);
        if(receiving)
        {
            // Converge from the pickup toward the moving wrist. The actual
            // ability is granted by its original trigger, even at full speed.
            Vector3 wrist=target.position+view.up*.034f;
            float fade=1-SmoothStep(0,1,InverseLerp(.47f,.77f,age));
            for(int i=0;i<3;i++)
            {
                float u=SmoothStep(0,1,InverseLerp(i*.06f,.4f+i*.06f,age));
                var p=Vector3.Lerp(view.position+view.forward*.94f,wrist,u);
                p.y+=.09f*Sin(PI*u);
                rings.Arc(p,view.right,view.up,Lerp(.14f,.064f,u)+.02f*i,.004f,age*8+i*2,1.67f,tint*fade,16);
                rings.Glow(p,.12f,tint*(.13f*fade));
            }
            for(int i=0;i<12;i++)
            {
                float a=i*2.4f,u=Clamp01((age-.23f)*3);
                Vector3 dir=view.right*Cos(a)+view.up*Sin(a);
                rings.Spark(wrist+dir*(.04f+.12f*u),dir*.022f,.003f,tint*(Sin(u*PI)*fade));
            }
        }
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
