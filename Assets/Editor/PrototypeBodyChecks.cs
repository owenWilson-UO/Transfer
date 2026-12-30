using System;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.Rendering;
using Object=UnityEngine.Object;

// Isolated batch playtest. A fixed inspection light and side camera let us
// inspect the shadow without changing the authored scene or player camera.
[InitializeOnLoad]
public static class PrototypeBodyChecks
{
    const string Key="Transfer.CheckBody";
    static Rigidbody body;
    static TransferThrowable tool;
    static PlayerMovement player;
    static Camera lens,side;
    static Light key;
    static SkinnedMeshRenderer suit,shadow;
    static PlayerLook look;
    static Gamepad pad;
    static int frame,step;
    static bool failed;
    static readonly bool taps=Environment.GetCommandLineArgs().Contains("-quickKnives");
    static readonly bool partialDraw=Environment.GetCommandLineArgs().Contains("-partialKnives");
    static readonly bool knives=taps || partialDraw || Environment.GetCommandLineArgs().Contains("-knifePreview");
    static readonly bool movie=Environment.GetCommandLineArgs().Contains("-bodyPreview");
    static readonly FieldInfo Pitch=typeof(PlayerLook).GetField("xRotation",BindingFlags.NonPublic|BindingFlags.Instance);

    static PrototypeBodyChecks()
    {
        if(!Application.isBatchMode || !SessionState.GetBool(Key,false)) return;
        ShaderUtil.allowAsyncCompilation=false;
        EditorApplication.update+=Tick;
        Application.logMessageReceived+=(m,s,t)=>{if(t==LogType.Error || t==LogType.Exception || t==LogType.Assert) failed=true;};
    }

    public static void Run()
    {
        if(!Application.isBatchMode) throw new InvalidOperationException("Batch only");
        EditorSceneManager.OpenScene("Assets/Scenes/Owen/IntroSequence.unity");
        SessionState.SetBool(Key,true);
        EditorApplication.delayCall+=EditorApplication.EnterPlaymode;
    }

    static void CheckSleeve(SkinnedMeshRenderer live,string side)
    {
        var mesh=live.sharedMesh;
        int cloth=Array.FindIndex(live.sharedMaterials,m=>m && m.name=="Coverall");
        if(cloth<0) throw new Exception("Missing coverall on "+side);
        var bind=mesh.bindposes;
        var points=mesh.vertices;
        var weights=mesh.boneWeights;
        var fabric=mesh.GetTriangles(cloth).Distinct().ToArray();
        var bones=live.bones;
        int Index(string part)=>Array.FindIndex(bones,b=>b && b.name.EndsWith(":"+side+part));
        Vector3 Pivot(int bone)=>bind[bone].inverse.MultiplyPoint3x4(Vector3.zero);
        void CheckSpan(int bone,int next,float cuff)
        {
            var origin=Pivot(bone);
            var delta=Pivot(next)-origin;
            var fabricAlongBone=fabric.Where(i=>weights[i].boneIndex0==bone)
                .Select(i=>Vector3.Dot(points[i]-origin,delta.normalized)).ToArray();
            if(fabricAlongBone.Length==0 || fabricAlongBone.Min()>-.01f ||
                fabricAlongBone.Max()<delta.magnitude-cuff)
                throw new Exception("Incomplete sleeve on "+bones[bone].name);
        }
        CheckSpan(Index("Arm"),Index("ForeArm"),0);
        CheckSpan(Index("ForeArm"),Index("Hand"),.054f);
    }

