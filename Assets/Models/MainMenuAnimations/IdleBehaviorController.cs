using UnityEngine;
using UnityEngine.EventSystems;
using B = UnityEngine.HumanBodyBones;
using static UnityEngine.Mathf;

// Apply the seated pose after the idle clip and the transmission clock.
[DefaultExecutionOrder(100)]
public sealed class IdleBehaviorController : MonoBehaviour, IPointerClickHandler
{
    public Transform seat, mouse, mouseButton;
    public Renderer displays;
    public TMPro.TextMeshPro feedLabel;
    public static readonly string[] FeedLabels={
        "CAM 06   LOCKDOWN","CAM 07   TRANSIT","CAM 08   POD BAY","CAM 09   EXIT"
    };
    MaterialPropertyBlock screenProperties;
    int feed;
    bool mouseLatched;
    public WakeSequence opening;
    public Transform[] fingers, keycaps, monitors;
    public Quaternion leftPalm, rightPalm, visorToHead;
    public const float DeskAngle=238;
    Animator rig;
    float clicked=-10;
    float deskClock;
    int lastTap=-1;
    const float KeyTravel=.005f;
    const float CapHeight=.024f;
    Transform Bone(B bone) => rig.GetBoneTransform(bone);

    void Awake() => rig=GetComponent<Animator>();

    public void OnPointerClick(PointerEventData e)
    {
        if(!opening.enabled && e.button==PointerEventData.InputButton.Left && Time.time-clicked>2.4f)
            clicked=Time.time;
    }

    static float Ease(float time,float start,float length) => SmoothStep(0,1,(time-start)/length);

    void LateUpdate()
    {
        if(!opening.enabled && Time.time-clicked>2.49f) deskClock+=Time.deltaTime;
        ApplySeat(Time.time);
    }

#if UNITY_EDITOR
    // Save the seated silhouette in the scene as well as in Play Mode.
    public void PreviewSeat()
    {
        rig=GetComponent<Animator>();
        rig.Update(0);
        ApplySeat(0);
    }
#endif

    void ApplySeat(float clock)
    {
        float t=opening.enabled?opening.Elapsed:0;
        float age=clock-clicked;
        float greet=opening.enabled?0:Ease(age,.19f,.53f)-Ease(age,1.65f,.56f);
        float nod=greet*Sin(PI*Clamp01((age-.74f)/.6f));
        float turn=Ease(t,12.7f,2.4f);
        float look=Ease(t,4.1f,1.6f)-Ease(t,10,1.8f);
        transform.rotation=seat.rotation=Quaternion.Euler(0,DeskAngle-57*greet+111*turn,0);
        Bone(B.Hips).position=transform.position+Vector3.up*.566f;
        Leg(1,B.RightUpperLeg,B.RightLowerLeg,B.RightFoot);
        Leg(-1,B.LeftUpperLeg,B.LeftLowerLeg,B.LeftFoot);

        // Stop typing as the transmission starts. Leave both hands on the
        // keyboard until he reaches for the release, then clear the desk
        // before the chair turns.
        float work=(1-Ease(age,0,.18f)+Ease(age,2.23f,.26f))*(1-Ease(t,0,.45f));
        float cycle=Repeat(deskClock,16);
        int batch=cycle<5?0:cycle<11?1:2;
        float local=cycle-(batch==0?0:batch==1?5:11);
        float readAt=batch==1?4:3;
        float read=Ease(local,readAt-.3f,.35f)-Ease(local,readAt+1.55f,.45f);
        float reach=batch==1?0:Ease(local,2.75f,.42f)-Ease(local,4.42f,.47f);
        float slide=Ease(local,3.23f,.41f)-.34f*Ease(local,3.84f,.32f);
        float across=batch==0?slide:batch==1?.66f:.66f-slide;
        mouse.localPosition=new(-.016f+across*.046f,.004f,-.020f+across*.060f);
        var head=Bone(B.Head);
        var normal=Quaternion.Euler(0,19*look-10*greet,0)*
            Quaternion.AngleAxis(-2+13*look+12*nod,transform.right)*head.rotation;
        var keyboard=keycaps[0].parent;
        var down=Vector3.Lerp(keyboard.position,monitors[0].position,.36f);
        int first=batch==1?3:batch==2?2:1, second=batch==1?4:3;
        float glance=Ease(local,readAt+(batch==2?.19f:.53f),.38f);
        var gaze=Vector3.Lerp(monitors[first].position,monitors[second].position,glance);
        var aim=Vector3.Lerp(down,gaze,read);
        var direction=Quaternion.LookRotation(aim-head.position,Vector3.up);
        head.rotation=Quaternion.Slerp(normal,direction*Quaternion.Inverse(visorToHead),work);

        float click=UseMouse(local,batch,work);
        Type(local,batch,work,reach,click);
        float point=Ease(t,5.8f,1.48f)-Ease(t,8.92f,1.06f);
        float seated=opening.enabled?1-Ease(t,10.35f,1.25f):work;
        var right=Hand(1,rightPalm,opening.enabled?reach*work:reach);
        if(point>0)
        {
            var release=PointAtRelease(t,point);
            right.position=Vector3.Lerp(right.position,release.position,point)+Vector3.up*(.09f*Sin(PI*point));
            right.rotation=Quaternion.Slerp(right.rotation,release.rotation,point);
        }
        Arm(1,B.RightUpperArm,B.RightLowerArm,B.RightHand,right,seated);
        Arm(-1,B.LeftUpperArm,B.LeftLowerArm,B.LeftHand,Hand(-1,leftPalm,0),seated);
        if(opening.enabled) opening.FollowFinger(fingers[4].TransformPoint(IndexTip));
    }

