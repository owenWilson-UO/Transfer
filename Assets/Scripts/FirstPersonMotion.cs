using UnityEngine;
using static UnityEngine.Mathf;

// Apply after the authored idle animation and before the weapon effects sample
// their emitters. All pose targets are in camera space, in metres and degrees.
[DefaultExecutionOrder(90)]
public sealed class FirstPersonMotion : MonoBehaviour
{
    public enum State { Empty, Locomotion, Summoning, Preparing, Ready, Releasing, FollowThrough, Recovering, Unavailable }
    public State RightState=>right.state;
    public State LeftState=>left.state;
    public SummonSettings settings;
    sealed class Limb
    {
        public int side;
        public Transform shoulder,elbow,wrist;
        public Animator rig;
        public KnifePerformance performance;
        public State state;
        public SummonFX fx;
        public float held,wind,released=-10,heldAtRelease,windAtRelease,cancel;
        public float releaseRate=1;
        public Vector3 lastPoint,releasePoint;
        public Quaternion lastGrip,releaseRotation;
        public bool active,hasPose;
        public float upper,lower,peel;
        public Vector3 skim,braceAxis;
        public Quaternion palmToWall=Quaternion.identity;

        public void Snapshot()
        {
            releasePoint=hasPose?lastPoint:new Vector3(side*.38f,-.24f,.33f);
            releaseRotation=hasPose?lastGrip:Quaternion.LookRotation(Vector3.left*side,Vector3.forward);
            performance.Remember();
        }

        public bool Bind(AnimationStateController controller,int sign)
        {
            if(!controller) return false;
            side=sign;
            string id=side>0?"Right":"Left";
            rig=controller.GetComponent<Animator>();
            if(!rig) return false;
            var joints=rig.GetComponentsInChildren<Transform>(true);
            foreach(var joint in joints)
            {
                if(joint.name.EndsWith(":"+id+"Arm")) shoulder=joint;
                if(joint.name.EndsWith(":"+id+"ForeArm")) elbow=joint;
                if(joint.name.EndsWith(":"+id+"Hand")) wrist=joint;
            }
            if(!shoulder || !elbow || !wrist || wrist.parent!=elbow || elbow.parent!=shoulder) return false;
            upper=Vector3.Distance(shoulder.position,elbow.position);
            lower=Vector3.Distance(elbow.position,wrist.position);
            if(upper<.01f || lower<.01f) return false;
            return true;
        }

        // Analytic two-bone solve. The elbow bends down and away from the
        // chest. Advance the shoulder on a long reach instead of stretching bones.
        public void Reach(Transform view,Vector3 target,Quaternion grip,float extension,float weight,float support,float drive,float floorBrace)
        {
            Vector3 start=new(side*(.31f-.09f*extension),-.265f+.06f*extension,-.144f);
            if(weight<1)
            {
                start=Vector3.Lerp(view.InverseTransformPoint(shoulder.position),start,weight);
                target=Vector3.Lerp(view.InverseTransformPoint(wrist.position),target,weight);
                grip=Quaternion.Slerp(Quaternion.Inverse(view.rotation)*wrist.rotation,grip,weight);
            }
            Vector3 delta=target-start;
            float length=Min(delta.magnitude,upper+lower-.004f);
            Vector3 axis=delta.normalized;
            start=target-axis*length;
            float along=(upper*upper-lower*lower+length*length)/(2*Max(.001f,length));
            Vector3 pole=Vector3.ProjectOnPlane(new Vector3(side*.72f,-1,-.15f),axis).normalized;
            Vector3 bend=start+axis*along+pole*Sqrt(Max(0,upper*upper-along*along));
            Quaternion basis=view.rotation;
            // Track the palm with the elbow instead of folding the wrist.
            var fore=(target-bend).normalized;
            fore=Vector3.Slerp(fore,grip*Vector3.up,Lerp(.66f,.79f,support)*weight);
            var follow=new Vector3(-side*.50f,.432f,.752f).normalized;
            fore=Vector3.Slerp(fore,follow,extension*weight);
            // A planted palm bends at the wrist. The forearm carries the
            // load down from the shoulder instead of following the fingers.
            if(floorBrace>0) fore=Vector3.Slerp(fore,braceAxis,floorBrace*weight);
            bend=target-fore*lower;
            start=bend+(start-bend).normalized*upper;
            float angle=Vector3.Angle(grip*Vector3.up,fore);
            float limit=Lerp(12+9*drive,18,support);
            if(angle>limit)
                grip=Quaternion.Slerp(Quaternion.identity,Quaternion.FromToRotation(grip*Vector3.up,fore),
                    (1-limit/angle)*weight*(1-support))*grip;
            grip=basis*grip;
            shoulder.position=view.TransformPoint(start);
            shoulder.rotation=Quaternion.FromToRotation(elbow.position-shoulder.position,
                basis*(bend-start))*shoulder.rotation;
            elbow.rotation=Quaternion.FromToRotation(wrist.position-elbow.position,
                basis*(target-bend))*elbow.rotation;
            wrist.rotation=grip;
        }
    }

