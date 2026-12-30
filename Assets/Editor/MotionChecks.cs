using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.Media;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using Object=UnityEngine.Object;

// Batch-only review reel. Stage the movement inputs on straight segments
// of Relay 07. Throws use the real gameplay launch and collision code.
[InitializeOnLoad]
public static class MotionChecks
{
    const string Key="Transfer.Motion";
    const int Width=1280,Height=720;
    static bool transferOnly,strideOnly;
    static int Fps=>transferOnly || strideOnly?60:30;
    static float walked,walkPeak,runPeak;
    static Vector3 renderedEye;
    static Quaternion renderedAim;
    static float rollPeak;
    static Gamepad pad;
    static float peakBend;
    static Camera view;
    static TransferThrowable tool;
    static IgnitionThrowable fire;
    static PlayerMovement runner;
    static LabFoley foley;
    static WallRun wall;
    static Rigidbody body;
    static int count,last;
    static MediaEncoder movie;
    static RenderTexture target;
    static Texture2D frame;
    static Transform[] wrists;
    static readonly Quaternion[] previous=new Quaternion[2];
    static float peakTurn;
    static bool failed;

    static MotionChecks()
    {
        if(!Application.isBatchMode || !SessionState.GetBool(Key,false)) return;
        transferOnly=SessionState.GetBool(Key+".Transfer",false);
        strideOnly=SessionState.GetBool(Key+".Stride",false);
        ShaderUtil.allowAsyncCompilation=false;
        EditorApplication.update+=Tick;
        Application.logMessageReceived+=(msg,trace,kind)=>
        {
            if(kind==LogType.Error || kind==LogType.Exception || kind==LogType.Assert) failed=true;
        };
    }

    public static void Transfer()
    {
        SessionState.SetBool(Key+".Transfer",true);
        Run();
    }

    public static void Stride()
    {
        SessionState.SetBool(Key+".Stride",true);
        Run();
    }

    public static void Run()
    {
        EditorSceneManager.OpenScene("Assets/Lab/Relay07.unity");
        SessionState.SetBool(Key,true);
        EditorApplication.delayCall+=EditorApplication.EnterPlaymode;
    }

    static void Begin()
    {
        var trial=Object.FindAnyObjectByType<RelayTrial>();
        body=trial.runner;
        tool=trial.transfer;
        if(!tool.Motion) throw new Exception("First person rig missing");
        view=tool.cam.GetComponent<Camera>();
        fire=body.GetComponent<IgnitionThrowable>();
        runner=body.GetComponent<PlayerMovement>();
        foley=body.GetComponent<LabFoley>();
        wall=body.GetComponent<WallRun>();
        runner.enabled=wall.enabled=false;
        Object.FindAnyObjectByType<PlayerLook>().enabled=false;
        body.detectCollisions=false;
        body.linearDamping=0;
        body.interpolation=RigidbodyInterpolation.None;
        foreach(var station in Object.FindObjectsByType<LabStation>()) station.gameObject.SetActive(false);
        if(transferOnly) pad=InputSystem.AddDevice<Gamepad>();
        trial.loadout.maxTransferAmount=tool.transferAmount=transferOnly?2:1;
        trial.loadout.maxIgnitionAmount=fire.ignitionAmount=1;
        tool.SpawnHandKnife();
        fire.SpawnHandKnife();
        wrists=view.transform.parent.GetComponentsInChildren<Transform>()
            .Where(t=>t.name.EndsWith(":LeftHand") || t.name.EndsWith(":RightHand")).ToArray();
        if(wrists.Length!=2) throw new Exception("Expected two wrists");
        Time.captureFramerate=Fps;
        var video=new VideoTrackAttributes {frameRate=new MediaRational(Fps),width=Width,height=Height,
            includeAlpha=false,bitRateMode=VideoBitrateMode.High};
        var path=strideOnly?"Logs/HeadBob.mp4":transferOnly?"Logs/TransferCast.mp4":"Logs/ArmMotion.mp4";
        movie=new MediaEncoder(Path.GetFullPath(path),video);
        RenderPipelineManager.beginCameraRendering+=SampleEye;
        target=new RenderTexture(Width,Height,24);
        view.targetTexture=target;
        view.enabled=false;
        frame=new Texture2D(Width,Height,TextureFormat.RGBA32,false);
        count=-34;
    }

    static void Flag(object obj,string name,object value)
        => obj.GetType().GetProperty(name).SetValue(obj,value);
    static float Ease(int f,int start,int end)
        => Mathf.SmoothStep(0,1,Mathf.InverseLerp(start,end,f));

