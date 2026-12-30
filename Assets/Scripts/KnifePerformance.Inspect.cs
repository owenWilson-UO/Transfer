using UnityEngine;
using static UnityEngine.Mathf;

internal sealed partial class KnifePerformance
{
    public const float InspectDuration=2.32f;
    readonly Transform middle;
    Vector3 lastPivot;
    float joined;
    Quaternion lastAngle, wristBend=Quaternion.identity;
    float previousInspect=-1;

    static float Lift(float t)=>Ease(0,.34f,t)*(1-Ease(1.94f,InspectDuration,t));

    // Cock the wrist before the finger opens, then follow through past
    // release. The smaller second push leads the middle finger's roll.
    static float WristDrive(float t)
    {
        static float Flick(float u)=>
            -.65f*Ease(-.16f,-.06f,u)+1.65f*Ease(-.06f,.13f,u)-Ease(.13f,.39f,u);
        return Flick(t-.35f)+.78f*Flick(t-.82f);
    }

    public static void InspectReach(float t,ref Vector3 p,ref Quaternion grip,ref float support)
    {
        float lift=Lift(t);
        float pass=Ease(.46f,.94f,t)*(1-Ease(1.04f,1.48f,t));
        float catchAt=Sin(PI*Ease(1.43f,1.84f,t));
        var goal=new Vector3(.244f-.041f*pass+.013f*catchAt,
            -.139f+.019f*Sin(5.8f*t)-.02f*catchAt,.457f+.024f*pass);
        var palm=Quaternion.LookRotation(new Vector3(-.36f,-.15f,-.94f),new Vector3(-.76f,.62f,.26f));
        var turn=Quaternion.AngleAxis(-15*pass+14*catchAt,Vector3.forward)*
            palm*Quaternion.AngleAxis(27*pass-13*catchAt,Vector3.up);
        float push=WristDrive(t), follow=WristDrive(t-.06f);
        turn*=Quaternion.Euler(1.5f*follow,-6*follow,-2*push);
        goal+=new Vector3(-.005f*push,.006f*follow,.004f*push);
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

    // Integrate one smooth speed ramp at each end of the two revolutions.
    // Crossing from one finger to the next never restarts the spin.
    static float InspectTurns(float t)
    {
        const float duration=1.22f, ramp=.12f;
        float elapsed=Clamp(t-.35f,0,duration);
        float edge=Min(elapsed,duration-elapsed);
        float u=edge/ramp;
        float travel=edge<ramp?edge*u*u*(1-.5f*u):edge-.5f*ramp;
        float turns=2*travel/(duration-ramp);
        return elapsed<duration*.5f?turns:2-turns;
    }

    public void Inspect(Transform blade,Transform view,float t)
    {
        float lift=Lift(t);
        // Bend after the arm solve so the cuff trails the hand. All grip
        // sockets and finger contacts below inherit the same wrist pose.
        wristBend=Quaternion.Euler(4*WristDrive(t-.06f)*lift,0,-8*WristDrive(t)*lift);
        wrist.localRotation*=wristBend;
        float turns=InspectTurns(t);
        float orbit=2*PI*turns;
        float pass=Ease(.69f,.81f,turns)*(1-Ease(1.68f,1.80f,turns));
        float release=Ease(.18f,.36f,t)*(1-Ease(1.56f,1.72f,t));
        float open=Ease(.19f,.35f,t)*(1-Ease(1.57f,1.71f,t));
        float thumbOut=Ease(.17f,.36f,t)*(1-Ease(1.55f,1.69f,t));
        float trail=Ease(.53f,.75f,turns)*(1-Ease(.78f,1.00f,turns));
        float take=Ease(.48f,.73f,turns)*(1-Ease(1.69f,1.83f,turns));
        float lead=1-Ease(.76f,1.01f,turns)*(1-Ease(1.59f,1.75f,turns));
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
        // Load the index against the grip, then flick out before the blade
        // reaches cruising speed. The middle finger leads the second pass.
        float load=Ease(.22f,.31f,t)*(1-Ease(.31f,.45f,t));
        float flick=Ease(.29f,.43f,t)*(1-Ease(.43f,.61f,t));
        float drive=Ease(.66f,.79f,turns)*(1-Ease(.79f,1.02f,turns));
        float flex=.13f*Cos(orbit);
        var first=Hook(index,palm,open*lead,-.40f+.18f*load-.19f*flick,flex+.17f*load-.12f*flick);
        var second=Hook(middle,palm,open*take,.10f+.32f*Sin(PI*take),-flex+.17f*drive);
        for(int j=1;j<digits.Length;j++)
            if(digits[j]) displayed[j]=digits[j].localRotation;

        // Roll along the handle. Give it a little clearance as it coasts
        // off each pad, then seat it on the opposite side for the catch.
        var turn=palm*Quaternion.AngleAxis(-360*turns,Vector3.forward);
        float coast=Sin(PI*Ease(.04f,.69f,turns))+Sin(PI*Ease(.85f,1.67f,turns));
        var radius=turn*Vector3.down*(.022f+.004f*coast);
        var pad=Vector3.Lerp(first+radius,second-radius,pass);
        // Cross the gap on a short free arc so pulling a finger away can't
        // yank the knife sideways. Measure the gap from the two knuckles.
        float crossing=turns<1.25f?turns-.75f:turns-1.75f;
        float freeArc=1-Ease(0,.13f,Abs(crossing));
        var bridge=(index.parent.parent.position+middle.parent.parent.position)*.5f+
            palm*new Vector3(-.008f,.034f-.008f*drive,.056f);
        pad=Vector3.Lerp(pad,bridge,freeArc);
        float slip=-.008f*Ease(0,.62f,turns)+.018f*Ease(.93f,1.62f,turns)
            -.010f*Ease(1.85f,2,turns);
        pad+=turn*Vector3.right*(slip-.007f*flick);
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
        // The arm snapshot carries the forearm pose. Unwind the extra
        // joint bend as the fingers meet the normal throw grip.
        wrist.localRotation*=Quaternion.Slerp(wristBend,Quaternion.identity,Ease(0,.114f,held));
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