    readonly Limb right=new(), left=new();
    TransferThrowable transfer;
    IgnitionThrowable ignition;
    PsylinkThrowable link;
    ChargeHardware hardware;
    PlayerMovement runner;
    LabFoley steps;
    WallRun wall;
    Rigidbody body;
    Transform view;
    Camera lens;
    Quaternion previousView;
    Vector2 lag;
    float receive=-10;
    AbilityFX.Effect module;
    internal bool Receiving(AbilityFX.Effect kind)=>kind==module && Time.time-receive<1.28f &&
        (kind!=AbilityFX.Effect.Psylink || link?.Gesture?.Installing==true);
    internal PsylinkGesture Receiver=>link.Gesture;
    internal Vector3 IssueContact=>module==AbilityFX.Effect.Transfer?hardware.Port:
        module==AbilityFX.Effect.Ignition?hardware.Tip.TransformPoint(Vector3.up*.013f):
        link?.Gesture!=null?link.Gesture.Inlet:left.wrist.position;
    internal void Receive(AbilityFX.Effect kind)
    {
        receive=Time.time;
        module=kind;
        if(kind==AbilityFX.Effect.Psylink) link?.Gesture?.BeginIntake();
    }

    float inspect=-10;
    bool fromInspect;
    public bool Inspecting=>Time.time-inspect<KnifePerformance.InspectDuration;

    void Update()
    {
        if(UnityEngine.InputSystem.Keyboard.current?.fKey.wasPressedThisFrame!=true ||
            Time.timeScale<=0 || Inspecting || !transfer || !transfer.Available ||
            !transfer.GripModel || !transfer.GripModel.parent.gameObject.activeInHierarchy ||
            transfer.isPreparingThrow || transfer.upgradeManagerUI.isOpen ||
            transfer.upgradeManagerUI.isPaused || right.active || runner.isSliding ||
            Time.time-right.released<.32f+settings.recoveryDuration) return;
        if(module==AbilityFX.Effect.Transfer) receive=-10;
        inspect=Time.time;
        fromInspect=false;
    }
    bool runningTakeoff;
    float carry;
    float lastCycle, stride, sprint, slide, bank, crouch, rise, landing, fall, slideAge;
    bool wasGrounded, wasSliding;
    float guardPhase;
    // Camera-space wrist basis sampled at the planted pose of FP_Slide.
    static readonly Quaternion SlideWrist=Quaternion.AngleAxis(-5,Vector3.forward)*
        new Quaternion(.66f,-.585f,.21f,.421f).normalized;

    public bool Bind(TransferThrowable tool,AnimationStateController rightArm,AnimationStateController leftArm)
    {
        if(!right.Bind(rightArm,1) || !left.Bind(leftArm,-1)) return false;
        right.performance=new KnifePerformance(right.wrist,true);
        left.performance=new KnifePerformance(left.wrist,false);
        settings=Resources.Load<SummonSettings>("SummonSettings");
        transfer=tool;
        view=tool.cam;
        lens=view.GetComponent<Camera>();
        previousView=view.rotation;
        runner=GetComponent<PlayerMovement>();
        ignition=GetComponent<IgnitionThrowable>();
        link=GetComponent<PsylinkThrowable>();
        if(link) link.BindHand(view,left.wrist);
        hardware=new ChargeHardware(transfer,ignition,link,left.wrist,right.wrist);
        wall=GetComponent<WallRun>();
        body=GetComponent<Rigidbody>();
        rightArm.DriveArms();
        leftArm.DriveArms();
        PrototypeBody.Attach(runner,view,left.rig,right.rig);
        return true;
    }

    const float FlickDuration=.20f;

    public void Release(bool isRight,Vector3 spawn,Vector3 velocity)
    {
        var arm=isRight?right:left;
        if(isRight && Inspecting) { fromInspect=true; inspect=-10; }
        arm.Snapshot();
        arm.released=Time.time;
        arm.windAtRelease=arm.wind;
        arm.heldAtRelease=arm.held;
        // A floor or wall can be closer than one full swing. Budget the
        // flick against estimated flight time without delaying the hit.
        float speed=velocity.magnitude;
        arm.releaseRate=settings.playbackSpeed;
        if(speed>.01f && Physics.Raycast(spawn,velocity/speed,out var hit,
            speed*FlickDuration/arm.releaseRate,Physics.AllLayers,QueryTriggerInteraction.Ignore)
            && hit.rigidbody!=body)
        {
            float flight=Mathf.Max(.066f,hit.distance/speed);
            arm.releaseRate=Mathf.Max(arm.releaseRate,FlickDuration/flight);
        }
        arm.held=arm.cancel=0;
        arm.active=false;
        arm.fx?.Launch();
    }