    static void SetUp()
    {
        player=Object.FindAnyObjectByType<PlayerMovement>();
        body=player.GetComponent<Rigidbody>();
        tool=player.GetComponent<TransferThrowable>();
        look=Object.FindAnyObjectByType<PlayerLook>();
        lens=tool.cam.GetComponent<Camera>();
        suit=GameObject.Find("Unit 07 body").GetComponent<SkinnedMeshRenderer>();
        shadow=GameObject.Find("Unit 07 shadow").GetComponent<SkinnedMeshRenderer>();
        if(suit.shadowCastingMode!=ShadowCastingMode.Off || shadow.shadowCastingMode!=ShadowCastingMode.ShadowsOnly ||
           suit.bones.Length!=8 || shadow.sharedMesh.subMeshCount!=1 ||
           player.transform.root.GetComponentsInChildren<SkinnedMeshRenderer>().Any(s=>s.enabled && s.sharedMesh.name=="Ch32"))
            throw new Exception("Body or shadow duplication");
        foreach(string arm in new[]{"Left","Right"})
        {
            var live=player.transform.root.GetComponentsInChildren<SkinnedMeshRenderer>()
                .Single(s=>s.sharedMesh.name=="Manipulator"+arm);
            CheckSleeve(live,arm);
            foreach(string part in new[]{"ForeArm","Hand","HandIndex3","HandThumb3"})
            {
                var bone=live.bones.Single(b=>b && b.name.EndsWith(":"+arm+part));
                if(!shadow.bones.Contains(bone)) throw new Exception("Detached shadow "+bone.name);
            }
        }
        body.position=new(0,1.02f,9);
        pad=InputSystem.AddDevice<Gamepad>();
        Time.captureFramerate=30;
        PlayerMovement.ReviewAxes=()=>new Vector2(0,step>=100 && step<133?1:0);
        side=new GameObject("Inspection view").AddComponent<Camera>();
        side.enabled=false;
        side.fieldOfView=53;
        key=new GameObject("Inspection lamp").AddComponent<Light>();
        key.type=LightType.Spot;
        key.intensity=58;
        key.range=12;
        key.spotAngle=94;
        key.innerSpotAngle=75;
        key.shadows=LightShadows.Soft;
        key.shadowBias=.18f;
        key.shadowNormalBias=.19f;
        key.enabled=false;
        Debug.Log("PASS one suit, one shadow, full sleeves, shared fingers");
    }

    static void Capture(string name)
    {
        var p=body.position;
        Debug.Log($"POSE {name} camera {lens.transform.position-p} hips {suit.bones[0].position-p} chest {suit.bones[1].position-p} boot {suit.bones[4].position-p} sliding {player.isSliding}");
        RelayChecks.Capture(lens,"Unit"+name);
        if(name=="Crouch")
        {
            if(!player.isCrouching || player.EyeDrop<.68f) throw new Exception("Crouch did not settle");
            foreach(int index in new[]{4,7})
                if(Mathf.Abs(suit.bones[index].position.y-(p.y-.867f))>.04f) throw new Exception("Lifted crouch boot");
        }
        if(name=="Slide" && !player.isSliding) throw new Exception("Missed slide");
        side.transform.position=p+new Vector3(2.73f,.76f,1.63f);
        side.transform.LookAt(p+new Vector3(0,-.09f,0));
        RelayChecks.Capture(side,"Side"+name);
    }

    // Steady shot under the actual runway fixtures. The review light stays
    // off. The two abilities are granted only to the disposable test session.
    static void SetUpRunway()
    {
        body.position=new Vector3(-.67f,1.02f,14.75f);
        PlayerMovement.ReviewAxes=()=>Vector2.zero;
        var data=(PlayerUpgradeData)new SerializedObject(tool).FindProperty("upgradeData").objectReferenceValue;
        data.maxTransferAmount=data.maxIgnitionAmount=1;
        tool.transferAmount=player.GetComponent<IgnitionThrowable>().ignitionAmount=1;
        tool.SpawnHandKnife();
        player.GetComponent<IgnitionThrowable>().SpawnHandKnife();
    }