    static void Stage(int f)
    {
        float x=0,y=1.65f,z=-3,roll=0,speed=0;
        bool sliding=false;
        int bank=0;
        if(strideOnly)
        {
            speed=(5*Ease(f,12,32)+7*Ease(f,100,124))*(1-Ease(f,151,177));
            walked+=speed/Fps;
            x=-1.7f;
            z=walked-3.75f;
        }
        else if(transferOnly)
        {
            z=83;
            if(f==62 || f==188) InputSystem.QueueStateEvent(pad,new GamepadState{rightTrigger=1});
            if(f==119 || f==193) InputSystem.QueueStateEvent(pad,new GamepadState());
            if((f==82 || f==192) && !tool.isPreparingThrow) throw new Exception("Missing windup "+f);
            if((f==126 || f==201) && !tool.HasActiveTransfer) throw new Exception("Missing cast "+f);
        }
        else if(f<66)
        {
            speed=10*Ease(f,6,21);
            z+=Mathf.Max(0,f-13)*speed/Fps;
        }
        else if(f<122)
        {
            speed=11;
            z=34.7f+(f-66)*speed/Fps;
            sliding=f>=84 && f<102;
            y-=.87f*(Ease(f,83,91)-Ease(f,102,114));
        }
        else if(f<236)
        {
            bool right=f>=175;
            int local=f-(right?175:122);
            int side=right?1:-1;
            speed=9.3f;
            z=(right?31:14)+local*speed/Fps;
            float lean=Ease(local,2,11)-Ease(local,right?45:39,right?56:50);
            bank=local>3 && local<(right?46:40)?side:0;
            x=side*(10.53f+.83f*lean);
            y+=.96f*lean;
            roll=side*10*lean;
        }
        else if(f<301)
        {
            z=83;
            if(f==248) typeof(IgnitionThrowable).GetField("isPreparingThrow",
                BindingFlags.Instance|BindingFlags.NonPublic).SetValue(fire,true);
            if(f==269)
            {
                typeof(IgnitionThrowable).GetField("isPreparingThrow",
                    BindingFlags.Instance|BindingFlags.NonPublic).SetValue(fire,false);
                fire.SendMessage("PerformThrow");
                if(fire.ignitionAmount!=0) throw new Exception("Ignition failed to release");
            }
        }
        else
        {
            z=2;
            if(f==312) Flag(tool,"isPreparingThrow",true);
            if(f==335)
            {
                Flag(tool,"isPreparingThrow",false);
                tool.SendMessage("LaunchTransfer");
                if(!tool.HasActiveTransfer) throw new Exception("Transfer failed to release");
            }
        }
        body.position=new Vector3(x,y-.65f,z);
        body.useGravity=bank==0;
        body.linearVelocity=new Vector3(0,0,speed);
        Flag(wall,"wallNormal",Vector3.left*bank);
        Flag(runner,"isGrounded",bank==0);
        Flag(runner,"isSprinting",speed>5);
        Flag(runner,"isCrouching",sliding);
        Flag(runner,"isSliding",sliding);
        foley.Stride(bank==0,speed>5,sliding,sliding,speed>0);
        // WallRun normally blends the lens along with the arm animators.
        view.fieldOfView=Mathf.Lerp(view.fieldOfView,bank==0?90:105,10*Time.deltaTime);
        view.transform.parent.SetPositionAndRotation(new Vector3(x,y-.25f,z),Quaternion.Euler(0,0,roll));
    }

    static void SampleEye(ScriptableRenderContext context,Camera camera)
    {
        if(camera!=view) return;
        renderedEye=view.transform.position;
        renderedAim=view.transform.rotation;
    }