    // Presentation only. Let the cocked hand clear the edge of the view
    // before opening the pinch. Short throws travel a much shorter arc.
    internal float ReleaseRate(bool isRight)=>(isRight?right:left).releaseRate;
    internal Quaternion ViewRotation=>view.rotation;
    internal float DetachTime(bool isRight)=>isRight?Lerp(.062f,.106f,DrawAtRelease):.126f;
    internal float DrawAtRelease=>Ease(.81f,1,right.windAtRelease);

    internal bool TransferArc(out Vector3 finger,out float flight,out float intensity)
    {
        finger=default;
        flight=0;
        intensity=0;
        if(!isActiveAndEnabled || right.released<0 || !transfer || !transfer.HasActiveTransfer ||
            transfer.TransferLockout || !right.wrist || !right.wrist.gameObject.activeInHierarchy) return false;
        intensity=right.fx?.Discharge??0;
        if(intensity<=0) return false;
        flight=(Time.time-right.released)*right.releaseRate-DetachTime(true);
        finger=right.performance.Tip;
        return true;
    }

    public bool Regripping(bool isRight)=>(isRight?right:left).state==State.Releasing;

    void OnDisable()=>CancelHands();
    public void CancelHands()
    {
        inspect=-10;
        fromInspect=false;
        if(transfer) transfer.CancelPreparation();
        if(ignition) ignition.CancelPreparation();
        if(link) link.Gesture?.Clear();
        hardware?.Hide();
        receive=-10;
        Reset(left);
        Reset(right);
        static void Reset(Limb arm)
        {
            arm.fx?.Clear();
            arm.active=false;
            arm.held=arm.cancel=0;
            arm.released=-10;
        }
    }
    void OnDestroy(){left.fx?.Dispose();right.fx?.Dispose();hardware?.Dispose();}

    static float Approach(float value,float goal,float speed,float dt)
        => Lerp(value,goal,1-Exp(-speed*dt));

    void LateUpdate()
    {
        if(right.fx==null && transfer.GripModel)
            right.fx=new SummonFX(transfer.GripModel,view,true,settings);
        if(left.fx==null && ignition.GripModel)
            left.fx=new SummonFX(ignition.GripModel,view,false,settings);
        if(transfer.upgradeManagerUI.isPaused || transfer.upgradeManagerUI.isOpen || !runner.gameObject.activeInHierarchy)
        {
            CancelHands();
            return;
        }
        if(Time.deltaTime<=0) return;
        if(!steps) steps=GetComponent<LabFoley>();
        float dt=Time.deltaTime;
        var velocity=body.linearVelocity;
        bool grounded=runner.isGrounded;
        bool onWall=!body.useGravity && !grounded && wall && !body.isKinematic;
        float speed=new Vector2(velocity.x,velocity.z).magnitude;
        bool sliding=runner.isSliding && !onWall;
        bool moving=(onWall || grounded) && !sliding;
        int contact=onWall?wall.ContactSide:0;
        bank=MoveTowards(bank,contact,dt/(contact==0?.125f:.155f));
        // Lead with intent on the first push. Cruise at the player's real
        // terminal speed and ease back to walking when sprint is released.
        bool running=moving && runner.isSprinting && steps && steps.Stepping;
        if(grounded || onWall || sliding) runningTakeoff=running && grounded;
        carry=Approach(carry,runningTakeoff && !grounded && speed>4?1:0,14,dt);
        float runWeight=running?Lerp(.70f,1,InverseLerp(1,6.6f,speed)):0;
        float walkWeight=moving && steps && steps.Stepping?InverseLerp(.35f,9f,speed):0;
        stride=Approach(stride,Max(walkWeight,runWeight),running?32:14,dt);
        sprint=Approach(sprint,runWeight,running?34:13,dt);
        crouch=Approach(crouch,runner.isCrouching && !sliding?1:0,10,dt);
        if(sliding && !wasSliding) slideAge=0;
        wasSliding=sliding;
        slideAge+=dt;
        guardPhase=MoveTowards(guardPhase,sliding?1:0,dt/(sliding?.32f:.33f));
        slide=Ease(0,.8f,guardPhase);
        rise=Approach(rise,!grounded && !onWall?Clamp(velocity.y*.1f,-1,1):0,10,dt);
        if(!grounded && !onWall) fall=Max(fall,-velocity.y);
        else
        {
            if(grounded && !wasGrounded) landing=InverseLerp(2,12,fall);
            fall=0;
        }
        wasGrounded=grounded;
        landing=Approach(landing,0,13,dt);

        // Cap angular inertia so a flick or teleport never sweeps a blade across the reticle.
        var turn=(Quaternion.Inverse(previousView)*view.rotation).eulerAngles;
        previousView=view.rotation;
        lag+=new Vector2(DeltaAngle(0,turn.x),DeltaAngle(0,turn.y))*.23f;
        lag=Vector2.ClampMagnitude(lag,5)*Exp(-dt*14);
        float cycle=steps?steps.StrideAngle:0;
        // Keep the footfall phase through brief gaps in contact.
        if(steps && steps.Stepping) lastCycle=cycle;
        else cycle=lastCycle;
        if(contact!=0) PlacePalm(contact>0?right:left,cycle);
        Pose(right,cycle,transfer.isPreparingThrow,transfer.Available,dt);
        Pose(left,cycle,ignition.Charging,ignition.Available,dt);
        hardware.Tick();
    }

