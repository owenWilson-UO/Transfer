using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEditor;
using Unity.Collections;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using Object=UnityEngine.Object;

// No component, override or camera is saved to a scene. The runner lives for
// one play session and hands the resulting frames to the review window.
[InitializeOnLoad]
public static class TransferReview
{
    public enum Shot { Benchmark, Idle, Walk, Sprint, Strafe, Jump, Fall, Land, Slide,
        Throw, Teleport, Reacquire, Rapid, Clip, Signature, Dim, RunningCast, Tap, Cancel, Heat, Burst, MidFlip, Forge, Alternate, Dual, Crouch, FireTap, Pitch, Cutoff, SlideCast, WallLeft, WallRight, WallCast, WallAim, WallFire, WallBlock, WarpDim, Seal, Debris, Link, Temper, TurnCast, LinkLoad, LinkSnap, LinkAbort, LinkTap, Cells, CellRun, Recharge, LinkHold, LinkStow, SlowFocus, SlowExpire, SprintJump }
    [Serializable] class Request
    {
        public Shot shot;
        public int fps;
        public bool rearDraw=true;
        public string folder,previousScene,clip,variant;
        public float seconds;
    }
    const string Key="Transfer.Review.Request";
    public const string Root="Logs/TransferReview";
    public const string Idle="Assets/Models/Animations/FP_Idle.anim";
    static Request request;
    static RelayTrial trial;
    static TransferThrowable tool;
    static IgnitionThrowable burner;
    static StreamWriter hands;
    static BinaryWriter mix;
    static bool fireReleased;
    static GameObject obstacle;
    static int contactFrame,clearFrame,castCount;
    static IgnitionBurn activeBurn;
    static bool LinkCast(Shot s)=>s==Shot.Link || s==Shot.LinkHold || s==Shot.LinkSnap || s==Shot.LinkTap;
    static bool SocketShot(Shot s)=>LinkCast(s) || s==Shot.LinkLoad || s==Shot.LinkAbort || s==Shot.LinkStow;
    static int LinkFrame(Shot s)=>Mathf.RoundToInt((s==Shot.LinkHold?5f:s==Shot.LinkTap?.68f:s==Shot.LinkSnap?.98f:2.25f)*request.fps);
    static Transform hatch,projection;
    static MeshFilter ribbons;
    static Transform[] tips;
    static readonly System.Collections.Generic.List<Vector4> ribbonUV=new();
    static readonly System.Collections.Generic.List<Color> ribbonColors=new();
    static int hatchFrame,popFrame,linkFrame;
    static bool FocusShot(Shot s)=>s==Shot.SlowFocus || s==Shot.SlowExpire;
    static bool MeterShot(Shot s)=>FocusShot(s) || s==Shot.Cells || s==Shot.CellRun || s==Shot.Recharge;
    static Renderer blueMeter,purpleMeter;
    static Renderer[] thermal;
    static MaterialPropertyBlock meterProps;
    static bool spentPair;
    static bool BurnShot(Shot s)=>s==Shot.Seal || s==Shot.Debris;
    static int rolls,catches;
    static Transform fingerL,fingerR;
    static PlayerMovement movement;
    static LabFoley foley;
    static WallRun run;
    static Mesh wallMesh;
    static SkinnedMeshRenderer wallSkin;
    static readonly System.Collections.Generic.List<Vector3> surfacePoints=new();
    static float SurfaceClearance(Transform contact,out float padGap)
    {
        padGap=0;
        if(!wallMesh || run.ContactSide==0) return 0;
        padGap=float.PositiveInfinity;
        wallSkin.BakeMesh(wallMesh);
        wallMesh.GetVertices(surfacePoints);
        var toWorld=wallSkin.localToWorldMatrix;
        float min=float.PositiveInfinity;
        foreach(var vertex in surfacePoints)
        {
            var point=toWorld.MultiplyPoint3x4(vertex);
            // Only the glove, cuff and fingers. Exclude the upper arm.
            if((point-contact.position).sqrMagnitude>.24f*.24f) continue;
            float distance=Vector3.Dot(point-run.ContactPoint,run.wallNormal);
            if(Vector3.Dot(point-contact.position,contact.up)>.12f)
                padGap=Mathf.Min(padGap,distance);
            min=Mathf.Min(min,distance);
        }
        return min;
    }
    static bool West(Shot s)=>s==Shot.WallLeft || s==Shot.WallFire || s==Shot.WallBlock;
    static bool WallShot(Shot s)=>West(s) || s==Shot.WallRight || s==Shot.WallCast || s==Shot.WallAim;
    static Rigidbody body;
    static Animator[] arms;
    static Transform left,right,grip;
    static Camera view;
    static AnimationClip clip;
    static Gamepad pad;
    static RenderTexture rt;
    static Texture2D image;
    static StreamWriter trace;
    static int index,lastFrame;
    static bool recording,flying,shifted,hadKnife,returned,closing;
    static Vector3 position;
    static float baseHeight,arrival;
    static int previousRate;

    static TransferReview()
    {
        EditorApplication.playModeStateChanged+=State;
        if(SessionState.GetString(Key,"")!="") EditorApplication.update+=Pump;
    }

