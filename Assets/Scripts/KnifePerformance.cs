using UnityEngine;
using static UnityEngine.Mathf;

// Camera-relative staging only. No rigidbody or secondary knife is created.
internal sealed partial class KnifePerformance
{
    public static readonly Quaternion Right=Quaternion.LookRotation(
        new Vector3(-.76f,0,-.65f),new Vector3(-.65f,.19f,.76f));
    readonly GripKeys channel;
    readonly Quaternion[] snapshot,displayed;
    bool sampled;
    readonly Transform index,thumb;
    readonly int indexRoot,thumbRoot;
    public Vector3 Tip=>index.position+index.up*.022f;
    public Vector3 Thumb=>thumb.position+thumb.up*.022f;
    readonly GripKeys pose;
    readonly Transform[] digits;
    readonly float[] slideMask;
    readonly Transform wrist,handle,catchPoint;
    readonly bool right;
    Transform mesh;
    Vector3 rest,restScale;
    Quaternion restRotation;

    static Transform Socket(Transform parent,string label,Vector3 point,Quaternion rotation)
    {
        var t=new GameObject(label).transform;
        t.SetParent(parent,false);
        t.SetLocalPositionAndRotation(point,rotation);
        return t;
    }

    public KnifePerformance(Transform hand,bool throwing)
    {
        wrist=hand;
        right=throwing;
        if(right)
        {
            var face=Quaternion.Inverse(Right)*Quaternion.Euler(0,14,0);
            handle=Socket(wrist,"Handle grip",new Vector3(-.010f,.082f,.033f),face);
            catchPoint=Socket(wrist,"Blade pinch",new Vector3(-.043f,.1095f,.0548f),
                Quaternion.Inverse(Right)*Quaternion.AngleAxis(180,Vector3.forward)*Quaternion.Euler(0,32,0));
        }
        pose=Resources.Load<GripKeys>("BladeGrip");
        channel=Resources.Load<GripKeys>("ChannelHands");
        var prefix="mixamorig8:"+(right?"Right":"Left")+"Hand";
        Transform End(string d)=>wrist.Find(prefix+d+"1/"+prefix+d+"2/"+prefix+d+"3");
        index=End("Index");
        thumb=End("Thumb");
        if(right) { middle=End("Middle"); ring=End("Ring"); }
        snapshot=new Quaternion[pose.bones.Length];
        displayed=new Quaternion[snapshot.Length];
        var bones=wrist.GetComponentsInChildren<Transform>(true);
        digits=new Transform[pose.bones.Length];
        slideMask=new float[digits.Length];
        for(int j=1;j<digits.Length;j++)
        {
            string name=pose.bones[j];
            digits[j]=System.Array.Find(bones,b=>b.name==name);
            if(!right || !digits[j]) continue;
            if(name==prefix+"Index1") indexRoot=j;
            if(name==prefix+"Thumb1") thumbRoot=j;
            if(name.StartsWith(prefix+"Index")) slideMask[j]=.98f;
            else if(name.StartsWith(prefix+"Middle")) slideMask[j]=.9f;
        }
    }

    static float Ease(float a,float b,float t)=>SmoothStep(0,1,InverseLerp(a,b,t));

    // Solve from the actual pinch socket. Roll the flat into the vertical
    // flight plane, then pitch about camera right without unwinding the wrist.
    public static Quaternion ThrowPlane(float pitch)=>
        Quaternion.AngleAxis(pitch,Vector3.right)*Quaternion.LookRotation(Vector3.right,Vector3.forward);

    // Lift the pinch above the cuff with the thumb on the inside. The blade
    // pivots between the finger pads as the wrist turns, not around the palm.
    static readonly Quaternion PinchWrist=Quaternion.LookRotation(
        new Vector3(-.96f,-.09f,.25f),new Vector3(.08f,.68f,.74f));
    public static Quaternion ThrowWrist(float pitch)=>
        Quaternion.AngleAxis((pitch-90)*WristShare,Vector3.right)*PinchWrist;
    const float WristShare=.42f;