    // Outer edge of the right index pad, in the knuckle's bind space.
    public static readonly Vector3 IndexTip=new(-.05874f,-.064716f,0);

    Pose PointAtRelease(float t,float point)
    {
        var index=fingers[4];
        index.localRotation=rightPalm*Quaternion.AngleAxis(36*point,Vector3.forward);
        for(int i=5;i<=7;i++)
            fingers[i].localRotation=rightPalm*Quaternion.AngleAxis((-66-2*(i-5))*point,Vector3.forward);
        fingers[8].localRotation=rightPalm*Quaternion.AngleAxis(-12*point,Vector3.forward);

        // Solve backwards from the fingertip to the wrist. Aim at the
        // unloaded surface so cap travel never feeds back into the arm.
        float lift=.085f*(1-Ease(t,7.29f,.73f))+.1f*Ease(t,8.58f,.59f);
        float push=Ease(t,8.02f,.13f)-Ease(t,8.4f,.18f);
        var target=opening.PadTop+new Vector3(.012f,lift-WakeSequence.Travel*push,.008f);
        var forward=new Vector3(-1,0,.12f).normalized;
        var side=Vector3.Cross(Vector3.up,forward);
        var rotation=Quaternion.AngleAxis(51,side)*Quaternion.LookRotation(-side,-forward)*Quaternion.Inverse(rightPalm);
        return new Pose(target-rotation*(index.localPosition+index.localRotation*IndexTip),rotation);
    }

    static void Aim(Transform joint,Transform child,Vector3 direction)
    {
        joint.rotation=Quaternion.FromToRotation(child.position-joint.position,direction)*joint.rotation;
    }

    void Leg(int side,B thigh,B shin,B ankle)
    {
        var hip=Bone(thigh);
        var knee=Bone(shin);
        var foot=Bone(ankle);
        var level=foot.rotation;
        Aim(hip,knee,transform.TransformDirection(.15f*side,-.042f,1));
        Aim(knee,foot,transform.TransformDirection(.05f*side,-1,.09f+side*.12f));
        foot.rotation=level;
    }

    // Each bank of four starts at the index finger. The last slot is the
    // right thumb. Spaces fall at the breaks between short groups of taps.
    static readonly int[][] phrases={
        new[]{0,5,1,4,2,6,0,8, 4,1,5,3,7,0,6,2},
        new[]{4,3,0,6,1,4,2,8, 5,0,7,1,6,0,4,8, 1,5,2,4,0,6},
        new[]{2,6,0,4,3,7,5,8, 1,4,0,5,2,6,1,4}
    };

    float UseMouse(float local,int batch,float work)
    {
        // Settle after the last correction on one pass, before it on the next.
        float age=local-(batch==0?4.16f:3.64f);
        float push=batch==1?0:Ease(age,0,.065f)-Ease(age,.088f,.072f);
        var position=mouseButton.localPosition;
        position.y=.025f-.0037f*push*work;
        mouseButton.localPosition=position;

        // The desk clock pauses for a greeting. Keep the latch until the
        // stroke ends, even if the hand lifts and returns during the click.
        if(push==0) mouseLatched=false;
        if(!mouseLatched && push>=.5f && work>=.999f && Application.isPlaying)
        {
            mouseLatched=true;
            SelectFeed((feed+1)%FeedLabels.Length);
            TransferAudio.Current.MouseDown();
        }
        return push;
    }

