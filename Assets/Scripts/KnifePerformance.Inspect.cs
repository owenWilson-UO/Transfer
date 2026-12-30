using UnityEngine;
using static UnityEngine.Mathf;

internal sealed partial class KnifePerformance
{
    public const float InspectDuration=2.32f;
    readonly Transform middle;
    Vector3 lastPivot;
    float joined;
    Quaternion lastAngle;
    float previousInspect=-1;

    static float Lift(float t)=>Ease(0,.34f,t)*(1-Ease(1.94f,InspectDuration,t));

    public static void InspectReach(float t,ref Vector3 p,ref Quaternion grip,ref float support)
    {
        float lift=Lift(t);
        float pass=Ease(.46f,.94f,t)*(1-Ease(1.04f,1.48f,t));
        float catchAt=Sin(PI*Ease(1.43f,1.84f,t));
        var goal=new Vector3(.244f-.041f*pass+.013f*catchAt,
            -.139f+.019f*Sin(5.8f*t)-.02f*catchAt,.457f+.024f*pass);
        var palm=Quaternion.LookRotation(new Vector3(-.36f,-.15f,-.94f),new Vector3(-.76f,.62f,.26f));
        var turn=Quaternion.AngleAxis(-21*pass+14*catchAt,Vector3.forward)*
            palm*Quaternion.AngleAxis(43*pass-13*catchAt,Vector3.up);
        p=Vector3.Lerp(p,goal,lift);
        grip=Quaternion.Slerp(grip,turn,lift);
        support=lift;
    }

    // The shaft travels round the side of the distal joint. The other
    // finger reaches through the gap at 3/4 and 1 3/4 turns to take the load.
    static Vector3 Hook(Transform tip,Quaternion palm,float weight,float spread,float flex)
    {
        var mid=tip.parent;
        Aim(mid.parent,new Vector3(spread,.76f-flex,.61f+flex));
        Aim(mid,new Vector3(.53f*spread,.28f-flex,.95f));
        Aim(tip,new Vector3(0,-.09f-flex,1));
        return tip.position+tip.up*.007f;

        void Aim(Transform joint,Vector3 direction)
        {
            var turn=Quaternion.FromToRotation(joint.up,palm*direction);
            joint.rotation=Quaternion.Slerp(Quaternion.identity,turn,weight)*joint.rotation;
        }
    }

    public void Inspect(Transform blade,Transform view,float t)
    {
        float lift=Lift(t);
        float turns=.75f*Ease(.35f,.84f,t)+Ease(.80f,1.39f,t)+.25f*Ease(1.34f,1.57f,t);
        float orbit=2*PI*turns;
        float pass=Ease(.76f,.88f,t)*(1-Ease(1.30f,1.43f,t));
        float release=Ease(.18f,.36f,t)*(1-Ease(1.56f,1.72f,t));
        float open=Ease(.19f,.35f,t)*(1-Ease(1.57f,1.71f,t));
        float thumbOut=Ease(.17f,.36f,t)*(1-Ease(1.55f,1.69f,t));
        float trail=Ease(.69f,.82f,t)*(1-Ease(.84f,.99f,t));
        float take=Ease(.65f,.81f,t)*(1-Ease(1.33f,1.45f,t));
        float lead=1-Ease(.83f,1.0f,t)*(1-Ease(1.26f,1.38f,t));
        for(int j=1;j<digits.Length;j++)
        {
            var joint=digits[j];
            if(!joint) continue;
            string name=pose.bones[j];
            float curl=name.Contains("Ring")?.04f+.16f*trail:
                name.Contains("Pinky")?.075f+.18f*trail:0;
            var spread=Quaternion.Slerp(channel.Sample(j,28),channel.Sample(j,25),curl);
            float free=name.Contains("Thumb")?thumbOut:open;
            if(name.Contains("Pinky")) free=Lerp(.052f,1,Ease(.16f,.31f,t)*(1-Ease(1.61f,1.73f,t)));
            var key=Quaternion.Slerp(pose.Sample(j,0),spread,free);
            if(j==thumbRoot)
                key=Quaternion.AngleAxis(34*Sin(PI*thumbOut)+19*thumbOut,Vector3.forward)*key;
            joint.localRotation=Quaternion.Slerp(joint.localRotation,key,lift);
        }

        var palm=wrist.rotation;
        float flex=.16f*Cos(orbit);
        var first=Hook(index,palm,open*lead,-.40f,flex);
        var second=Hook(middle,palm,open*take,.10f+.32f*Sin(PI*take),-flex);
        for(int j=1;j<digits.Length;j++)
            if(digits[j]) displayed[j]=digits[j].localRotation;

        // Use opposite sides of the same handle at each handoff. The
        // 22 mm offset accounts for the grip half-width and finger pad.
        var turn=palm*Quaternion.AngleAxis(-360*turns,Vector3.forward);
        var radius=turn*Vector3.down*.022f;
        var pad=Vector3.Lerp(first+radius,second-radius,pass);
        // Lift the handle out of the closing palm before it starts to turn.
        var pivot=Vector3.Lerp(handle.position,pad,release)+wrist.up*(.004f*Sin(PI*open));
        var angle=Quaternion.Slerp(handle.rotation,turn*Quaternion.LookRotation(Vector3.back,Vector3.left),release);
        var point=pivot+angle*Vector3.up*(Abs(blade.lossyScale.y)*.073f);
        blade.SetPositionAndRotation(point,angle);
        lastPivot=view.InverseTransformPoint(pivot);
        joined=0;
        lastAngle=Quaternion.Inverse(view.rotation)*angle;
        if(t<previousInspect) previousInspect=-1;
        if(previousInspect<1.69f && t>=1.69f) TransferAudio.Current.Channel(true,4);
        previousInspect=t;
    }

    // Place() just solved the ordinary windup for this frame. Meet its
    // moving handle before the original .155 second flip leaves the palm.
    public void JoinFlip(Transform blade,Transform view,float held)
    {
        if(held>=.144f || !blade || joined>=1) return;
        float blend=Ease(0,.144f,held);
        // Transport the grip, not the blade centre. Resolve the remaining
        // turn from the last frame so a moving wrist cannot reverse a half turn.
        var pivot=Vector3.Lerp(view.TransformPoint(lastPivot),handle.position,Ease(0,.114f,held));
        var angle=Quaternion.Slerp(view.rotation*lastAngle,blade.rotation,
            InverseLerp(joined,1,blend));
        lastAngle=Quaternion.Inverse(view.rotation)*angle;
        joined=blend;
        blade.SetPositionAndRotation(pivot+angle*Vector3.up*(Abs(blade.lossyScale.y)*.073f),angle);
    }
}
