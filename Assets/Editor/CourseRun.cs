using System;
using System.IO;
using UnityEditor;
using Unity.Collections;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using Object=UnityEngine.Object;

// A continuous run with real input actions and physics. Only the initial
// placement and the two legacy movement axes are supplied directly.
[InitializeOnLoad]
public static class CourseRun
{
    const string KeyName="Transfer.Capture.Course";
    static Action apply;
    static Camera lens;
    static Rigidbody body;
    static PlayerMovement move;
    static WallRun wall;
    static RenderTexture rt;
    static Texture2D tex;
    static Gamepad pad;
    static int frame,shot;
    static bool jump,slide,left,right,slid,touchedLeft,touchedRight,failed;
    static string folder;
    static BinaryWriter mix;
    static CourseRun()
    {
        if(!Application.isBatchMode || !SessionState.GetBool(KeyName,false)) return;
        ShaderUtil.allowAsyncCompilation=false;
        Application.logMessageReceived+=(m,s,t)=>{if(t==LogType.Error || t==LogType.Exception || t==LogType.Assert) failed=true;};
        EditorApplication.update+=Tick;
    }
    public static void BakeAndRun()
    {
        RelayBuilder.BakeInduction();
        Run();
    }
    public static void Run()
    {
        if(!Application.isBatchMode)throw new InvalidOperationException("Batch only");
        EditorSceneManager.OpenScene("Assets/Scenes/Owen/IntroSequence.unity");
        SessionState.SetBool(KeyName,true);
        EditorApplication.delayCall+=EditorApplication.EnterPlaymode;
    }
    static Vector2 Axes()
    {
        float z=body.position.z;
        float x=z<20?0:z<35?-1.6f:z<InductionRoute.Crossing?-3.47f:z<89?2.32f:0;
        float correction=(x-body.position.x)*1.16f-body.linearVelocity.x*.14f;
        return new Vector2(wall.ContactSide!=0?0:Mathf.Clamp(correction,-1,1),1);
    }
    static void Tick()
    {
        if(!EditorApplication.isPlaying || Time.timeSinceLevelLoad<1 || Time.frameCount==frame)return;
        frame=Time.frameCount;
        try
        {
            if(!body)
            {
                move=Object.FindAnyObjectByType<PlayerMovement>();
                body=move.GetComponent<Rigidbody>();
                wall=body.GetComponent<WallRun>();
                lens=body.GetComponent<TransferThrowable>().cam.GetComponent<Camera>();
                pad=InputSystem.AddDevice<Gamepad>();
                body.position=new Vector3(.3f,1.02f,7.65f);
                Time.captureFramerate=30;
                PlayerMovement.ReviewAxes=Axes;
                rt=RenderTexture.GetTemporary(1280,720,24);
                tex=new Texture2D(1280,720,TextureFormat.RGB24,false);
                lens.enabled=false;
                lens.targetTexture=rt;
                // Batch cameras don't draw Screen Space Overlay canvases.
                // Apply the render-time head pose before laying out the HUD.
                var follow=lens.GetComponentInParent<MoveCamera>();
                apply=()=>typeof(MoveCamera).GetMethod("BeginView",System.Reflection.BindingFlags.Instance|
                    System.Reflection.BindingFlags.NonPublic).Invoke(follow,new object[]{default(UnityEngine.Rendering.ScriptableRenderContext),lens});
                foreach(var c in Object.FindObjectsByType<Canvas>())
                    if(c.isRootCanvas && c.renderMode==RenderMode.ScreenSpaceOverlay)
                    { c.renderMode=RenderMode.ScreenSpaceCamera;c.worldCamera=lens;c.planeDistance=.18f; }
                Object.FindAnyObjectByType<Timer>().StartTimer();
                folder="Logs/Course-"+DateTime.Now.ToString("yyyyMMddHHmmss");
                Directory.CreateDirectory(folder);
                if(AudioSettings.speakerMode==AudioSpeakerMode.Stereo && AudioRenderer.Start())
                {
                    mix=new BinaryWriter(File.Create(folder+"/mix.f32"));
                    File.WriteAllText(folder+"/audio.rate",AudioSettings.outputSampleRate.ToString());
                }
                Debug.Log("COURSE "+folder);
                return;
            }
            float z=body.position.z;
            bool leap=false,duck=false;
            if(z>18 && !jump) jump=leap=true;
            if(z>32.15f && !slide) slide=duck=true;
            if(z>45.4f && !left) left=leap=true;
            if(z>66.3f && !right) right=leap=true;
            if(z>85.15f && z<85.65f) duck=true;
            var keys=new GamepadState().WithButton(GamepadButton.LeftStick);
            if(leap) keys=keys.WithButton(GamepadButton.South);
            if(duck) keys=keys.WithButton(GamepadButton.East);
            InputSystem.QueueStateEvent(pad,keys);
            slid|=move.isSliding;
            touchedLeft|=wall.ContactSide==-1;
            touchedRight|=wall.ContactSide==1;
            if(shot%10==0 || leap || duck) Debug.Log($"STEP {shot} {body.position} {body.linearVelocity} ground {move.isGrounded} sprint {move.isSprinting} slide {move.isSliding} wall {wall.ContactSide}");
            if(mix!=null)
            {
                int count=AudioRenderer.GetSampleCountForCaptureFrame()*2;
                if(count>0)
                {
                    using var buffer=new NativeArray<float>(count,Allocator.Temp);
                    if(!AudioRenderer.Render(buffer)) throw new Exception("Review mixer failed");
                    foreach(float sample in buffer) mix.Write(sample);
                }
            }
            apply();
            Canvas.ForceUpdateCanvases();
            var previous=RenderTexture.active;
            lens.Render();
            RenderTexture.active=rt;
            tex.ReadPixels(new Rect(0,0,1280,720),0,0);
            RenderTexture.active=previous;
            File.WriteAllBytes($"{folder}/f{shot:D4}.png",tex.EncodeToPNG());
            shot++;
            if(z>94 || shot>450 || body.position.y< -1)
            {
                if(!slid || !touchedLeft || !touchedRight || z<94) throw new Exception("Course failed at "+body.position);
                Debug.Log("PASS continuous course "+shot);
                Exit();
            }
        }
        catch(Exception e){Debug.LogException(e);failed=true;Exit();}
    }
    static void Exit()
    {
        SessionState.EraseBool(KeyName);
        PlayerMovement.ReviewAxes=null;
        EditorApplication.update-=Tick;
        if(pad!=null) InputSystem.RemoveDevice(pad);
        if(mix!=null){AudioRenderer.Stop();mix.Dispose();}
        if(lens) lens.targetTexture=null;
        if(rt) RenderTexture.ReleaseTemporary(rt);
        if(tex) Object.Destroy(tex);
        Time.captureFramerate=0;
        EditorApplication.Exit(failed?1:0);
    }
}
