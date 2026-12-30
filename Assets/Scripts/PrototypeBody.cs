using UnityEngine;
using UnityEngine.Rendering;
using B=UnityEngine.HumanBodyBones;

// Sample the existing humanoid movement clips after the first-person IK pass.
// The body and caster share pose transforms. Neither owns physics or input.
[DefaultExecutionOrder(120)]
public sealed class PrototypeBody : MonoBehaviour
{
    public static readonly Vector3[] Pivots={
        new(0,.95f,0),new(0,1.21f,0),
        new(-.107f,.893f,0),new(-.107f,.496f,0),new(-.107f,.126f,0),
        new(.107f,.893f,0),new(.107f,.496f,0),new(.107f,.126f,0),
        new(0,1.59f,0),new(-.286f,1.436f,0),new(.286f,1.436f,0)
    };
    readonly Transform[] joints=new Transform[Pivots.Length];
    readonly Transform[] legs=new Transform[8];
    readonly Transform[] elbows=new Transform[2];
    Transform hips,head,view,frame;
    float plant;
    MoveCamera tracking;
    PlayerMovement player;
    SkinnedMeshRenderer visible,caster;

    internal static void Attach(PlayerMovement runner,Transform camera,Animator left,Animator right)
    {
        var skins=runner.transform.root.GetComponentsInChildren<SkinnedMeshRenderer>(true);
        var body=System.Array.Find(skins,s=>s.transform.parent.name=="FPSBody");
        var dummy=System.Array.Find(skins,s=>s.transform.parent.name=="Ch32_nonPBR");
        var animator=body?body.transform.parent.GetComponentInChildren<Animator>(true):null;
        var suit=Resources.Load<Mesh>("Unit07View");
        var shadow=Resources.Load<Mesh>("Unit07Caster");
        var l=System.Array.Find(skins,s=>s.transform.parent==left.transform);
        var r=System.Array.Find(skins,s=>s.transform.parent==right.transform);
        if(!animator || !animator.isHuman || !suit || !shadow || !l || !r ||
            shadow.bindposeCount!=Pivots.Length+l.bones.Length+r.bones.Length)
        {
            Debug.LogError("Unit 07 body rig mismatch. Rebuild the body after the manipulators.",runner);
            return;
        }
        var model=runner.gameObject.AddComponent<PrototypeBody>();
        model.player=runner;
        model.view=camera;
        model.tracking=camera.GetComponentInParent<MoveCamera>();
        model.frame=body.transform.parent;
        animator.cullingMode=AnimatorCullingMode.AlwaysAnimate;
        model.Bind(animator,l,r,suit,shadow);
        body.enabled=false;
        if(dummy) dummy.enabled=false;
        l.shadowCastingMode=r.shadowCastingMode=ShadowCastingMode.Off;
    }

    SkinnedMeshRenderer Skin(string id,Mesh mesh,Transform[] bones,Material[] materials,ShadowCastingMode mode)
    {
        var skin=new GameObject(id).AddComponent<SkinnedMeshRenderer>();
        skin.transform.SetParent(frame,false);
        skin.rootBone=frame;
        skin.sharedMesh=mesh;
        skin.bones=bones;
        skin.sharedMaterials=materials;
        skin.shadowCastingMode=mode;
        skin.localBounds=new Bounds(new Vector3(0,.93f,0),new Vector3(3.2f,3.4f,3.6f));
        skin.quality=SkinQuality.Bone1;
        skin.updateWhenOffscreen=false;
        return skin;
    }