    public static string Start(string shot,int fps=30,string version="original",string clipPath="",string replacement="")
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating)
            throw new InvalidOperationException("Wait for Edit Mode and a clean compilation.");
        if(fps!=30 && fps!=60) throw new ArgumentException("Select 30 or 60 fps.");
        var scene=AssetDatabase.LoadAssetAtPath<SceneAsset>("Assets/Lab/Relay07.unity");
        if(!scene) throw new InvalidOperationException("Relay 07 is missing.");
        if(!Enum.TryParse(shot,out Shot which) || !Enum.IsDefined(typeof(Shot),which)) throw new ArgumentException(shot);
        string tag=new string(version.Where(c=>char.IsLetterOrDigit(c)||c=='-'||c=='_').Take(40).ToArray());
        var src=AssetDatabase.LoadAssetAtPath<AnimationClip>(string.IsNullOrEmpty(clipPath)?Idle:clipPath);
        if(!src || !string.IsNullOrEmpty(replacement) && !AssetDatabase.LoadAssetAtPath<AnimationClip>(replacement))
            throw new ArgumentException("Choose an existing clip.");
        var cfg=new Request{shot=which,fps=fps,variant=replacement,clip=AssetDatabase.GetAssetPath(src),
            seconds=FocusShot(which)?5f:which==Shot.LinkHold?7.3f:which==Shot.LinkStow?4.3f:which==Shot.Cells?6:which==Shot.Recharge?8:which==Shot.CellRun?3:which==Shot.Temper?5.65f:LinkCast(which)?4.55f:BurnShot(which)?5.3f:which==Shot.Forge || which==Shot.Dual || which==Shot.Alternate?3.1f:which==Shot.Signature?3.4f:which==Shot.RunningCast?3.2f:which==Shot.Clip?src.length:which==Shot.Benchmark?5:which==Shot.Idle?3.4f:which==Shot.Rapid?3:2.4f,
            previousScene=AssetDatabase.GetAssetPath(EditorSceneManager.playModeStartScene),
            folder=Path.Combine(Root,which==Shot.Clip?src.name:which.ToString(),string.IsNullOrEmpty(tag)?"review":tag,
                DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fff")+"-"+fps+"fps")};
        Directory.CreateDirectory(cfg.folder);
        var json=JsonUtility.ToJson(cfg,true);
        File.WriteAllText(Path.Combine(cfg.folder,"request.json"),json);
        SessionState.SetString(Key,json);
        EditorSceneManager.playModeStartScene=scene;
        EditorApplication.update-=Pump;
        EditorApplication.update+=Pump;
        closing=false;
        EditorApplication.EnterPlaymode();
        return cfg.folder;
    }

    // The long-lived local CI editor owns a project lock between MCP calls.
    // Only close the specific, idle batch process launched by this session.
    public static string FinishBatch(int expectedPid)
    {
        if(!Application.isBatchMode || System.Diagnostics.Process.GetCurrentProcess().Id!=expectedPid ||
           EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling ||
           EditorApplication.isUpdating || SessionState.GetString(Key,"")!="")
            throw new InvalidOperationException("No matching idle batch editor.");
        for(int i=0;i<UnityEngine.SceneManagement.SceneManager.sceneCount;i++)
            if(UnityEngine.SceneManagement.SceneManager.GetSceneAt(i).isDirty)
                throw new InvalidOperationException("Unsaved scene.");
        EditorApplication.delayCall+=()=>EditorApplication.Exit(0);
        return "Closing idle batch session.";
    }

    public static string Channels(int fps,string version,string shots)
    {
        var list=shots.Split(',');
        foreach(var name in list)
            if(!Enum.TryParse<Shot>(name,out _)) throw new ArgumentException(name);
        var first=Start(list[0],fps,version);
        SessionState.SetString(Key+".Remaining",string.Join(",",list.Skip(1)));
        return first;
    }

    public static string Suite(int fps=30)
    {
        string[] shots=Enum.GetNames(typeof(Shot));
        SessionState.SetString(Key+".Remaining",string.Join(",",shots.Skip(1)));
        try { return Start(shots[0],fps,"suite"); }
        catch { SessionState.EraseString(Key+".Remaining"); throw; }
    }

    static void State(PlayModeStateChange state)
    {
        string json=SessionState.GetString(Key,"");
        if(json=="") return;
        if(state==PlayModeStateChange.ExitingPlayMode) Clean();
        if(state!=PlayModeStateChange.EnteredEditMode) return;
        EditorApplication.update-=Pump;
        var cfg=JsonUtility.FromJson<Request>(json);
        EditorSceneManager.playModeStartScene=string.IsNullOrEmpty(cfg.previousScene)?null:
            AssetDatabase.LoadAssetAtPath<SceneAsset>(cfg.previousScene);
        SessionState.EraseString(Key);
        SessionState.SetString("Transfer.LastTake",cfg.folder);
        string queued=SessionState.GetString(Key+".Remaining","");
        SessionState.EraseString(Key+".Remaining");
        if(queued!="" && File.Exists(Path.Combine(cfg.folder,"done.txt")))
        {
            var next=queued.Split(',');
            EditorApplication.delayCall+=()=>
            {
                Start(next[0],cfg.fps,new DirectoryInfo(cfg.folder).Parent.Name);
                SessionState.SetString(Key+".Remaining",string.Join(",",next.Skip(1)));
            };
        }
    }

    static void Pump()
    {
        if(closing || !EditorApplication.isPlaying || EditorApplication.isPaused ||
           Time.timeSinceLevelLoad<1 || lastFrame==Time.frameCount) return;
        lastFrame=Time.frameCount;
        try
        {
            if(!recording)
            {
                request=JsonUtility.FromJson<Request>(SessionState.GetString(Key,""));
                Begin();
                if(!Application.isBatchMode) trial.StartCoroutine(EndOfFrame());
                return;
            }
            if(Application.isBatchMode) Advance();
        }
        catch(Exception e){ Finish(e); }
    }

    static IEnumerator EndOfFrame()
    {
        var end=new WaitForEndOfFrame();
        while(recording && !closing)
        {
            yield return end;
            if(!recording || closing) yield break;
            try { Advance(); }
            catch(Exception e){ Finish(e); }
        }
    }

    static void Begin()
    {
        trial=Object.FindAnyObjectByType<RelayTrial>();
        if(!trial) throw new Exception("Review needs Relay07.");
        previousRate=Time.captureFramerate;
        recording=true;
        flying=shifted=hadKnife=returned=false;
        Time.captureFramerate=request.fps;
        tool=trial.transfer;
        body=trial.runner;
        view=tool.cam.GetComponent<Camera>();
        movement=body.GetComponent<PlayerMovement>();
        foley=body.GetComponent<LabFoley>();
        if(!tool.Motion || !foley || !view) throw new Exception("Missing first-person rig.");
        if(request.shot==Shot.Dim || request.shot==Shot.Pitch || request.shot==Shot.WarpDim)
        {
            foreach(var lamp in Object.FindObjectsByType<Light>()) lamp.intensity*=.13f;
            RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight=new Color(.015f,.021f,.037f);
            RenderSettings.reflectionIntensity=.06f;
            RenderSettings.ambientIntensity*=.12f;
        }
        movement.enabled=false;
        // Grounded sprint uses the real return-to-ground FOV blend too.
        // Other shots still stage gravity and airborne state explicitly.
        run=body.GetComponent<WallRun>();
        run.enabled=request.shot==Shot.Sprint || WallShot(request.shot);
        if(WallShot(request.shot))
            typeof(PlayerMovement).GetProperty("verticalMovement").SetValue(movement,1f);
        body.GetComponent<PlayerLook>().enabled=false;
        body.interpolation=RigidbodyInterpolation.None;
        body.linearDamping=0;
        body.detectCollisions=false;
        foreach(var s in Object.FindObjectsByType<LabStation>()) s.gameObject.SetActive(false);
        if(FocusShot(request.shot))
            trial.loadout.maxSlowMotionDuration=request.shot==Shot.SlowExpire?2f:3f;
        trial.loadout.maxTransferAmount=tool.transferAmount=2;
        var fire=burner=body.GetComponent<IgnitionThrowable>();
        fireReleased=false;
        contactFrame=clearFrame=-1;
        activeBurn=null;
        castCount=TransferAudio.Current.FireCasts;
        rolls=TransferAudio.Current.Rolls;
        catches=TransferAudio.Current.Catches;
        trial.loadout.maxIgnitionAmount=fire.ignitionAmount=1;
        tool.SpawnHandKnife();
        fire.SpawnHandKnife();
        pad=InputSystem.AddDevice<Gamepad>();
        arms=view.transform.parent.GetComponentsInChildren<Animator>(true)
            .Where(a=>a.runtimeAnimatorController && a.runtimeAnimatorController.name=="FP_Dummy").ToArray();
        if(arms.Length!=2) throw new Exception("Expected both FP_Dummy arm animators.");
        Transform Hand(string side)=>arms.First(a=>a.name.EndsWith(side.ToUpperInvariant()))
            .GetComponentsInChildren<Transform>(true).First(b=>b.name.EndsWith(":"+side+"Hand"));
        left=Hand("Left");
        fingerL=left.GetComponentsInChildren<Transform>().First(t=>t.name.EndsWith(":LeftHandIndex3"));
        right=Hand("Right");
        fingerR=right.GetComponentsInChildren<Transform>().First(t=>t.name.EndsWith(":RightHandIndex3"));
        if(WallShot(request.shot))
        {
            string meshName=West(request.shot)?"ManipulatorLeft":"ManipulatorRight";
            wallSkin=arms.SelectMany(a=>a.GetComponentsInChildren<SkinnedMeshRenderer>())
                .First(r=>r.sharedMesh && r.sharedMesh.name==meshName);
            wallMesh=new Mesh();
        }
        hands=new StreamWriter(Path.Combine(request.folder,"hands.csv"));
        hands.WriteLine("frame,right,left,transfer,ignition,indexUp,bladeUp,fireForward,arcForward,fireCount,arcCount,hotIn,hotForward,palmIn,palmForward,formed,tipX,tipY");
        var model=(GameObject)typeof(TransferThrowable).GetField("gripModel",
            System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance).GetValue(tool);
        grip=model?model.transform:null;
        clip=AssetDatabase.LoadAssetAtPath<AnimationClip>(string.IsNullOrEmpty(request.variant)?request.clip:request.variant);
        if(request.shot==Shot.Clip || !string.IsNullOrEmpty(request.variant))
        {
            if(request.shot==Shot.Clip) tool.Motion.enabled=false;
            foreach(var a in arms)
            {
                var swap=new AnimatorOverrideController(a.runtimeAnimatorController);
                swap["FP_Idle"]=clip;
                a.runtimeAnimatorController=swap;
            }
        }
        if(Application.isBatchMode)
        {
            // At 48 kHz a 60 Hz frame is shorter than the default 1024-sample
            // DSP buffer. Use the matching 30 Hz take for the sound pass.
            AudioSettings.GetDSPBufferSize(out int block,out _);
            if(AudioSettings.outputSampleRate/request.fps>=block &&
                AudioSettings.speakerMode==AudioSpeakerMode.Stereo && AudioRenderer.Start())
            {
                mix=new BinaryWriter(File.Create(Path.Combine(request.folder,"mix.f32")));
                File.WriteAllText(Path.Combine(request.folder,"audio.rate"),AudioSettings.outputSampleRate.ToString());
            }
            rt=new RenderTexture(1280,720,24);
            view.targetTexture=rt;
            view.enabled=false;
            image=new Texture2D(1280,720,TextureFormat.RGB24,false);
        }
        else
        {
            EditorWindow.GetWindow(typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView")).Focus();
        }
        trace=new StreamWriter(Path.Combine(request.folder,"poses.csv"));
        trace.WriteLine("frame,time,x,y,z,fov,leftBend,rightBend,rightX,rightY,rightZ,qx,qy,qz,qw,knife,airborne,teleported,bladeX,bladeY,bladeZ,axisX,axisY,axisZ,tipZ,pommelZ,indexX,indexY,indexZ,thumbX,thumbY,thumbZ,leftX,leftY,leftZ,wallSide,palmDot,wristGap,indexGap,tilt,gloveGap,padGap,warping,distortion");
        position=new Vector3(-1.6f,1,-3.5f);
        if(WallShot(request.shot))
            position=new Vector3(West(request.shot)?-10.64f:10.64f,1,West(request.shot)?15.85f:56.1f);
        if(SocketShot(request.shot) && request.shot!=Shot.LinkLoad)
        {
            trial.loadout.maxPsylinkAmount=1;
            position=new Vector3(7,1,56);
        }
        obstacle=null;
        if(BurnShot(request.shot))
        {
            if(request.shot==Shot.Seal)
            {
                obstacle=GameObject.FindWithTag("IgnitionInteractable");
                position=new Vector3(0,1,82);
            }
            else
            {
                obstacle=UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/IgnitionInteractable.prefab"));
                var box=obstacle.GetComponent<Collider>().bounds;
                obstacle.transform.position+=new Vector3(-1.9f,1.55f,3)-box.center;
            }
            if(!obstacle) throw new Exception("No thermal target");
        }
        baseHeight=position.y;
        if(MeterShot(request.shot))
        {
            int tier=request.shot==Shot.Cells?1:3;
            trial.loadout.maxPsylinkAmount=tier;
            trial.loadout.maxTransferAmount=tool.transferAmount=tier;
            trial.loadout.maxIgnitionAmount=fire.ignitionAmount=tier;
        }
        if(MeterShot(request.shot) || SocketShot(request.shot))
        {
            blueMeter=right.parent.Find("Capacitors").GetComponent<Renderer>();
            purpleMeter=left.parent.Find("LinkMeter").GetComponent<Renderer>();
            thermal=left.GetComponentsInChildren<Renderer>(true)
                .Where(r=>r.name=="ThermalPlate").OrderByDescending(r=>r.transform.parent.name).ToArray();
            if(thermal.Length!=3) throw new Exception("Missing index plates");
            meterProps=new MaterialPropertyBlock();
            spentPair=false;
        }
        // Let the off-camera inventory grant finish. LinkLoad records the grant itself.
        index=-request.fps*(trial.loadout.maxPsylinkAmount>0?2:1);
        if(SocketShot(request.shot))
        {
            hatch=left.Find("PsySocket(Clone)/Distal");
            projection=view.transform.Find("Psylink field/LabPsylink(Clone)");
            if(!hatch || !projection) throw new Exception("Missing Psylink hardware");
            hatchFrame=popFrame=linkFrame=-1;
            ribbons=projection.parent.Find("Light ribbons").GetComponent<MeshFilter>();
            tips=left.GetComponentsInChildren<Transform>().Where(b=>b.name.Contains(":LeftHand") && b.name.EndsWith("3")).ToArray();
            if(tips.Length!=5) throw new Exception("Expected five left fingertip bones");
        }
        Stage();
    }

    static void Flag(string name,bool on)=>typeof(PlayerMovement).GetProperty(name).SetValue(movement,on);
    static float Ramp(float t,float a,float b)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,t));
    static bool Cast(Shot s)=>s==Shot.Recharge || s==Shot.Benchmark || s==Shot.Throw || s==Shot.Teleport || s==Shot.Reacquire || s==Shot.Signature || s==Shot.RunningCast || s==Shot.Tap || s==Shot.Burst || s==Shot.MidFlip || s==Shot.Alternate || s==Shot.Dual || s==Shot.SlideCast || s==Shot.WallCast || s==Shot.WarpDim;

    static void Stage()
    {
        float t=(float)index/request.fps;
        Shot s=request.shot;
        float forward=0,side=0,vertical=0,drop=0;
        bool slide=false,air=false;
        float launch=s==Shot.Recharge?1.4f:s==Shot.WallCast?1.46f:s==Shot.SlideCast?1.32f:s==Shot.Alternate?.47f:s==Shot.Dual?1.77f:s==Shot.Benchmark?2.7f:s==Shot.Signature?1.95f:s==Shot.RunningCast?1.18f:.72f;
        if(t>=0)
        {
            switch(s)
            {
                case Shot.WallLeft: case Shot.WallRight: case Shot.WallCast: case Shot.WallAim: case Shot.WallFire: case Shot.WallBlock:
                    // Relay 07's two outside lanes. The regular WallRun rays
                    // choose the surface and control gravity, roll and FOV.
                    bool west=West(s);
                    float entry=Ramp(t,.18f,.54f);
                    float exit=Ramp(t,1.49f,1.88f);
                    forward=9;
                    position.x=(west?-1:1)*(10.64f+.83f*(entry-exit));
                    drop=-.85f*(Ramp(t,.21f,.61f)-Ramp(t,west?1.51f:1.73f,west?1.93f:2.27f));
                    air=t>.21f && t<(west?1.93f:2.27f);
                    vertical=(baseHeight-drop-position.y)*request.fps;
                    float aim=s==Shot.WallAim?Mathf.Sin((t-.96f)*6)*entry*(1-exit):0;
                    view.transform.parent.localRotation=Quaternion.Euler(17*aim,14*aim,run.tilt);
                    if(s==Shot.WallFire || s==Shot.WallBlock) goto case Shot.Forge;
                    break;
                case Shot.RunningCast:
                    forward=10*Ramp(t,0,.34f)*(1-Ramp(t,.96f,1.66f));
                    float flight=t-.76f;
                    air=flight>0 && flight<1;
                    if(air){drop=-6*flight*(1-flight);vertical=6-12*flight;}
                    break;
                case Shot.Crouch:
                    drop=.64f*(Ramp(t,.3f,.57f)-Ramp(t,1.6f,1.95f)); break;
                case Shot.Cells:
                    // Only the presentation reel sets counts directly. Recharge
                    // below exercises real expenditures and the HUD cooldown.
                    int tier=t<1.2f?1:t<2.4f?2:3;
                    int stock=t<3.8f?tier:t<4.4f?2:t<5?1:0;
                    trial.loadout.maxTransferAmount=trial.loadout.maxIgnitionAmount=trial.loadout.maxPsylinkAmount=tier;
                    tool.transferAmount=burner.ignitionAmount=stock;
                    break;
                case Shot.SlowFocus: case Shot.SlowExpire:
                    if(index==request.fps || (s==Shot.SlowFocus && index==3*request.fps))
                        movement.SlowMotion();
                    forward=7*Ramp(t,0,.4f)*(1-Ramp(t,4,4.6f));
                    break;
                case Shot.CellRun:
                    forward=10*Ramp(t,.21f,.59f)*(1-Ramp(t,2.17f,2.66f));
                    break;
                case Shot.Recharge:
                    goto case Shot.Forge;
                case Shot.LinkLoad:
                    if(t>=.4f) trial.loadout.maxPsylinkAmount=1;
                    break;
                case Shot.Link: case Shot.LinkHold: case Shot.LinkStow: case Shot.LinkSnap: case Shot.LinkAbort: case Shot.LinkTap:
                    // Psylink casts from the Camera Holder, above the child camera's roll.
                    var holder=view.transform.parent;
                    holder.rotation=Quaternion.Slerp(Quaternion.identity,
                        Quaternion.LookRotation(new Vector3(7,0,66.5f)-holder.position),
                        Ramp(t,.35f,.7f)*(s==Shot.LinkStow?1-Ramp(t,3.45f,3.62f):s==Shot.LinkAbort?1-Ramp(t,1.03f,1.16f):1));
                    if(LinkCast(s) && index==LinkFrame(s))
                        typeof(PsylinkThrowable).GetField("launchRequested",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance)
                            .SetValue(body.GetComponent<PsylinkThrowable>(),true);
                    break;
                case Shot.Seal: case Shot.Debris: case Shot.Temper: case Shot.TurnCast: case Shot.Pitch: case Shot.Cutoff: case Shot.Heat: case Shot.Forge: case Shot.FireTap: case Shot.Dual: case Shot.Alternate:
                    if(s==Shot.Heat || s==Shot.Dual) forward=10*Ramp(t,0,.3f)*(1-Ramp(t,1.1f,1.5f));
                    float press=West(s)?.73f:s==Shot.Alternate?.53f:s==Shot.Dual?.46f:.35f;
                    float release=s==Shot.TurnCast?1.24f:s==Shot.Temper?4.6f:s==Shot.WallBlock?1.5f:s==Shot.WallFire?1.91f:s==Shot.FireTap?.415f:s==Shot.Alternate?.81f:s==Shot.Heat?.96f:s==Shot.Dual?1.49f:2.12f;
                    bool down=index==Mathf.RoundToInt(press*request.fps);
                    bool up=index==Mathf.RoundToInt(release*request.fps);
                    if(s==Shot.Pitch)
                        view.transform.localRotation=Quaternion.Euler(
                            31*Ramp(t,.95f,1.26f)-62*Ramp(t,1.31f,1.76f)+31*Ramp(t,1.81f,2.07f),0,0);
                    if(s==Shot.Cutoff)
                    {
                        if(index==Mathf.RoundToInt(.76f*request.fps)) burner.CancelPreparation();
                        up=false;
                        if(t>1 && (burner.Charging || burner.ignitionAmount!=1 || burner.BladeReady))
                            throw new Exception("Interrupted left summon still active");
                    }
                    if(down || up)
                    {
                        const System.Reflection.BindingFlags flags=System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance;
                        typeof(IgnitionThrowable).GetMethod("HandleInput",flags).Invoke(burner,new object[]{down,up});
                        if(up) fireReleased=burner.ignitionAmount==(s==Shot.Recharge?2:0);
                        if(up && s==Shot.WallBlock)
                        {
                            // The left launch volume is obstructed until push-off.
                            if(run.ContactSide!=-1 || burner.Charging || burner.ignitionAmount!=1)
                                throw new Exception("Obstructed launch should cancel without spending Ignition");
                        }
                        else if(down && !burner.Charging || up && !fireReleased) throw new Exception("Ignition input failed");
                    }
                    break;
                case Shot.Cancel:
                    if(index==request.fps/2 || index==request.fps)
                        FlagThrow(index==request.fps/2);
                    break;
                case Shot.Walk: forward=5*Ramp(t,0,.22f)*(1-Ramp(t,1.88f,2.15f)); break;
                case Shot.Sprint: forward=12*Ramp(t,0,.33f)*(1-Ramp(t,1.13f,1.59f)); break;
                case Shot.Strafe: side=5*Mathf.Sin(Mathf.PI*t); break;
                case Shot.Benchmark:
                    forward=(5*Ramp(t,.55f,.86f)+7*Ramp(t,1.46f,1.85f))*(1-Ramp(t,1.92f,2.39f)); break;
                case Shot.Rapid:
                    forward=(10*Ramp(t,.13f,.38f)*(1-Ramp(t,.72f,.94f))+
                        8*Ramp(t,1.51f,1.74f)*(1-Ramp(t,2.45f,2.74f)));
                    // Strafe toward the centre aisle, clear of the standby pods.
                    side=4*Ramp(t,.79f,1)*(1-Ramp(t,1.28f,1.58f));
                    slide=t>=1.86f && t<2.31f;
                    drop=.78f*(Ramp(t,1.85f,2)-Ramp(t,2.31f,2.52f)); break;
                case Shot.SlideCast: case Shot.Slide:
                    forward=11*Ramp(t,0,.3f)*(1-Ramp(t,1.12f,1.8f));
                    slide=t>=.58f && t<1.48f;
                    drop=.78f*(Ramp(t,.58f,.76f)-Ramp(t,1.48f,1.7f)); break;
                case Shot.Jump: case Shot.SprintJump: case Shot.Fall: case Shot.Land:
                    float start=s==Shot.Jump || s==Shot.SprintJump?.46f:s==Shot.Fall?-.39f:-.61f;
                    float u=t-start;
                    air=u>=0 && u<1;
                    if(air){drop=-6*u*(1-u); vertical=6-12*u;}
                    forward=(s==Shot.SprintJump?9:3.8f)*Ramp(t,0,.25f)*(1-Ramp(t,1.4f,1.72f)); break;
            }
            if(Cast(s))
            {
                bool At(float time)=>index==Mathf.RoundToInt(time*request.fps);
                bool teleport=s==Shot.WarpDim || s==Shot.Teleport || s==Shot.Reacquire || s==Shot.Benchmark || s==Shot.Burst;
                float hold=s==Shot.WallCast?.72f:s==Shot.SlideCast?.88f:s==Shot.Alternate?.17f:s==Shot.Dual?1.46f:s==Shot.MidFlip?.24f:s==Shot.Tap?.065f:s==Shot.Signature?1.22f:s==Shot.RunningCast?.74f:.57f;
                if(s==Shot.Burst && At(1.68f) || At(launch-hold) || teleport && At(launch+.26f))
                    InputSystem.QueueStateEvent(pad,new GamepadState{rightTrigger=1});
                if(s==Shot.Burst && At(1.79f) || At(launch) || teleport && At(launch+.33f))
                    InputSystem.QueueStateEvent(pad,new GamepadState());
                flying|=tool.HasActiveTransfer;
                if(flying && !shifted && !tool.HasActiveTransfer && foley.Has(LabFoley.Cue.Shift))
                {
                    shifted=true;
                    position=body.position;
                    baseHeight=position.y;
                    arrival=t;
                }
                if(shifted)
                {
                    // The original teleport supplies the destination. Let the staged
                    // runner drop back to the deck instead of hovering there.
                    float elapsed=t-arrival;
                    drop=Mathf.Min(baseHeight-1,4.905f*elapsed*elapsed);
                    air=baseHeight-drop>1.001f;
                    vertical=air?-9.81f*elapsed:0;
                }
                returned|=shifted && tool.Available && !tool.VisibleBlade;
            }
        }
        position+=new Vector3(side,0,forward)*(FocusShot(s)?Time.timeScale:1f)/request.fps;
        position.y=baseHeight-drop;
        body.position=position;
        body.transform.position=position;
        body.linearVelocity=new Vector3(side,vertical,forward);
        if(!WallShot(s)) body.useGravity=true;
        Flag("isGrounded",!air);
        Flag("isSprinting",forward>5);
        Flag("isCrouching",slide || s==Shot.Crouch && drop>.1f);
        Flag("isSliding",slide);
        foley.Stride(!air,forward>5,slide,slide,Mathf.Abs(side)+forward>.1f);
        if(index==0 || s==Shot.Clip)
        {
            foreach(var a in arms)
            {
                a.speed=s==Shot.Clip?0:1;
                a.Play("FP_Idle",0,s==Shot.Clip?Mathf.Clamp01(t/Mathf.Max(.01f,clip.length)):0);
                a.Update(0);
            }
        }
    }

    static void FlagThrow(bool held)=>typeof(TransferThrowable).GetProperty("isPreparingThrow").SetValue(tool,held);

    // Inspect the draw state submitted to the shader rather than relying
    // on inventory counters alone. In-flight Transfer is still in inventory.
    static void CheckMeters()
    {
        void CheckSeat(Transform wrist,Transform insert)
        {
            var axis=(wrist.position-wrist.parent.position).normalized;
            var center=wrist.position-axis*.019f;
            if(insert.parent!=wrist.parent || Vector3.Distance(insert.position,center)>.0002f ||
                Vector3.Dot(insert.up,axis)<.9999f)
                throw new Exception($"Misaligned {insert.name} at frame {index}");
        }
        CheckSeat(left,purpleMeter.transform);
        CheckSeat(right,blueMeter.transform);
        void Check(Renderer part,int cap,int count)
        {
            if(part.enabled!=(cap>0)) throw new Exception($"Visibility mismatch {part.name} at {index}");
            if(cap<=0) return;
            part.GetPropertyBlock(meterProps);
            var cells=meterProps.GetVector("_Cells");
            if(cells.w!=cap || cells.x!=(count>0?1:0) || cells.y!=(count>1?1:0) || cells.z!=(count>2?1:0))
                throw new Exception($"Charge mismatch {part.name} at {index}, {cells} expected {count} of {cap}");
        }
        var data=trial.loadout;
        int free=data.maxPsylinkAmount-body.GetComponent<PsylinkThrowable>().activePsylinks.Count;
        int arc=tool.transferAmount-(tool.HasActiveTransfer?1:0);
        Check(blueMeter,data.maxTransferAmount,arc);
        Check(purpleMeter,data.maxPsylinkAmount,free);
        for(int i=0;i<3;i++) Check(thermal[i],i<data.maxIgnitionAmount?1:0,i<burner.ignitionAmount?1:0);
        if(request.shot==Shot.Recharge)
        {
            spentPair|=arc==2 && burner.ignitionAmount==2;
            if(index>=request.fps*7.9f && (!spentPair || arc!=3 || burner.ignitionAmount!=3))
                throw new Exception("Expected both weapons to spend and recharge");
        }
    }

    // Check actual luminous strip starts at each glove tip, independently
    // of the disc's decorative rings and the small glow sprites.
    static void CheckFilaments()
    {
        float t=(float)index/request.fps;
        if(t<1.5f) return;
        var mesh=ribbons.sharedMesh;
        mesh.GetVertices(surfacePoints);
        mesh.GetUVs(0,ribbonUV);
        mesh.GetColors(ribbonColors);
        int count=0;
        foreach(var tip in tips)
        {
            var origin=tip.position+tip.up*.023f;
            origin+=.011f*(view.transform.position-origin).normalized;
            var p=ribbons.transform.InverseTransformPoint(origin);
            for(int i=0;i<surfacePoints.Count;i+=2)
            {
                if(ribbonUV[i].z!=0 || ribbonColors[i].a<=0) continue;
                if(((surfacePoints[i]+surfacePoints[i+1])*.5f-p).sqrMagnitude>1e-8f) continue;
                count++;
                break;
            }
        }
        bool launch=request.shot==Shot.LinkHold;
        bool held=t<=(launch?5.21f:3.45f);
        bool clear=t>=(launch?5.55f:3.98f);
        if((held && count!=5) || (clear && count!=0) || (count!=0 && count!=5))
            throw new Exception($"Found {count} fingertip links at frame {index} of {request.shot}");
    }

    static void Advance()
    {
        if(mix!=null)
        {
            int count=AudioRenderer.GetSampleCountForCaptureFrame()*2;
            if(count>0)
            {
                using var buffer=new NativeArray<float>(count,Allocator.Temp);
                if(!AudioRenderer.Render(buffer)) throw new Exception("Review mixer failed");
                if(index>=0) foreach(float sample in buffer) mix.Write(sample);
            }
        }
        if(index>=0)
        {
            if(MeterShot(request.shot) || SocketShot(request.shot)) CheckMeters();
            if(FocusShot(request.shot))
            {
                if(index>=2*request.fps && index<3*request.fps-1 &&
                   (!movement.isInSlowMotion || Time.timeScale>=.99f))
                    throw new Exception("Slow motion did not engage");
                if(index==4*request.fps && (movement.isInSlowMotion || !Mathf.Approximately(Time.timeScale,1f)))
                    throw new Exception("Slow motion did not recover");
            }
            if(SocketShot(request.shot))
            {
                if(request.shot==Shot.LinkHold || request.shot==Shot.LinkStow) CheckFilaments();
                bool shown=projection.gameObject.activeSelf;
                if(index==0 && shown) throw new Exception("Disc visible before acquisition");
                if(hatchFrame<0 && Quaternion.Angle(hatch.localRotation,Quaternion.identity)>80) hatchFrame=index;
                if(popFrame<0 && shown && projection.localScale.x>.38f) popFrame=index;
                if(body.GetComponent<PsylinkThrowable>().UsedLeftHandThisFrame)
                {
                    if(shown || linkFrame>=0) throw new Exception("Duplicate Psylink visual or cast");
                    linkFrame=index;
                }
            }
            if(BurnShot(request.shot) && fireReleased)
            {
                if(contactFrame<0)
                {
                    activeBurn=Object.FindAnyObjectByType<IgnitionBurn>();
                    if(activeBurn && activeBurn.HasBurnAudio) contactFrame=index;
                }
                if(clearFrame<0 && !obstacle) clearFrame=index;
            }
            hadKnife|=tool.VisibleBlade;
            var v=view.transform;
            var heat=burner.GripModel;
            var hot=v.InverseTransformDirection(heat.right);
            var palm=v.InverseTransformDirection(left.forward);
            var hotTip=view.WorldToViewportPoint(heat.TransformPoint(.01218f,.2566f,0));
            hands.WriteLine(FormattableString.Invariant($"{index},{tool.Motion.RightState},{tool.Motion.LeftState},{tool.VisibleBlade},{burner.BladeReady},{Vector3.Dot(v.up,fingerL.up)},{Vector3.Dot(v.up,heat.up)},{Vector3.Dot(v.forward,fingerL.up)},{Vector3.Dot(v.forward,fingerR.up)},{burner.ignitionAmount},{tool.transferAmount},{hot.x},{hot.z},{palm.x},{palm.z},{heat.GetComponent<AbilityFX>().Formed},{hotTip.x},{hotTip.y}"));
            if(tool.Motion.LeftState==FirstPersonMotion.State.Ready &&
                (!burner.BladeReady || Vector3.Dot(v.up,fingerL.up)<.995f || Vector3.Dot(v.up,heat.up)<.999f))
                throw new Exception("Finger or blade off vertical");
            if(tool.Motion.LeftState==FirstPersonMotion.State.Ready)
            {
                var point=hotTip;
                if(point.z<=0 || point.x<=0 || point.x>=1 || point.y>=1 || point.y<=0)
                    throw new Exception("Ignition point outside view at frame "+index+" "+point);
            }
            if(tool.VisibleBlade && (!tool.isPreparingThrow || tool.HasActiveTransfer) ||
               heat.gameObject.activeInHierarchy && !burner.Charging) throw new Exception("Uncommanded blade at "+index);
            Vector3 p=v.InverseTransformPoint(right.position);
            Quaternion q=Quaternion.Inverse(v.rotation)*right.rotation;
            float Bend(Transform h)=>Vector3.Angle(h.position-h.parent.position,h.up);
            Vector3 blade=grip?v.InverseTransformPoint(grip.position):Vector3.zero;
            Vector3 axis=grip?v.InverseTransformDirection(grip.up):Vector3.zero;
            float time=(float)index/request.fps;
            // Compare the two fingertip pads in blade space with the actual grind.
            Vector3 Pad(string digit)
            {
                var joint=right.Find("mixamorig8:RightHand"+digit+"1/mixamorig8:RightHand"+digit+"2/mixamorig8:RightHand"+digit+"3");
                if(!grip || !joint) return Vector3.zero;
                return grip.InverseTransformPoint(joint.position+joint.up*.022f);
            }
            var finger=Pad("Index");
            var thumb=Pad("Thumb");
            float tip=grip?v.InverseTransformPoint(grip.TransformPoint(0,.21908f,0)).z:0;
            float baseZ=grip?v.InverseTransformPoint(grip.TransformPoint(0,-.1605f,0)).z:0;
            if(tool.Motion.RightState==FirstPersonMotion.State.Ready && (p.z>=-.06f || tip>=0 || baseZ>=0))
                throw new Exception("Transfer did not clear the camera during the hold at "+index);
            if(request.shot==Shot.Slide && time>=.96f && time<=1.36f &&
               (p.x<.04f || p.x>.16f || p.y<-.18f || p.y>-.075f || v.InverseTransformPoint(left.position).y>-.36f))
                throw new Exception("Slide guard or left hand out of position at "+index);
            var lp=v.InverseTransformPoint(left.position);
            var contact=run.ContactSide<0?left:right;
            var lead=run.ContactSide<0?fingerL:fingerR;
            float Gap(Vector3 point)=>run.ContactSide==0?0:Vector3.Dot(point-run.ContactPoint,run.wallNormal);
            float alignment=run.ContactSide==0?0:Vector3.Dot(contact.forward,-run.wallNormal);
            float clearance=SurfaceClearance(contact,out float padGap);
            trace.WriteLine(FormattableString.Invariant($"{index},{time:F6},{position.x},{position.y},{position.z},{view.fieldOfView},{Bend(left)},{Bend(right)},{p.x},{p.y},{p.z},{q.x},{q.y},{q.z},{q.w},{tool.VisibleBlade},{tool.HasActiveTransfer},{shifted},{blade.x},{blade.y},{blade.z},{axis.x},{axis.y},{axis.z},{tip},{baseZ},{finger.x},{finger.y},{finger.z},{thumb.x},{thumb.y},{thumb.z},{lp.x},{lp.y},{lp.z},{run.ContactSide},{alignment},{Gap(contact.position)},{Gap(lead.position+lead.up*.022f)},{run.tilt},{clearance},{padGap},{tool.Warping},{tool.WarpDistortion}"));
            var path=Path.Combine(request.folder,$"f{index:D4}_{Mathf.RoundToInt(time*1000):D6}ms.png");
            if(Application.isBatchMode)
            {
                RenderTexture old=RenderTexture.active;
                try
                {
                    view.Render();
                    RenderTexture.active=rt;
                    image.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0,false);
                    File.WriteAllBytes(path,image.EncodeToPNG());
                }
                finally { RenderTexture.active=old; }
            }
            else
            {
                var frame=ScreenCapture.CaptureScreenshotAsTexture();
                if(!frame) throw new Exception("Game view did not render.");
                try { File.WriteAllBytes(path,frame.EncodeToPNG()); }
                finally { Object.Destroy(frame); }
            }
        }
        if(++index>=Mathf.CeilToInt(request.seconds*request.fps))
        {
            if(request.shot==Shot.Signature || request.shot==Shot.Dual)
            {
                var sound=TransferAudio.Current;
                if(sound.Rolls-rolls!=1 || sound.Catches-catches!=1)
                    throw new Exception("Expected one flip and catch for a sustained hold");
            }
            if(request.shot==Shot.Cancel && (tool.VisibleBlade || tool.HasActiveTransfer || tool.transferAmount!=2))
                throw new Exception("Cancel consumed or displayed a weapon");
            if(SocketShot(request.shot))
            {
                var s=request.shot;
                File.WriteAllText(Path.Combine(request.folder,"socket.txt"),
                    $"open {hatchFrame} pop {popFrame} launch {linkFrame} fps {request.fps}");
                if(linkFrame!=(LinkCast(s)?LinkFrame(s):-1) || projection.gameObject.activeSelf ||
                    Quaternion.Angle(hatch.localRotation,Quaternion.identity)>.1f)
                    throw new Exception("Psylink did not launch immediately or clean up");
                if((s==Shot.LinkLoad || s==Shot.Link) && (hatchFrame<0 || popFrame<=hatchFrame))
                    throw new Exception("Missing Psylink compartment opening or disc ejection");
                if(!LinkCast(s) && body.GetComponent<PsylinkThrowable>().activePsylinks.Count!=0)
                    throw new Exception("Presentation spent a Psylink");
            }
            if(LinkCast(request.shot) && (body.GetComponent<PsylinkThrowable>().activePsylinks.Count!=1 ||
                Mathf.Abs(GameObject.FindWithTag("PsylinkInteractable").transform.position.x)>.15f || burner.ignitionAmount!=1))
                throw new Exception("Expected one link, a centred shuttle and no Ignition spend");
            if(BurnShot(request.shot))
            {
                File.WriteAllText(Path.Combine(request.folder,"burn.txt"),$"impact {contactFrame} clear {clearFrame} fps {request.fps}");
                if(obstacle || !fireReleased || contactFrame<0 || Mathf.Abs(clearFrame-contactFrame-2*request.fps)>2 ||
                   TransferAudio.Current.FireCasts!=castCount+1 || TransferAudio.Current.FlameActive)
                    throw new Exception("Expected one audible cast, two seconds of burn and no held flame");
            }
            if(request.shot==Shot.WarpDim && (!shifted || !returned))
                throw new Exception("Dim teleport did not complete");
            if(shifted && (tool.Warping || Mathf.Abs(tool.WarpDistortion)>.001f))
                throw new Exception("Warp did not restore the Relay 07 lens");
            if(!grip || Cast(request.shot) && !hadKnife) throw new Exception("Check weapon mount.");
            if(Cast(request.shot) && (!flying || (request.shot==Shot.Benchmark || request.shot==Shot.Teleport || request.shot==Shot.Reacquire) && (!shifted || !returned)))
                throw new Exception($"Review failed: launch {flying}, transfer {shifted}, regrip {returned}");
            Finish(null);
        }
        else Stage();
    }

    static void Clean()
    {
        if(!recording) return;
        recording=false;
        if(mix!=null){AudioRenderer.Stop();mix.Dispose();mix=null;}
        hands?.Dispose();hands=null;
        trace?.Dispose();
        trace=null;
        if(wallMesh) Object.Destroy(wallMesh);
        wallMesh=null;
        wallSkin=null;
        if(pad!=null && pad.added) InputSystem.RemoveDevice(pad);
        pad=null;
        if(rt && view) {view.targetTexture=null; view.enabled=true;}
        if(rt) {rt.Release(); Object.Destroy(rt);}
        if(image) Object.Destroy(image);
        Time.captureFramerate=previousRate;
    }

    static void Finish(Exception e)
    {
        closing=true;
        Clean();
        string status=e!=null?e.ToString():(Application.isBatchMode?"Camera only":"Game view")+
            $" | {index} frames | flight {flying} | transfer {shifted} | reacquired {returned}";
        if(request!=null) File.WriteAllText(Path.Combine(request.folder,e==null?"done.txt":"failed.txt"),status);
        if(e!=null) Debug.LogException(e);
        else Debug.Log("Transfer review "+status);
        EditorApplication.ExitPlaymode();
    }
}