    static void Preview()
    {
        if(step==1) SetUpRunway();
        float pan=Mathf.SmoothStep(0,1,Mathf.InverseLerp(9,41,step))
            -Mathf.SmoothStep(0,1,Mathf.InverseLerp(99,128,step));
        Pitch.SetValue(look,Mathf.Lerp(47,89,pan));
        var input=new GamepadState();
        if(step==57 || step==82) input=input.WithButton(GamepadButton.East);
        InputSystem.QueueStateEvent(pad,input);
        if(step==135) tool.SendMessage("OnThrowStarted",default(InputAction.CallbackContext));
        if(step==147 || step==201)
            typeof(IgnitionThrowable).GetMethod("HandleInput",BindingFlags.Instance|BindingFlags.NonPublic)
                .Invoke(player.GetComponent<IgnitionThrowable>(),new object[]{step==147,step==201});
        if(step==182 && !player.GetComponent<IgnitionThrowable>().BladeReady)
            throw new Exception("Review blade not materialized");
        if(step==187) tool.SendMessage("OnThrowEnded",default(InputAction.CallbackContext));
        if(step==187 || step==201) CheckRelease(step==187,0);
        if(step>=8) RelayChecks.Capture(lens,$"BodyFrame{step:D3}");
        if(step==216)
        {
            var mark=Object.FindObjectsByType<AbilityFX>().Single(x=>x.Kind==AbilityFX.Effect.Puncture);
            var panel=mark.GetComponentInParent<Collider>();
            if(!panel || mark.transform.forward.y<.97f || mark.GetComponentInChildren<Light>() ||
               mark.transform.position.y<=panel.bounds.max.y || mark.transform.position.y>panel.bounds.max.y+.015f)
                throw new Exception("Expected an unlit surface mark on the floor");
            Debug.Log("PASS Ignition impact aligned to floor");
        }
        if(step==231) Finish();
    }

    // Capture on the same frame as the input. Waiting a tick would hide
    // a projectile that was drawn at the physics origin for one frame.
    static ThrowableDetection LiveBlade(bool right)=>Object.FindObjectsByType<ThrowableDetection>()
        .Single(b=>b.TryGetComponent<IgnitionDetection>(out _)!=right);
    static Transform Projectile(bool right)=>LiveBlade(right).GetComponentInChildren<AbilityFX>().transform;

    static Vector3 previousAxis;
    // Check the actual ribbon in world space. Mesh and rigidbody positions
    // differ during the release, and the knife continues spinning in flight.
    static void CheckTransferArc(int expected)
    {
        var knife=Projectile(true);
        var mesh=knife.Find("Light ribbons").GetComponent<MeshFilter>();
        var vertices=mesh.sharedMesh.vertices;
        var index=player.transform.root.GetComponentsInChildren<SkinnedMeshRenderer>()
            .Single(r=>r.sharedMesh.name=="ManipulatorRight").bones
            .Single(b=>b && b.name.EndsWith(":RightHandIndex3"));
        Vector3 finger=index.position+index.up*.022f;

        var indices=mesh.sharedMesh.triangles;
        int strands=0;
        Vector3 Centre(int i)=>mesh.transform.TransformPoint((vertices[i]+vertices[i+1])*.5f);
        // Each quad contributes six indices. Count each continuous strip
        // once even when its first few bends overlap the pinched fingertip.
        for(int k=0;k<indices.Length;)
        {
            int start=indices[k],end=indices[k+1];
            k+=6;
            while(k<indices.Length && indices[k]==end)
            {
                end=indices[k+1];
                k+=6;
            }
            if(Vector3.Distance(Centre(start),finger)>.001f) continue;
            var p=knife.InverseTransformPoint(Centre(end));
            if(Mathf.Abs(p.x)<.001f && Mathf.Abs(p.z)<.001f && p.y>=.044f && p.y<=.220f) strands++;
        }
        if(strands!=expected) throw new Exception($"Transfer lightning at {step} has {strands} connected strands, expected {expected}");
    }

    static void CheckRoll(int elapsed)
    {
        var knife=Projectile(true);
        var view=lens.transform;
        if(Vector3.Dot(knife.forward,view.right)<.99f)
            throw new Exception($"Transfer rolled out of plane at frame {step}");
        if(elapsed>=7)
        {
            float angle=Vector3.SignedAngle(previousAxis,knife.up,view.right);
            if(angle<10 || angle>26) throw new Exception($"Unexpected Transfer rotation {angle} at {step}");
            if(elapsed==20) Debug.Log($"PASS Transfer spins forward at {angle:F1} degrees per frame");
        }
        previousAxis=knife.up;
    }