    // Keep the palm parallel to the surface identified by WallRun. Only the
    // motion along the plane follows the footstep rhythm, never its depth.
    void PlacePalm(Limb arm,float cycle)
    {
        var normal=view.InverseTransformDirection(wall.wallNormal);
        var wallPoint=view.InverseTransformPoint(wall.ContactPoint);
        float beat=arm.side*Cos(cycle-.28f);
        var guide=new Vector3(arm.side*.49f,-.119f+.017f*beat,.351f+.018f*Sin(cycle));
        const float clearance=.064f;
        var target=guide+normal*(clearance-Vector3.Dot(guide-wallPoint,normal));
        // Looking along an angled edge can put the projected hand outside
        // its reach. Let go instead of pulling it across the sight line.
        float aligned=Ease(.28f,.8f,-arm.side*normal.x);
        var facing=Vector3.Slerp(Vector3.right*arm.side,-normal,aligned);
        arm.skim=Vector3.Lerp(guide,target,aligned);
        // The armored heel is thicker than the fingertips. Tip the long
        // axis toward the surface so the fingers brush it too.
        arm.palmToWall=Quaternion.LookRotation(facing,new Vector3(0,1.19f+.12f*beat,1))
            *Quaternion.AngleAxis(12.85f,Vector3.right);
    }

    static float Ease(float a,float b,float value) => SmoothStep(0,1,InverseLerp(a,b,value));

    // Time-warp the original keyed flip around its grip, airborne and pinch keys.
    static float Flip(float t)
    {
        if(t<.155f) return .2f*Ease(.119f,.155f,t);
        if(t<.35f) return Lerp(.20f,.74f,InverseLerp(.155f,.35f,t));
        if(t<.407f) return Lerp(.74f,.81f,InverseLerp(.35f,.407f,t));
        return Lerp(.81f,1,InverseLerp(.407f,.54f,t));
    }