    static void RenderFrame()
    {
        Vector3 eye=view.transform.position;
        Quaternion aim=view.transform.rotation;
        renderedEye=eye;
        renderedAim=aim;
        view.Render();
        Vector3 delta=renderedEye-eye;
        if(view.transform.position!=eye || view.transform.rotation!=aim)
            throw new Exception("Camera pose changed outside rendering");
        if(delta.magnitude>.021f) throw new Exception("Excessive camera movement "+delta);
        if(!strideOnly) return;
        var turn=Quaternion.Inverse(aim)*renderedAim;
        if((turn*Vector3.forward-Vector3.forward).sqrMagnitude>1e-9f)
            throw new Exception("Head bob changed aim");
        float roll=Mathf.Abs(Mathf.DeltaAngle(0,turn.eulerAngles.z));
        if(roll>.47f || ((count<100 || count>=200) && roll>.001f))
            throw new Exception("Unexpected head roll "+roll+" frame "+count);
        rollPeak=Mathf.Max(rollPeak,roll);
        if(count>=40 && count<100) walkPeak=Mathf.Max(walkPeak,Mathf.Abs(delta.y));
        if(count>=125 && count<151) runPeak=Mathf.Max(runPeak,Mathf.Abs(delta.y));
        if((count<12 || count>=200) && delta.magnitude>.0001f)
            throw new Exception("Camera motion while stationary "+delta);
        if(count==201)
        {
            if(rollPeak<.25f) throw new Exception("Missing sprint roll");
            Debug.Log($"Peak sprint roll {rollPeak:F3} degrees");
            Debug.Log($"Head bob peaks in mm: walk {walkPeak*1000:F2}, sprint {runPeak*1000:F2}");
            if(walkPeak<.006f || walkPeak>.011f || runPeak<walkPeak*1.25f)
                throw new Exception("Expected a subtle dip with each step and stronger sprint motion");
        }
    }

    static void Tick()
    {
        if(!EditorApplication.isPlaying || last==Time.frameCount || Time.timeSinceLevelLoad<1) return;
        last=Time.frameCount;
        try
        {
            if(!view) Begin();
            if(count>=0)
            {
                for(int i=0;i<wrists.Length;i++)
                {
                    var wrist=wrists[i];
                    Quaternion facing=Quaternion.Inverse(view.transform.rotation)*wrist.rotation;
                    if(transferOnly && count<60)
                    {
                        float bend=Vector3.Angle(wrist.position-wrist.parent.position,wrist.up);
                        peakBend=Mathf.Max(peakBend,bend);
                        if(bend>13) throw new Exception("Standing wrist flexion "+bend);
                    }
                    if(count>0 && (transferOnly || count<236))
                    {
                        float angle=Quaternion.Angle(previous[i],facing);
                        peakTurn=Mathf.Max(peakTurn,angle);
                        if(angle>(transferOnly?22:34)) throw new Exception("Wrist snap at "+count+" "+angle);
                    }
                    previous[i]=facing;
                    var p=view.transform.InverseTransformPoint(wrist.position);
                    bool drawing=wrist.name.EndsWith(":RightHand") &&
                        (tool.isPreparingThrow || tool.Motion && tool.Motion.Regripping(true));
                    if(transferOnly && count==117 && wrist.name.EndsWith(":RightHand") && (tool.Motion.RightState!=FirstPersonMotion.State.Ready || !tool.VisibleBlade || p.z>=0))
                        throw new Exception("Held cast did not settle behind the camera");
                    if(!float.IsFinite(p.z) || p.z<(drawing?-.17f:.10f) || p.z>.5f)
                        throw new Exception("Wrist out of range at "+count+" "+wrist.name+" "+p);
                }
                RenderFrame();
                var old=RenderTexture.active;
                RenderTexture.active=target;
                frame.ReadPixels(new Rect(0,0,Width,Height),0,0,false);
                frame.Apply(false);
                RenderTexture.active=old;
                if(!movie.AddFrame(frame)) throw new Exception("Video frame "+count);
                if(transferOnly && (count%5==0 || count>=118 && count<=135 || count>=189 && count<=205))
                    File.WriteAllBytes("Logs/Arms"+(600+count)+".png",frame.EncodeToPNG());
                else if(!transferOnly && (count%6==0 || (count>=268 && count<277) || (count>=334 && count<343)))
                    File.WriteAllBytes("Logs/Arms"+count+".png",frame.EncodeToPNG());
                if(count%30==0) Debug.Log("Motion frame "+count+" lens "+view.fieldOfView);
            }
            if(++count>=(strideOnly?216:transferOnly?272:363)) {Finish(failed?1:0);return;}
            Stage(count);
        }
        catch(Exception e){Debug.LogException(e);Finish(1);}
    }

    static void Finish(int result)
    {
        EditorApplication.update-=Tick;
        SessionState.EraseBool(Key);
        SessionState.EraseBool(Key+".Transfer");
        SessionState.EraseBool(Key+".Stride");
        RenderPipelineManager.beginCameraRendering-=SampleEye;
        if(pad!=null) InputSystem.RemoveDevice(pad);
        if(transferOnly) Debug.Log("Peak standing wrist flexion "+peakBend);
        movie?.Dispose();
        if(target) target.Release();
        Debug.Log("Peak wrist angle change per frame "+peakTurn);
        Debug.Log(result==0?"Motion checks passed":"Motion checks failed");
        EditorApplication.Exit(result);
    }
}