    static void CheckRelease(bool right,int elapsed)
    {
        var grip=right?tool.GripModel:player.GetComponent<IgnitionThrowable>().GripModel;
        var blade=LiveBlade(right);
        var model=blade.GetComponentInChildren<AbilityFX>().transform;
        if(grip.gameObject.activeInHierarchy || !blade.rb || blade.rb.isKinematic)
            throw new Exception($"Invalid handoff at {step}, grip visible {grip.gameObject.activeInHierarchy}, projectile dynamic {blade.rb && !blade.rb.isKinematic}");
        float gap=Vector3.Distance(model.position,grip.position);
        float angle=Quaternion.Angle(model.rotation,grip.rotation);
        if(gap>.001f || angle>.2f)
            throw new Exception($"Knife left grip early at {step}, gap {gap}, angle {angle}");
        if(elapsed==0) Debug.Log($"PASS {model.name} starts at held pose");
    }

    // Forward-facing 60 Hz take. Finish both launches before the first
    // wall triggers the automatic Transfer warp.
    static void PreviewKnives()
    {
        var fire=player.GetComponent<IgnitionThrowable>();
        if(step==1)
        {
            Time.captureFramerate=60;
            SetUpRunway();
            Pitch.SetValue(look,0f);
        }
        const int arc=86,ember=111;
        int beginRight=taps?arc-1:partialDraw?arc-28:15,beginLeft=taps?ember-1:partialDraw?ember-26:21;
        if(step==beginRight || step==arc)
            tool.SendMessage(step==beginRight?"OnThrowStarted":"OnThrowEnded",default(InputAction.CallbackContext));
        if(step==beginLeft || step==ember)
            typeof(IgnitionThrowable).GetMethod("HandleInput",BindingFlags.Instance|BindingFlags.NonPublic)
                .Invoke(fire,new object[]{step==beginLeft,step==ember});
        if(step>=arc && step<=arc+(taps?3:partialDraw?4:6)) CheckRelease(true,step-arc);
        if(step>=ember && step<=ember+7) CheckRelease(false,step-ember);
        if(!taps && !partialDraw && step>=arc && step<=arc+20) CheckRoll(step-arc);
        bool pinch=!taps && !partialDraw && (step>=36 && step<=46 || step>=arc && step<=arc+6);
        if(pinch || (step>=arc+10 && step<=arc+15))
        {
            var wrist=player.transform.root.GetComponentsInChildren<SkinnedMeshRenderer>()
                .Single(r=>r.sharedMesh.name=="ManipulatorRight").bones
                .Single(b=>b && b.name.EndsWith(":RightHand"));
            var digits=wrist.GetComponentsInChildren<Transform>();
            Transform Bone(string name)=>digits.Single(b=>b.name.EndsWith(":RightHand"+name));
            var index=Bone("Index3");
            var thumb=Bone("Thumb3");
            Vector3 Tip(Transform digit)=>digit.position+digit.up*.022f;
            if(pinch)
            {
                var knife=step<arc?tool.GripModel:Projectile(true);
                var seat=knife.TransformPoint(0,.209f,0);
                // End plates extend 24.4 mm from the joint (ManipulatorBuilder).
                void CheckPad(Transform digit,float radius)
                {
                    var pad=Quaternion.Inverse(digit.rotation)*(seat-digit.position);
                    if(pad.y<0 || pad.y>.026f || new Vector2(pad.x,pad.z).magnitude>radius)
                        throw new Exception($"Missed pinch at {step} on {digit.name} {pad:F4}");
                }
                CheckPad(index,.011f);
                CheckPad(thumb,.013f);
                if(step==arc+6) Debug.Log("PASS Transfer blade between fingertip pads through release");
            }
            else
            {
                var origin=Bone("Index1").position;
                var finger=Tip(index)-origin;
                var aim=lens.transform.TransformPoint(0,0,1)-origin;
                float deviation=Vector3.Angle(finger,aim);
                var indexScreen=lens.WorldToViewportPoint(Tip(index));
                var thumbScreen=lens.WorldToViewportPoint(Tip(thumb));
                var clearance=indexScreen.y-thumbScreen.y;
                if(deviation>8 || clearance<.022f)
                    throw new Exception($"Obstructed Transfer point at {step}, aim error {deviation:F1} degrees, clearance {clearance:F3}");
                if(step==arc+15)
                    Debug.Log($"PASS Transfer follow-through, aim error {deviation:F1} degrees, thumb below tip by {clearance:P1} of view");
            }
        }
        if(step>=arc+5 && step<=arc+23)
        {
            // At 60 Hz the 96–208 ms release flash spans frames 6 through 12.
            CheckTransferArc(step>=arc+6 && step<=arc+12?3:0);
            if(step==arc+23) Debug.Log("PASS three Transfer arcs during release, clear from frame 13");
        }
        if(step==ember+13)
        {
            var shot=Projectile(false);
            float x=lens.WorldToViewportPoint(shot.position).x;
            if(Mathf.Abs(x-.5f)>.01f) throw new Exception($"Off-centre Ignition at {x}");
            Debug.Log($"PASS Ignition crosses centre column at {x:F3}");
        }
        string prefix=taps?"Tap":partialDraw?"Partial":"Cast";
        if(step>=(taps?78:8)) RelayChecks.Capture(lens,$"{prefix}Frame{step:D3}");
        if(step==132) Finish();
    }