    void Bind(Animator driver,SkinnedMeshRenderer left,SkinnedMeshRenderer right,Mesh suit,Mesh shadow)
    {
        hips=driver.GetBoneTransform(B.Hips);
        head=driver.GetBoneTransform(B.Head);
        B[] lower={B.LeftUpperLeg,B.LeftLowerLeg,B.LeftFoot,B.LeftToes,
            B.RightUpperLeg,B.RightLowerLeg,B.RightFoot,B.RightToes};
        for(int i=0;i<lower.Length;i++) legs[i]=driver.GetBoneTransform(lower[i]);
        var rig=new GameObject("Unit 07 joints").transform;
        rig.SetParent(frame,false);
        string[] names={"Waist","Chest","Left thigh","Left shin","Left boot","Right thigh","Right shin","Right boot","Head","Left sleeve","Right sleeve"};
        for(int i=0;i<joints.Length;i++)
        {
            joints[i]=new GameObject(names[i]).transform;
            joints[i].SetParent(rig,false);
            joints[i].localPosition=Pivots[i];
        }
        var materials=Resources.Load<GameObject>("LabUnit07").GetComponent<MeshRenderer>().sharedMaterials;
        visible=Skin("Unit 07 body",suit,joints[..8],materials,ShadowCastingMode.Off);
        var all=new Transform[shadow.bindposeCount];
        joints.CopyTo(all,0);
        var a=left.bones;
        var b=right.bones;
        a.CopyTo(all,joints.Length);
        b.CopyTo(all,joints.Length+a.Length);
        elbows[0]=System.Array.Find(a,t=>t && t.name.EndsWith(":LeftForeArm"));
        elbows[1]=System.Array.Find(b,t=>t && t.name.EndsWith(":RightForeArm"));
        caster=Skin("Unit 07 shadow",shadow,all,new[]{left.sharedMaterial},ShadowCastingMode.ShadowsOnly);
        caster.receiveShadows=false;
    }

    void Span(int index,Vector3 start,Vector3 end,float length)
    {
        var delta=end-start;
        var turn=Quaternion.FromToRotation(-frame.up,delta)*frame.rotation;
        joints[index].SetPositionAndRotation(start,turn);
        joints[index].localScale=new Vector3(1,delta.magnitude/length,1);
    }

    // Existing lab fill lights are unshadowed. Give just one nearby
    // overhead fixture a shadow map. Keep the source fixed to the room.
    Light[] fixtures;
    Light activeLight;
    float checkAt,originalStrength;
    void Start()
    {
        fixtures=System.Array.FindAll(Object.FindObjectsByType<Light>(),
            l=>l.gameObject.scene==gameObject.scene && l.type==LightType.Point &&
            l.name=="Recessed light" && l.shadows==LightShadows.None);
    }

    void Restore()
    {
        if(!activeLight) return;
        activeLight.shadows=LightShadows.None;
        activeLight.shadowStrength=originalStrength;
        activeLight=null;
    }
    void OnDisable()=>Restore();

    void TrackLighting()
    {
        if(activeLight) activeLight.shadowStrength=Mathf.MoveTowards(activeLight.shadowStrength,.88f,Time.deltaTime*4);
        if(fixtures==null || Time.time<checkAt) return;
        checkAt=Time.time+.14f;
        Light next=null;
        float best=.045f;
        foreach(var lamp in fixtures)
        {
            if(!lamp || !lamp.isActiveAndEnabled) continue;
            var delta=lamp.transform.position-player.transform.position;
            if(delta.y<1.03f || delta.sqrMagnitude>lamp.range*lamp.range*.68f) continue;
            float score=lamp.intensity/(1+delta.sqrMagnitude)*(lamp==activeLight?1.28f:1);
            if(score>best) { best=score;next=lamp; }
        }
        if(next==activeLight) return;
        Restore();
        if(!next) return;
        activeLight=next;
        originalStrength=next.shadowStrength;
        next.shadowStrength=0;
        next.shadows=LightShadows.Soft;
    }