    public void SelectFeed(int index)
    {
        feed=index;
        feedLabel.text=FeedLabels[feed];
        screenProperties??=new MaterialPropertyBlock();
        screenProperties.SetFloat("_SelectedFeed",5+feed);
        screenProperties.SetFloat("_FeedStart",Time.time);
        displays.SetPropertyBlock(screenProperties);
    }

    void Type(float local,int batch,float work,float reach,float click)
    {
        // A single stroke drives the fingertip, switch travel and sound.
        float beat=(local-Clamp(local-1.24f,0,.21f))/.155f;
        int index=FloorToInt(beat);
        int digit=index<phrases[batch].Length?phrases[batch][index]:-1;
        float phase=Repeat(beat,1);
        float press=(Ease(phase,.03f,.41f)-Ease(phase,.61f,.38f))*work;
        for(int i=0;i<fingers.Length;i++)
        {
            bool left=i<4;
            bool little=i==3 || i==7;
            float stroke=i==digit?press:0;
            float rest=left?7:Lerp(7,-5,reach);
            if(i==4) rest-=3.4f*click;
            float angle=Lerp(rest,little?-18.175f:-15.014f,stroke);
            if(i==8) angle=Lerp(4,-9.5f,stroke);
            fingers[i].localRotation=(left?leftPalm:rightPalm)*
                Quaternion.AngleAxis((left?-1:1)*angle*work,Vector3.forward);

            // Project the pad's outer corner onto the cap. The thumb
            // hinge starts 16 mm lower than the finger hinges.
            float radians=angle*Deg2Rad;
            float drop=i==8?.016f+.04981f*Cos(radians)-.05074f*Sin(radians):
                .05874f*Cos(radians)-(little?.056716f:.064716f)*Sin(radians);
            float travel=stroke>0?Clamp01((drop-.0685f)/KeyTravel):0;
            var cap=keycaps[i];
            var p=cap.localPosition;
            p.y=CapHeight-KeyTravel*travel;
            cap.localPosition=p;
            int tap=batch*32+index;
            if(travel>0 && lastTap!=tap && work>=.999f && Application.isPlaying)
            {
                lastTap=tap;
                TransferAudio.Current.KeyDown(i,index);
            }
        }
    }

    Pose Hand(int side,Quaternion palm,float reach)
    {
        // Anchor each wrist behind its index key. The knuckle hinges do
        // all the typing. Only a reach for the mouse changes the anchor.
        var key=keycaps[side<0?0:4];
        var board=key.parent;
        var rotation=Quaternion.LookRotation(-side*board.right,-board.forward);
        var wrist=board.TransformPoint(key.localPosition.x+side*.044f,.1025f,-.144f);
        var grip=mouse.TransformPoint(.027f,.0985f,-.116f);
        wrist=Vector3.Lerp(wrist,grip,reach)+Vector3.up*(.088f*Sin(PI*reach));
        return new Pose(wrist,rotation*Quaternion.Inverse(palm));
    }

    void Arm(int side,B upper,B lower,B wrist,Pose target,float weight)
    {
        var shoulder=Bone(upper);
        var elbow=Bone(lower);
        var hand=Bone(wrist);
        var fingerAxis=hand.position-elbow.position;
        var rest=transform.TransformPoint(side*.247f,.872f,.34f);
        var fingers=(transform.forward-Vector3.up*.38f).normalized;
        var reach=Vector3.Lerp(rest-fingers*.171f,target.position,weight)-shoulder.position;
        reach.y+=.09f*Sin(weight*PI);
        float a=(elbow.position-shoulder.position).magnitude;
        float b=fingerAxis.magnitude;
        float d=Clamp(reach.magnitude,Abs(a-b)+.001f,a+b-.001f);
        float along=(a*a-b*b+d*d)/(2*d);
        var bend=Vector3.ProjectOnPlane(side*transform.right*.46f-Vector3.up,reach).normalized;
        var grip=Quaternion.FromToRotation(fingerAxis,fingers)*hand.rotation;
        Aim(shoulder,elbow,reach.normalized*along+bend*Sqrt(Max(0,a*a-along*along)));
        Aim(elbow,hand,shoulder.position+reach.normalized*d-elbow.position);
        hand.rotation=Quaternion.Slerp(grip,target.rotation,weight);
    }
}
