using UnityEngine;
using static UnityEngine.Mathf;

internal sealed partial class KnifePerformance
{
    public const float InspectDuration=2.32f;
    readonly Transform middle,ring;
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
            -.142f+.019f*Sin(5.8f*t)-.02f*catchAt,.457f+.024f*pass);
        var palm=Quaternion.LookRotation(new Vector3(-.36f,-.15f,-.94f),new Vector3(-.76f,.62f,.26f));
        var turn=Quaternion.AngleAxis(-21*pass+14*catchAt,Vector3.forward)*
            palm*Quaternion.AngleAxis(65*pass-13*catchAt,Vector3.up);
        p=Vector3.Lerp(p,goal,lift);
        grip=Quaternion.Slerp(grip,turn,lift);
        support=lift;
    }

    // Carry the handle on the live finger pads. Each pass changes which
    // finger curls under the grip and which opens to let the handle through.
    public void Inspect(Transform blade,Transform view,float t)
    {
        float lift=Lift(t);
        float roll=Ease(.29f,.89f,t)+Ease(.84f,1.52f,t);
        float exchange=Ease(.48f,.81f,t)*(1-Ease(1.01f,1.37f,t));
        float release=Ease(.23f,.43f,t)*(1-Ease(1.52f,1.73f,t));
        float orbit=2*PI*roll;
        for(int j=1;j<digits.Length;j++)
        {
            var joint=digits[j];
            if(!joint) continue;
            string name=pose.bones[j];
            float curl=name.Contains("Index")?.17f+.14f*Cos(orbit):
                name.Contains("Middle")?.19f-.16f*Cos(orbit):
                name.Contains("Ring")?.56f-.43f*exchange:
                name.Contains("Thumb")?.12f+.18f*Sin(orbit):.74f;
            var spread=Quaternion.Slerp(channel.Sample(j,28),channel.Sample(j,25),curl);
            var key=Quaternion.Slerp(pose.Sample(j,0),spread,release);
            displayed[j]=joint.localRotation=Quaternion.Slerp(joint.localRotation,key,lift);
        }

        var upper=(index.position+middle.position)*.5f;
        var lower=(middle.position+ring.position)*.5f;
        var pad=Vector3.Lerp(upper,lower,exchange);
        var pivot=Vector3.Lerp(handle.position,pad,release);
        pivot+=view.TransformDirection(new Vector3(.012f*Cos(orbit),.016f*Sin(orbit),-.016f-.022f*Cos(orbit)))*release;
        float settle=Sin(PI*Ease(1.51f,1.87f,t));
        var start=Quaternion.Slerp(handle.rotation,view.rotation*Quaternion.Euler(0,17,32),release);
        var spin=Quaternion.AngleAxis(roll*360+settle*13,view.forward)*start;
        var angle=spin*Quaternion.Euler(31*Sin(orbit)*release,26*Sin(orbit*.5f),0);
        var point=pivot+angle*Vector3.up*(Abs(blade.lossyScale.y)*.073f);
        blade.SetPositionAndRotation(point,angle);
        lastPivot=view.InverseTransformPoint(pivot);
        joined=0;
        lastAngle=Quaternion.Inverse(view.rotation)*angle;
        if(t<previousInspect) previousInspect=-1;
        if(previousInspect<.32f && t>=.32f || previousInspect<.94f && t>=.94f)
            TransferAudio.Current.Channel(true,3);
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