    public const float ReleasePitch=67f;

    public Quaternion Wrist(float wind,float age)
    {
        if(!right || !pose) return Quaternion.identity;
        float frame=age<.5f?30+60*age:wind*30;
        return Quaternion.Inverse(pose.Sample(0,0))*pose.Sample(0,frame);
    }

    public void Remember()
    {
        for(int j=1;j<digits.Length;j++)
            if(digits[j]) snapshot[j]=sampled?displayed[j]:digits[j].localRotation;
    }

    // Sample the same skeleton for the expressive open hand and the original
    // flip. On interruption the source is the actual last displayed pose.
    public void Articulate(float time,float drive,float fist,float brace,float slideFingers,float glide,float weight,float held,
        float phase,float attack,float point,float recovery,float cancel)
    {
        for(int j=1;j<digits.Length;j++)
        {
            var t=digits[j];
            if(!t) continue;
            float breath=5+4.9f*Sin(time*(right?1.57f:1.31f)+j*.14f);
            var rest=Quaternion.Slerp(channel.Sample(j,breath),channel.Sample(j,20),drive);
            // Blender frame 26. Keep the fist underneath the independent
            // slide, airborne and weapon layers so each can open the hand.
            if(fist>0) rest=Quaternion.Slerp(rest,channel.Sample(j,25),fist);
            // Use the keyed open pose for just the two leading fingers.
            // Apply to rest so the cast and its release retain their own grip.
            float open=Lerp(brace,1,slideFingers*slideMask[j]);
            rest=Quaternion.Slerp(rest,channel.Sample(j,30),open);
            // Frame 29 spreads the digits without flexing into the wall.
            if(glide>0) rest=Quaternion.Slerp(rest,channel.Sample(j,28),glide);
            var key=rest;
            if(attack>=0)
            {
                var full=channel.Sample(j,45);
                // Fan the pointing finger towards the reticle and tuck the
                // thumb below its silhouette, keeping the palm on the cuff.
                if(right && j==indexRoot)
                    full=Quaternion.FromToRotation(Vector3.up,new Vector3(.085f,.87f,.495f))*full;
                if(right && j==thumbRoot)
                    full=Quaternion.AngleAxis(-15,Vector3.right)*full;
                key=Quaternion.Slerp(snapshot[j],full,point);
                key=Quaternion.Slerp(key,rest,recovery);
            }
            else if(held>0)
            {
                var receive=channel.Sample(j,right?30:43+2*Sin(time*2.6f));
                if(right) receive=Quaternion.Slerp(receive,pose.Sample(j,phase*30),Ease(.048f,.14f,held));
                key=Quaternion.Slerp(snapshot[j],receive,Ease(0,right?.063f:.13f,held));
            }
            else if(cancel>0) key=Quaternion.Slerp(rest,snapshot[j],cancel);
            displayed[j]=t.localRotation=Quaternion.Slerp(t.localRotation,key,weight);
        }
        // Oppose the pads across the flat during the turn. Snapshot these
        // corrected joints too, so opening the hand never resets the pinch.
        if(right && held>.316f && attack<0 && indexRoot!=0 && thumbRoot!=0)
        {
            float settle=Ease(.316f,.35f,held)*weight;
            var side=wrist.rotation*Quaternion.Inverse(PinchWrist)*Vector3.right;
            AimPad(indexRoot,Tip,catchPoint.position+side*.003f,settle);
            AimPad(thumbRoot,Thumb,catchPoint.position-side*.003f,settle);
            // Close the second joints on the live midpoint without
            // stretching either finger or shifting the wrist.
            var centre=(Tip+Thumb)*.5f;
            AimPad(indexRoot+1,Tip,centre+side*.002f,settle);
            AimPad(thumbRoot+1,Thumb,centre-side*.002f,settle);
        }
        sampled=true;
    }