    void LateUpdate()
    {
        if(!visible || !caster) return;
        TrackLighting();
        var up=frame.up;
        var forward=frame.forward;
        var right=frame.right;
        // The imported crouch raises the ankles in root space. Use the
        // physical capsule height for compression instead, with a seated
        // slide and a planted squat. Preserve the authored running stride.
        float low=tracking && !tracking.FollowCrouch?0:player.Compression;
        float slide=tracking?tracking.SlidePose:player.isSliding?1:0;
        float down=Mathf.Max(slide,Mathf.SmoothStep(0,1,low));
        // Give the old leg clip time to exit its lifted-foot crouch.
        plant=Mathf.Max(down,Mathf.MoveTowards(plant,0,Time.deltaTime*3.5f));
        var ground=player.transform.position-up;
        // Recline behind the hips and carry the knees forward, keeping the
        // seated pelvis in front of the eye while the boots lead the slide.
        var hip=Vector3.Lerp(hips.position,ground+up*Mathf.Lerp(.34f,.217f,slide)
            +forward*Mathf.Lerp(-.206f,.218f,slide)+right*(slide*.054f),down);
        var spine=Vector3.Slerp((head.position-hips.position).normalized,
            (up+forward*Mathf.Lerp(.19f,-1.17f,slide)).normalized,down);
        // A low frame rate can leave the tracking camera behind the
        // rigidbody on a sprint. Maintain clearance without moving the eye.
        float look=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.46f,.95f,-view.forward.y));
        float clearance=Vector3.Dot(view.position-hip,forward);
        float front=Mathf.Max(0,Vector3.Dot(spine,forward))*.47f;
        // During recovery the standing animation can put the chest through
        // the near plane before the camera catches up. Keep the collar back.
        float seated=slide*down;
        float margin=Mathf.Lerp(.21f,.24f,look)+front;
        float recovery=Mathf.SmoothStep(0,1,Mathf.InverseLerp(0,.32f,plant));
        float retreat=Mathf.Max(0,margin-clearance)*Mathf.Max(look,recovery);
        hip-=forward*retreat*(1-seated);
        var lean=Quaternion.FromToRotation(up,spine)*frame.rotation;
        joints[0].SetPositionAndRotation(hip,lean);
        Vector3 rib=hip+spine*.26f;
        joints[1].SetPositionAndRotation(rib,lean);
        var neck=rib+spine*.38f;
        joints[8].SetPositionAndRotation(neck,Quaternion.Slerp(lean,view.rotation,.64f));
        for(int i=0;i<2;i++)
        {
            int j=4*i,k=2+3*i,sign=2*i-1;
            var thigh=hip+right*(.104f*sign)-spine*.057f;
            var knee=legs[j+1].position;
            var foot=legs[j+2].position;
            var toe=legs[j+3];
            var facing=toe?toe.position-foot:forward;
            var sole=Quaternion.LookRotation(facing,up)*Quaternion.Euler(-34,0,0);
            var ankle=foot+sole*new Vector3(0,.023f,.026f);
            if(plant>0)
            {
                // Lead with the right heel. Fold the left shin across the
                // deck, with its knee pointing out and the boot turned in.
                bool tuck=i==0;
                float reach=Mathf.Lerp(tuck?.088f:-.052f,tuck?.64f:.991f,slide);
                float width=Mathf.Lerp(sign*.171f,tuck?-.101f:.342f,slide);
                // Different clearances for the side of the boot and the heel.
                var planted=ground+right*width+up*Mathf.Lerp(.133f,tuck?.142f:.130f,slide)+forward*reach;
                planted-=forward*retreat*(1-seated)*slide;
                var axis=planted-thigh;
                var guide=up+forward*.75f+right*(sign*.43f);
                if(tuck) guide=Vector3.Lerp(guide,up*.24f-right,slide);
                var pole=Vector3.ProjectOnPlane(guide,axis).normalized;
                var bend=Vector3.Lerp(thigh,planted,.518f)+pole*Mathf.Sqrt(Mathf.Max(.001f,.147f-axis.sqrMagnitude*.25f));
                knee=Vector3.Lerp(knee,bend,plant);
                ankle=Vector3.Lerp(ankle,planted,plant);
                var squat=Quaternion.Euler(0,sign*11,0);
                var roll=tuck?Quaternion.Euler(-19,67,59):Quaternion.Euler(-65,9,0);
                sole=Quaternion.Slerp(sole,frame.rotation*Quaternion.Slerp(squat,roll,slide),plant);
            }
            Span(k,thigh,knee,.397f);
            Span(k+1,knee,ankle,.37f);
            joints[k+2].SetPositionAndRotation(ankle,sole);
            var shoulder=rib+spine*.226f+right*(sign*.246f);
            Span(9+i,shoulder,elbows[i].position,.323f);
        }
    }
}