    void Pose(Limb arm,float phase,bool charging,bool ready,float dt)
    {
        bool rightHand=arm.side>0;
        float s=arm.side, time=Time.time;
        float speed=settings.playbackSpeed;
        float elapsed=time-arm.released;
        // Only compress the flick. Keep follow-through and recovery at their
        // normal speed, continuous at the end of the shortened interval.
        float flickTime=Min(elapsed,FlickDuration/arm.releaseRate);
        float age=flickTime*arm.releaseRate+(elapsed-flickTime)*speed;
        float duration=rightHand?.54f:.72f;
        float end=.32f+settings.recoveryDuration;
        charging&=ready;
        if(rightHand)
        {
            if(!ready || runner.isSliding) inspect=-10;
            if(charging && !arm.active)
            {
                fromInspect=Inspecting;
                inspect=-10;
            }
        }
        if(!ready && (rightHand?transfer.TransferLockout:ignition.IgnitionLockout))
        {
            age=10; arm.released=-10;
            arm.fx?.Clear();
        }
        if(charging!=arm.active)
        {
            arm.Snapshot();
            // Unroll a planted palm through the materialization instead of
            // cramming a half turn into the first three frames of the catch.
            arm.peel=Max(0,bank*s);
            arm.active=charging;
            arm.cancel=charging?0:1;
            arm.held=0;
            age=10; arm.released=-10;
        }
        arm.cancel=MoveTowards(arm.cancel,0,dt*speed/.16f);
        if(charging) arm.held+=dt*speed*duration/(rightHand?settings.transferDuration:settings.ignitionDuration);
        float held=arm.held;
        // Finish the magma peel broadside, then turn the palm and its
        // suspended edge together. Neither turn is a condition for firing.
        arm.wind=rightHand?Flip(held):Ease(.755f,1.035f,held);
        bool action=age<end;
        arm.state=charging?(held>=duration?State.Ready:held<(rightHand?.155f:.35f)?State.Summoning:State.Preparing):
            action?(age<.125f?State.Releasing:age<.32f?State.FollowThrough:State.Recovering):
            arm.cancel>0?State.Recovering:!ready?State.Unavailable:
            stride+Abs(rise)+crouch+slide>.04f?State.Locomotion:State.Empty;
        float weight=arm.rig.GetCurrentAnimatorStateInfo(0).IsName("FP_Idle")?1:0;
        if(arm.rig.IsInTransition(0))
        {
            float next=arm.rig.GetNextAnimatorStateInfo(0).IsName("FP_Idle")?1:0;
            weight=SmoothStep(weight,next,arm.rig.GetAnimatorTransitionInfo(0).normalizedTime);
        }
        Transform knife=rightHand?transfer.GripModel:ignition.GripModel;
        if(weight<=0)
        {
            arm.fx?.Clear();
            return;
        }
        float gait=stride*(1-.5f*Abs(bank))*(1-slide);
        float pump=s*Cos(phase)*gait;
        float trail=s*Cos(phase-.57f)*gait;
        float bounce=Sin(2*phase-.4f)*gait;
        float t=Time.time;
        float breath=(rightHand?.74f*Sin(t*1.72f+.9f)+.26f*Sin(3.8f*t):
            .76f*Sin(1.67f*t-.57f)+.24f*Cos(3.23f*t))*(1-gait);
        float swing=pump*(.72f+.28f*sprint);
        float low=slide*(1+.08f*Exp(-slideAge*9)*Sin(slideAge*31));
        float near=Max(0,bank*s);
        float far=Max(0,-bank*s);
        float drive=sprint*(1-Abs(bank))*(1-slide);
        // Capture the running weight before the slide substitutes its own grip.
        float floatWeight=carry*(1-Abs(bank))*(1-slide);
        float fist=Max(Ease(.06f,.65f,drive),floatWeight);

        Vector3 offset=new(-s*.025f*swing,.045f*swing+.012f*bounce,.051f*swing+.01f*bounce);
        Vector3 turn=new(-10*trail+4*bounce,-s*7*trail,s*5*trail);
        if(drive>0)
        {
            // A bent elbow carries each fist in an oval. The wrist trails
            // the push, drops through the bottom of the frame, then folds in.
            float beat=phase+(rightHand?0:PI);
            float reach=Cos(beat-.15f);
            float lift=Cos(beat+.35f);
            float swingBack=Sin(beat);
            float high=.5f+.5f*lift;
            float wrist=Cos(beat-.56f);
            var arc=new Vector3(
                s*((rightHand?-.048f:-.021f)+.022f*reach-.009f*swingBack),
                -.116f+.194f*high-.014f*Cos(2*beat-.44f)-(rightHand?0:.032f),
                .023f+.073f*reach-.012f*swingBack);
            offset=Vector3.Lerp(offset,arc,drive);
            turn=Vector3.Lerp(turn,new Vector3(8-16*wrist+5*swingBack,-s*(3+5*wrist),
                s*(12+6*wrist-4*swingBack)),drive);
        }

        // Carry the wrists low with the palms facing obliquely inwards.
        float drift=Sin(t*(rightHand?.9f:1.13f)+s);
        float flex=Pow(Max(0,Cos(t*.61f+s*1.4f)),18)*(1-gait);
        float lateral=Clamp(Vector3.Dot(body.linearVelocity,view.right)*.13f,-1,1);
        float brace=Clamp01(Abs(rise)*1.4f+landing+slide*.87f);
        Vector3 p=offset+new Vector3(
            s*((rightHand?.402f:.37f)-.022f*gait+.005f*drift+.032f*brace)-.03f*lateral,
            (rightHand?-.261f:-.232f)+.039f*gait+.005f*breath+.011f*flex-.021f*crouch+
                .042f*rise-.044f*landing+.083f*near-.045f*far-.033f*low+.022f*lateral*s,
            (rightHand?.323f:.346f)-.046f*gait+.036f*brace+.01f*flex+.032f*low);
        p+=new Vector3(-lag.y,lag.x,0)*.0025f;
        var palm=Quaternion.LookRotation(new Vector3(-s*.84f,-.85f,.35f),
            new Vector3(-s*.42f,.35f,.84f));
        var grip=Quaternion.Euler(turn+new Vector3(
            -6*drive+9*landing-8*rise+breath*2-lag.x,
            -s*(6*drive+9*near)+drift*2-lag.y,
            s*(8*flex+29*low+5*crouch+13*brace)+lateral*9))*palm;
        // Carry a staggered guard over a gap, with the lead wrist lifting
        // first. Leave room for either hand's ability pass below.
        p=Vector3.Lerp(p,new Vector3(s*(rightHand?.355f:.39f),
            (rightHand?-.167f:-.217f)+.045f*rise,.348f+.036f*rise),floatWeight);
        grip=Quaternion.Slerp(grip,Quaternion.Euler(-13-6*rise,-s*9,s*18)*palm,floatWeight);
        float support=0,extension=0;
        // At the steepest downward angles bring empty hands forward
        // of the knees instead of burying the fingers in the thigh plates.
        float squat=runner.Compression*Ease(.76f,.99f,-view.forward.y)*(1-guardPhase);
        p=Vector3.Lerp(p,new Vector3(s*.255f,-.04f+.006f*breath,.217f),squat);
        var travel=p-new Vector3(s*.38f,-.24f,.32f);
        // Include the bottom socket at rest. Preserve the stride, slide,
        // wall contact and held weapon targets.
        if(rightHand)
        {
            p+=new Vector3(-.008f,.025f,.013f)*(1-gait);
        }
        // The free arm braces independently. A cast takes priority and
        // recovers into the current slide, even if it started in midair.

        float slideFingers=0,skimFloor=0;
        if(guardPhase>0)
        {
            float sweep=rightHand?Ease(0,1,guardPhase):Ease(0,.62f,guardPhase);
            float settle=Exp(-Max(0,slideAge-.30f)*6);
            Vector3 guard=rightHand?
                new Vector3(.134f-.023f*settle,-.142f+.01f*settle,.376f):
                new Vector3(-.369f,-.435f,.275f);
            guard+=new Vector3(-.002f*lag.y,.003f*breath+.001f*lag.x,.003f*drift);
            // Looking straight down during a slide puts the knees between
            // the hand and the lens. Raise the guard clear of the thighs.
            float tuck=Ease(.72f,.98f,-view.forward.y)*runner.Compression;
            if(rightHand) guard+=new Vector3(.106f,.122f,-.113f)*tuck;
            p=Vector3.Lerp(p,guard,sweep);
            if(rightHand)
            {
                grip=Quaternion.Slerp(grip,SlideWrist,Ease(0,.84f,guardPhase));
                slideFingers=Ease(.06f,.86f,guardPhase);
                brace*=1-sweep;
                drive=Lerp(drive,.39f,sweep);
            }
            else if(runner.isGrounded)
            {
                // Work in the floor plane so looking around cannot swing the
                // palm through the deck. Lift on ledges and on slide jumps.
                var across=Vector3.ProjectOnPlane(view.right,Vector3.up).normalized;
                var along=Vector3.Cross(across,Vector3.up);
                // Anchor behind the left shoulder in body space, independent
                // of eye height and pitch. Reach back as the hips move forward.
                var origin=runner.transform.position-across*.36f-along*(.307f+.024f*settle);
                if(Physics.Raycast(origin,Vector3.down,out var hit,1.25f,
                    Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore) &&
                    hit.rigidbody!=body && hit.normal.y>.58f)
                {
                    // Reverse the same reach on push-off, even if interrupted.
                    skimFloor=Ease(.10f,.78f,guardPhase);
                    var axis=Vector3.ProjectOnPlane(-across-along*.67f,hit.normal);
                    arm.braceAxis=view.InverseTransformDirection(
                        (-hit.normal-across*.26f-along*.38f).normalized);
                    var flat=Quaternion.LookRotation(-hit.normal,axis)*Quaternion.AngleAxis(12,Vector3.right);
                    p=Vector3.Lerp(p,view.InverseTransformPoint(hit.point+hit.normal*.057f),skimFloor);
                    grip=Quaternion.Slerp(grip,Quaternion.Inverse(view.rotation)*flat,skimFloor);
                }
            }
        }
        // Keep the last contact pose through push-off. Each arm blends
        // independently so summoning can take over either hand.
        float glide=Ease(0,.985f,near);
        float balance=Ease(0,.985f,far);
        if(glide>0)
        {
            p=Vector3.Lerp(p,arm.skim,glide);
            grip=Quaternion.Slerp(grip,arm.palmToWall,glide);
        }
        if(balance>0)
        {
            float counter=s*Cos(phase-.8f);
            var reach=new Vector3(s*(.402f+.025f*counter),-.198f-.044f*counter,.369f+.018f*counter);
            var level=Quaternion.LookRotation(new Vector3(-s*.35f,-1,.15f),
                new Vector3(s*(.18f+.14f*counter),.09f-.14f*counter,1));
            p=Vector3.Lerp(p,reach,balance);
            grip=Quaternion.Slerp(grip,level,balance);
            brace=Lerp(brace,.72f+.09f*counter,balance);
        }
        float recovery=Ease(.32f,end,age);
        float point=rightHand?Ease(DetachTime(true)-.006f,.155f,age):Ease(0,.065f,age);
        float tilt=0;
        float catchTime=action?arm.heldAtRelease:held;
        float roll=Ease(.36f,.461f,catchTime);
        float bladePitch=90*(1-Ease(.406f,.514f,catchTime));
        float issue=0,clasp=0;
        if(Receiving(module) && rightHand==(module==AbilityFX.Effect.Transfer))
        {
            // An action takes over from the sampled pose. Do not resume an
            // interrupted install on the way back from a quick launch.
            if(charging || action || arm.active || arm.cancel>0) receive=-10;
            float a=Time.time-receive;
            issue=Ease(0,.285f,a)*(1-Ease(.74f,1.21f,a))*(1-slide)*(1-Abs(bank));
            float reach=Sin(PI*Ease(.04f,.48f,a));
            float seat=Sin(PI*Ease(.39f,.63f,a));
            float check=Ease(.43f,.74f,a);
            Vector3 goal;
            Quaternion angle;
            if(rightHand)
            {
                // Reach, catch the field at the first capacitor, roll to inspect.
                goal=new(.164f-.037f*check,-.124f+.037f*reach-.022f*seat,
                    .352f+.085f*reach-.047f*check);
                angle=Quaternion.Euler(-16-7*seat,-11-10*check,33+34*check)*palm;
                clasp=Ease(.305f,.477f,a)*(1-Ease(.61f,.926f,a));
            }
            else if(module==AbilityFX.Effect.Ignition)
            {
                goal=new(-.216f+.028f*reach,-.189f-.021f*seat+.02f*check,.372f+.052f*reach);
                angle=Quaternion.AngleAxis(146f,Vector3.up);
            }
            else
            {
                // Hand off to the palm hatch and the existing five-link reveal.
                goal=new(-.229f,-.166f,.34f);
                angle=Quaternion.LookRotation(new(.52f,.67f,-.59f),new(.25f,.54f,.85f));
                issue*=1-Ease(.25f,.51f,a);
            }
            p=Vector3.Lerp(p,goal,issue);
            grip=Quaternion.Slerp(grip,angle,issue);
            extension=issue*(.19f+.35f*reach);
            fist*=1-issue;
        }
        if(charging)
        {
            support=Ease(0,rightHand?.114f:.134f,held);
            var motion=travel*.09f;
            motion+=new Vector3(.002f*drift,.003f*breath,.003f*Sin(t*2.9f+s));
            if(rightHand)
            {
                float flick=Ease(.112f,.187f,held);
                float pinch=Ease(.25f,.352f,held);
                float draw=Ease(.402f,.54f,held);
                float recoil=Sin(PI*Ease(.345f,.417f,held));
                var catchAt=new Vector3(.346f,-.172f,.345f)
                    +new Vector3(-.085f,.092f,.021f)*flick
                    +new Vector3(.023f,-.028f,.026f)*pinch
                    +new Vector3(.01f,-.018f,-.01f)*recoil;
                // Keep the pinch fixed as the handle sweeps back. Clear the
                // right edge before the wrist crosses the near plane.
                float tuck=.133f*glide;
                var path=Curve(catchAt,new Vector3(.51f-tuck,-.125f,.395f),
                    new Vector3(.49f-tuck,.038f,.148f),new Vector3(.317f,.046f,-.154f),draw);
                p=Vector3.Lerp(arm.releasePoint,path+motion,support);
                var pose=KnifePerformance.Right*arm.performance.Wrist(Min(arm.wind,.81f),10);
                // Roll the wrist after the catch, while the blade is still
                // visible, then take the handle behind the shoulder.
                var rotation=Quaternion.Slerp(pose,KnifePerformance.ThrowWrist(bladePitch),roll);
                grip=Quaternion.Slerp(arm.releaseRotation,rotation,Ease(0,.114f+.037f*arm.peel,held));
            }
            else
            {
                // The cuff leads the spark, yields under the forming blade,
                // then lifts as the crust splits. Keep the index plumb.
                float lift=Sin(PI*Ease(0,.205f,held));
                float press=Ease(.175f,.406f,held)-Ease(.441f,.716f,held);
                float settle=Sin(PI*Ease(.53f,.86f,held));
                motion+=new Vector3(-.021f*lift+.006f*press,.015f*lift-.019f*press+.006f*settle,
                    -.016f*lift+.017f*press);
                // Carry the wrist forward a centimetre as it rolls over.
                float sweep=Sin(PI*arm.wind);
                motion+=new Vector3(-.006f*sweep,-.005f*sweep,.011f*arm.wind);
                p=Vector3.Lerp(arm.releasePoint,new Vector3(-.381f,-.241f,.44f)+motion,support);
                // The left palm is +Z on the rig. Face the lens from the
                // lower left, keeping the index on +Y throughout the turn.
                var firePalm=Quaternion.AngleAxis(144f-90f*arm.wind,Vector3.up);
                grip=Quaternion.Slerp(arm.releaseRotation,firePalm,Ease(0,.134f+.021f*arm.peel,held));
            }
            // Lift the cuff off the wall as the planted hand turns over.
            // Fade to zero before the blade catch or ignition gesture.
            if(arm.peel>0 && held<.137f)
                p.x-=s*.037f*arm.peel*Sin(PI*held/.137f);
        }
        else if(action)
        {
            // The projectile is live from input-up. The hand catches up to
            // the ray, then holds the index on target before relaxing.
            float back=rightHand?DrawAtRelease:0;
            float thrust=Ease(.002f,.14f-.01f*back,age);
            if(rightHand) thrust=Min(thrust,.97f);
            float snap=rightHand?Ease(.038f-.01f*back,.141f,age):Ease(.029f,.119f,age);
            float relax=Ease(.14f,.31f,age);
            var target=rightHand?new Vector3(.201f,-.107f,.425f):new Vector3(-.155f,-.105f,.467f);
            var arc=arm.releasePoint+(rightHand?new Vector3(.04f,.062f,-.038f):new Vector3(.008f,.004f,.071f));
            arc=Vector3.Lerp(arc,arm.releasePoint+new Vector3(.091f,.021f,.301f),back);
            var reach=Vector3.Lerp(target+new Vector3(s*.072f,.016f,-.087f),
                new Vector3(.31f,-.091f,.405f),back);
            Vector3 follow=Curve(arm.releasePoint,arc,reach,target,thrust);
            follow+=new Vector3(s*.025f,-.034f,-.021f)*relax*(rightHand?.16f:1);
            if(!rightHand)
            {
                float flick=Sin(PI*Ease(.046f,.247f,age));
                float recoil=Sin(PI*Ease(.15f,.39f,age));
                follow+=new Vector3(.014f*flick,.014f*flick-.011f*recoil,.043f*flick-.012f*recoil);
            }
            p=Vector3.Lerp(follow,p,recovery);
            // Keep the release-frame palm and cuff in place as the index opens.
            var aim=rightHand?Quaternion.LookRotation(new Vector3(-.969f,-.185f,.164f),new Vector3(.093f,.344f,.934f)):
                Quaternion.LookRotation(new Vector3(1,-.24f,-.31f),new Vector3(.32f,.168f,1));
            var cast=Quaternion.Slerp(arm.releaseRotation,aim,snap);
            if(rightHand)
            {
                float release=DetachTime(true);
                // A tap has no cocked pose. Give it a shorter wrist beat
                // on the way to the same follow-through.
                float tap=12*Sin(PI*Ease(release-.025f,release+.114f,age));
                cast=Quaternion.AngleAxis(tap*(1-back),Vector3.right)*cast;
                float u=InverseLerp(.024f,release,age);
                float pitch=KnifePerformance.ReleasePitch*u*u*(1.7f-.7f*u);
                bladePitch+=pitch*back;
                // Lead with the arm. Let the loaded wrist break through the
                // release, then settle the extended index onto the aim line.
                float flick=82*Ease(release-.057f,release+.038f,age)-5*Ease(0,release-.057f,age);
                var rolled=Quaternion.AngleAxis(flick,Vector3.right)*arm.releaseRotation;
                cast=Quaternion.Slerp(cast,rolled,back*(1-Ease(release-.003f,release+.022f,age)));
            }
            grip=Quaternion.Slerp(cast,grip,recovery);
            extension=Ease(.02f,.14f,age)*(1-recovery);
            if(rightHand) extension*=.90f;
            support=1-recovery;
            tilt=Ease(.043f,.126f,age);
        }
        else if(arm.cancel>0)
        {
            support=SmoothStep(0,1,arm.cancel);
            p=Vector3.Lerp(p,arm.releasePoint,support);
            grip=Quaternion.Slerp(grip,arm.releaseRotation,support);
        }
        float inspection=rightHand && Inspecting?time-inspect:-1;
        if(inspection>=0)
            KnifePerformance.InspectReach(inspection,ref p,ref grip,ref support);
        var field=!rightHand && link && link.isActiveAndEnabled ? link.Gesture : null;
        float contactWeight=Max(glide,skimFloor);
        float braceWeight=Max(contactWeight,support);
        field?.Pose(ref p,ref grip,ref extension,ref braceWeight,charging || action || arm.cancel>0);
        arm.hasPose=true;
        arm.lastPoint=p;
        float planted=contactWeight*(1-support);
        p.x*=Lerp(Min(1,lens.aspect/1.55f),1,planted);
        // Maintain elbow support through the first frame of a summon.
        // Finger blending still uses the independent weapon clock.
        arm.Reach(view,p,grip,extension,weight,braceWeight,drive,skimFloor*(1-support));
        arm.lastGrip=Quaternion.Inverse(view.rotation)*arm.wrist.rotation;
        arm.performance.Articulate(time,drive,fist,brace,slideFingers,contactWeight,weight,held,arm.wind,action?age:-1,
            point,recovery,support);
        if(issue>0) arm.performance.Accept(module,issue*weight,clasp);
        field?.Draw(weight);
        if(rightHand)
        {
            float spin=action?arm.windAtRelease:arm.wind;
            if(action && spin>.2f && spin<.74f)
                spin=Min(.74f,spin+age*(.54f/.195f));
            arm.performance.Place(knife,spin,weight,view,roll,bladePitch);
            if(inspection>=0) arm.performance.Inspect(knife,view,inspection);
            else if(fromInspect && (charging || action))
                arm.performance.JoinFlip(knife,view,action?arm.heldAtRelease+age:held);
        }
        else arm.performance.Suspend(knife,view,
            settings.hoverDistance+settings.hoverAmplitude*Sin(time*3.45f),tilt,
            action?arm.windAtRelease:arm.wind);
        arm.fx?.Tick(arm.performance,held,action?age:-1,charging,inspection,rightHand && fromInspect);
    }

    static Vector3 Curve(Vector3 a,Vector3 b,Vector3 c,Vector3 d,float t)
    {
        float u=1-t;
        return u*u*u*a+3*u*u*t*b+3*u*t*t*c+t*t*t*d;
    }
}