    void AimPad(int j,Vector3 tip,Vector3 target,float weight)
    {
        var joint=digits[j];
        var turn=Quaternion.FromToRotation(tip-joint.position,target-joint.position);
        joint.rotation=Quaternion.RotateTowards(Quaternion.identity,turn,13*weight)*joint.rotation;
        displayed[j]=joint.localRotation;
    }

    public void Accept(AbilityFX.Effect kind,float weight,float clasp)
    {
        for(int i=1;i<digits.Length;i++)
        {
            if(!digits[i]) continue;
            var pose=channel.Sample(i,kind==AbilityFX.Effect.Ignition?45:28);
            if(right) pose=Quaternion.Slerp(pose,channel.Sample(i,25),clasp*(i<=3?.48f:.89f));
            var joint=digits[i];
            displayed[i]=joint.localRotation=Quaternion.Slerp(joint.localRotation,pose,weight);
        }
    }

    public void Suspend(Transform model,Transform view,float height,float forward,float turn)
    {
        if(!model) return;
        // Imported +X is the white cutting lip. Start toward screen centre,
        // yaw it downrange, then pitch the whole blade over the fingertip.
        // Keep the current angle on early release and finish during the flick.
        // Let the palm lead by up to six degrees without delaying launch.
        float follow=turn-.26f*turn*(1-turn);
        var edge=Quaternion.AngleAxis(-90f*Lerp(follow,1,forward),Vector3.up);
        var rotation=view.rotation*Quaternion.AngleAxis(90*forward,Vector3.right)*edge;
        var basePoint=Tip+rotation*Vector3.up*height;
        model.SetPositionAndRotation(basePoint+rotation*Vector3.up*(.1605f*Abs(model.lossyScale.y)),rotation);
    }

    public void Place(Transform model,float phase,float weight,Transform view,float roll,float pitch,float print=1)
    {
        if(!model) return;
        if(mesh!=model)
        {
            mesh=model;
            rest=model.localPosition;
            restRotation=model.localRotation;
            restScale=model.localScale;
        }
        model.localScale=restScale*Max(.001f,print);
        if(weight<=0)
        {
            model.SetLocalPositionAndRotation(rest,restRotation);
            return;
        }
        float scale=Abs(mesh.lossyScale.x);
        Quaternion rotation=handle.rotation;
        Vector3 point=handle.position+rotation*Vector3.up*(.073f*scale);
        if(right)
        {
            // Rotate about the knife's centre of mass between the two
            // hand-space anchors. Both endpoints meet the live grip exactly.
            float u=InverseLerp(.20f,.74f,phase);
            float smooth=SmoothStep(0,1,u);
            float arc=4*u*(1-u);
            const float pivot=.012f,contact=.209f;
            var start=point+rotation*Vector3.up*(pivot*scale);
            // The flat pivots between the pads while the wrist flicks ahead
            // of the blade. Seat the last centimetre of the tip in the pinch.
            var pinch=Quaternion.Slerp(catchPoint.rotation,view.rotation*ThrowPlane(pitch),roll);
            var seat=Vector3.Lerp(catchPoint.position,(Tip+Thumb)*.5f,Ease(.60f,.74f,phase));
            var end=seat-pinch*Vector3.up*((contact-pivot)*scale);
            var normal=view.forward;
            var zero=Quaternion.AngleAxis(-180,normal)*pinch;
            rotation=Quaternion.AngleAxis(180*Lerp(u,smooth,.38f),normal)*
                Quaternion.Slerp(rotation,zero,smooth);
            Vector3 centre=Vector3.Lerp(start,end,u)+
                view.TransformDirection(new Vector3(-.043f,.183f,.073f))*arc;
            point=centre-rotation*Vector3.up*(pivot*scale);
        }
        if(weight<1)
        {
            point=Vector3.Lerp(model.parent.TransformPoint(rest),point,weight);
            rotation=Quaternion.Slerp(model.parent.rotation*restRotation,rotation,weight);
        }
        model.SetPositionAndRotation(point,rotation);
    }
}