    static void Tick()
    {
        if(!EditorApplication.isPlaying || Time.timeSinceLevelLoad<1 || Time.frameCount==frame) return;
        frame=Time.frameCount;
        try
        {
            if(!body) {SetUp();return;}
            step++;
            if(knives) {PreviewKnives();return;}
            if(movie) {Preview();return;}
            var input=new GamepadState();
            if(step==1) Pitch.SetValue(look,89f);
            if(step==9) Capture("Down");
            if(step==10) Pitch.SetValue(look,52f);
            if(step==13) Capture("Lab");
            if(step==14)
            {
                key.transform.position=body.position+new Vector3(-1.6f,3.1f,-2.18f);
                key.transform.LookAt(body.position+Vector3.forward*.65f);
                key.enabled=true;
            }
            if(step==17)
            {
                Capture("Idle");
                var data=(PlayerUpgradeData)new SerializedObject(tool).FindProperty("upgradeData").objectReferenceValue;
                data.maxTransferAmount=data.maxIgnitionAmount=1;
                tool.transferAmount=player.GetComponent<IgnitionThrowable>().ignitionAmount=1;
                player.GetComponent<IgnitionThrowable>().SpawnHandKnife();
                tool.SendMessage("OnThrowStarted",default(InputAction.CallbackContext));
                typeof(IgnitionThrowable).GetMethod("HandleInput",BindingFlags.Instance|BindingFlags.NonPublic)
                    .Invoke(player.GetComponent<IgnitionThrowable>(),new object[]{true,false});
            }
            if(step==27) Capture("Flip");
            if(step==49) {Capture("Ready");tool.Motion.CancelHands();}
            if(step==52) {Pitch.SetValue(look,89f);key.enabled=false;}
            if(step==53 || step==79) input=input.WithButton(GamepadButton.East);
            if(step==59) Capture("Lower");
            if(step==74) Capture("Crouch");
            if(step==85) Capture("Rise");
            if(step==96) Capture("Stand");
            if(step>=99 && step<133) input=input.WithButton(GamepadButton.LeftStick);
            if(step==113) Capture("Sprint");
            if(step==118) input=input.WithButton(GamepadButton.East);
            if(step==126) Capture("Slide");
            if(step==133) Capture("Recover");
            if(step==148)
            {
                Capture("Rest");
                body.position=new Vector3(0,1.01f,14.8f);
                body.linearVelocity=Vector3.zero;
                Pitch.SetValue(look,49f);
            }
            if(step==162) Capture("Overhead");
            if(step==163) { Pitch.SetValue(look,0f); input=input.WithButton(GamepadButton.East); }
            if(step==181) { Capture("LowForward");Finish();return; }
            InputSystem.QueueStateEvent(pad,input);
        }
        catch(Exception e) {Debug.LogException(e);failed=true;Finish();}
    }

    static void Finish()
    {
        EditorApplication.update-=Tick;
        SessionState.EraseBool(Key);
        Time.captureFramerate=0;
        PlayerMovement.ReviewAxes=null;
        if(pad!=null) InputSystem.RemoveDevice(pad);
        if(!failed) Debug.Log("PASS Unit 07 body review");
        EditorApplication.Exit(failed?1:0);
    }
}
