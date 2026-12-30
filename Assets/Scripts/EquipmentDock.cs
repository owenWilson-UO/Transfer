using TMPro;
using UnityEngine;
using static UnityEngine.Mathf;
using Effect=AbilityFX.Effect;

// The room presents the instrument. Only its original pickup awards it.
public sealed class EquipmentDock : MonoBehaviour
{
    public MonoBehaviour pickup;
    public Transform carrier;
    public Transform[] actuators;
    public TMP_Text indicator;
    public Light taskLight;
    public Transform sample;
    public Vector3 travel;
    Vector3 datum;

    void Awake()
    {
        if(sample) datum=sample.localPosition;
    }
    public Transform Instrument { get; private set; }
    Transform runner,view;
    Effect kind;
    SignalMesh field;
    float opening,release;
    bool taken;

    public void Load(Effect type)
    {
        var actor=FindAnyObjectByType<TransferThrowable>();
        runner=actor.transform;
        view=actor.cam;
        kind=type;
        Instrument=LabTool.DisplayModel(kind,carrier).transform;
        var centre=Instrument.GetComponent<MeshFilter>().sharedMesh.bounds.center;
        Instrument.localRotation=Quaternion.identity;
        Instrument.localPosition=-centre*Instrument.localScale.x;
        field=new SignalMesh(transform);
        indicator.text="STANDBY";
        Pose(0,0);
    }

    public Transform Issue()
    {
        var model=Instrument;
        if(model) model.SetParent(null,true);
        Instrument=null;
        Empty();
        return model;
    }

    void Empty()
    {
        taken=true;
        if(Instrument) Destroy(Instrument.gameObject);
        if(field!=null) {field.Begin(view);field.End();}
        indicator.text="ISSUED";
    }

    void OnDestroy()=>field?.Dispose();

    void Update()
    {
        if(sample)
        {
            float phase=Time.time*(travel.y>0?1.87f:4.19f);
            sample.localPosition=datum+travel*Sin(phase);
            if(travel.y>0) sample.localRotation=Quaternion.Euler(0,phase*13,4*Cos(phase));
        }
        // An already learned pickup deactivates itself during Start.
        if(!taken && !Instrument)
        {
            Empty();
            release=1;
            taskLight.intensity=0;
            return;
        }
        if(release>=1) return;
        float distance=runner?(runner.position-transform.position-Vector3.up).sqrMagnitude:0;
        if(distance>400 && opening<=0 && !taken) return;
        bool near=distance<(opening>0?30:25);
        float old=opening;
        opening=MoveTowards(opening,near && !taken?1:0,Time.deltaTime*1.9f);
        if(!taken && old!=opening)
            indicator.text=opening==1?"READY":opening==0?"STANDBY":"SYNC";
        if(taken) release=MoveTowards(release,1,Time.deltaTime*1.65f);
        float u=SmoothStep(0,1,opening);
        Pose(u,Time.time);
        taskLight.intensity=(.26f+.68f*u+.04f*Sin(5*Time.time))*(1-release);
        if(!taken) Draw(u,Time.time);
    }

    void Pose(float u,float t)
    {
        float bob=.009f*Sin(t*2.6f);
        if(kind==Effect.Transfer)
        {
            carrier.localPosition=new(0,1.51f+bob,-.16f-.95f*u);
            carrier.localRotation=Quaternion.Euler(0,14*Sin(t*1.3f),-32+22*u);
            actuators[0].localRotation=Quaternion.Euler(0,0,-13*(1-u));
            actuators[1].localRotation=Quaternion.Euler(0,0,13*(1-u));
        }
        else if(kind==Effect.Ignition)
        {
            carrier.localPosition=new(0,1.23f+.27f*u+bob,-.49f-.48f*u);
            carrier.localRotation=Quaternion.Euler(0,8*Sin(t),-76+38*u);
            for(int i=0;i<2;i++)
                actuators[i].localPosition=Vector3.right*((i==0?-1:1)*u*.24f);
        }
        else
        {
            carrier.localPosition=new(0,1.5f+bob,-.31f-.81f*u);
            carrier.localRotation=Quaternion.Euler(0,12*Sin(1.6f*t),-t*45);
            for(int i=0;i<3;i++)
                actuators[i].localPosition=Vector3.back*(.24f*u);
        }
    }

    void Draw(float u,float t)
    {
        field.Begin(view);
        var c=carrier.position;
        var x=transform.right;
        var y=transform.up;
        if(kind==Effect.Transfer)
        {
            Color ice=new(.03f,.77f,1.9f,.86f);
            var axis=transform.TransformPoint(0,1.51f,-.06f);
            for(int i=0;i<3;i++)
            {
                float a=2.0944f*i+t;
                field.Arc(axis,x,y,.44f,.006f,a,1.37f,ice,22);
                var p=axis+.44f*(x*Cos(a)+y*Sin(a));
                field.Glow(p,.058f,ice);
                Vector3 end=c+carrier.up*((i-1)*.117f);
                for(int k=0;k<=12;k++)
                {
                    float r=k/12f;
                    var q=Vector3.Lerp(p,end,r)+Sin(r*PI)*.021f*(x*Sin(41*k+29*t)+y*Cos(17*k-37*t));
                    field.Stroke(q,end-p,.0038f,ice,k==0);
                }
            }
        }
        else if(kind==Effect.Ignition)
        {
            Color heat=new(2.2f,.42f,.022f,.83f);
            var hearth=transform.TransformPoint(0,1.04f,-.49f);
            for(int i=0;i<20;i++)
            {
                float a=i*2.4f;
                float v=Repeat(i*.701f+t*(.65f+.1f*Cos(a)),1);
                var p=hearth+x*(.29f*Sin(a+v*.6f))+transform.forward*.18f*Cos(a)+y*(.59f*v);
                field.Spark(p,(y+x*.26f*Cos(a))*.053f,.006f*(1-v),heat);
                if(i<10) field.Flame(hearth+x*.24f*Sin(a)+transform.forward*.12f*Cos(a),
                    y*(.134f+.053f*Sin(t*7+a)),.047f,.7f,i);
            }
            field.Glow(hearth,.3f,heat*.48f);
        }
        else
        {
            Color violet=new(.91f,.21f,2,.9f);
            for(int i=0;i<3;i++)
            {
                var p=actuators[i].GetChild(0).position;
                field.Glow(p,.077f,violet);
                var end=c+carrier.rotation*Quaternion.Euler(0,0,120*i)*Vector3.up*.05f;
                var tangent=end-p;
                for(int k=0;k<=16;k++)
                {
                    float f=k/16f;
                    var q=p+tangent*f+y*(.033f*Sin(f*PI)*Sin(9*f+5*t+i));
                    field.Stroke(q,tangent,.005f,violet,k==0);
                    if(k==(int)(Repeat(t*1.7f+i*.3f,1)*16)) field.Glow(q,.046f,violet);
                }
            }
        }
        field.End();
    }
}
