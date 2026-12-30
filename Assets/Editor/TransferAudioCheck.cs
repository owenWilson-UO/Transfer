using System;
using System.IO;
using System.Linq;
using Unity.Collections;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

// Drive the actual menu buttons and the right trigger in the isolated Relay inventory.
[InitializeOnLoad]
public static class TransferAudioCheck
{
    const string Key="Transfer.AudioCheck";
    const string Dir="Logs/AudioCheck/";
    static int step,lastFrame;
    static double since;
    static Gamepad pad;
    static BinaryWriter capture;
    static float peak;
    static bool recording;
    static int frame;
    static Texture2D video;
    static TransferAudioCheck()
    {
        if(SessionState.GetBool(Key,false)) EditorApplication.update+=Tick;
        EditorApplication.playModeStateChanged+=state=>{
            if(state==PlayModeStateChange.EnteredEditMode && SessionState.GetBool(Key,false)){
                string prior=SessionState.GetString(Key+"Scene","");
                EditorSceneManager.playModeStartScene=AssetDatabase.LoadAssetAtPath<SceneAsset>(prior);
                SessionState.EraseBool(Key);
                EditorApplication.update-=Tick;
            }
        };
    }
    public static string RunVideo()
    {
        if(!Application.isBatchMode) throw new InvalidOperationException("Use the dedicated batch editor.");
        SessionState.SetBool(Key+"Video",true);
        return Run();
    }
    public static string Run()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Stop Play first");
        Directory.CreateDirectory(Dir);
        File.WriteAllText(Dir+"result.txt","Running\n");
        SessionState.SetString(Key+"Scene",AssetDatabase.GetAssetPath(EditorSceneManager.playModeStartScene));
        SessionState.SetBool(Key,true);
        EditorSceneManager.playModeStartScene=AssetDatabase.LoadAssetAtPath<SceneAsset>("Assets/Scenes/Owen/MainMenu.unity");
        EditorApplication.update-=Tick;
        EditorApplication.update+=Tick;
        step=lastFrame=0;
        peak=0;
        since=0;
        EditorApplication.EnterPlaymode();
        return Dir;
    }
    static void Check(bool good,string test)
    {
        if(!good) throw new Exception(test);
        File.AppendAllText(Dir+"result.txt","PASS "+test+"\n");
    }
    static System.Collections.IEnumerator CaptureFrames()
    {
        while(recording)
        {
            yield return null;
            try { Record(); }
            catch(Exception e){ Finish("FAIL capture "+e); yield break; }
        }
    }
    static void Record()
    {
        if(!recording) return;
        int n=AudioRenderer.GetSampleCountForCaptureFrame()*2;
        if(Time.frameCount%30==0) File.AppendAllText(Dir+"frames.txt",$"{Time.frameCount} {Time.time} {Time.unscaledTime} {Time.deltaTime} {Time.captureFramerate} {n}\n");
        if(n==0) return;
        using var samples=new NativeArray<float>(n,Allocator.Temp);
        if(!AudioRenderer.Render(samples)) throw new Exception("Unity audio render failed");
        foreach(var v in samples){ peak=Math.Max(peak,Math.Abs(v)); capture.Write(v); }
        if(video) CaptureView();
    }
    static void CaptureView()
    {
        var m=Object.FindAnyObjectByType<MainMenuManager>();
        var tool=Object.FindAnyObjectByType<TransferThrowable>();
        var camera=m?m.view:tool?tool.cam.GetComponent<Camera>():null;
        if(camera)
        {
            var rt=RenderTexture.GetTemporary(video.width,video.height,24);
            var active=RenderTexture.active;
            var old=camera.targetTexture;
            try
            {
                camera.targetTexture=rt;
                camera.Render();
                RenderTexture.active=rt;
                video.ReadPixels(new Rect(0,0,video.width,video.height),0,0);
                video.Apply();
            }
            finally
            {
                camera.targetTexture=old;
                RenderTexture.active=active;
                RenderTexture.ReleaseTemporary(rt);
            }
        }
        File.WriteAllBytes(Dir+"Frames/"+(frame++).ToString("D5")+".jpg",video.EncodeToJPG(94));
    }
    static void Next()
    {
        step++;
        since=Time.timeAsDouble;
    }
    static void Tick()
    {
        if(!EditorApplication.isPlaying || EditorApplication.isPaused || lastFrame==Time.frameCount) return;
        lastFrame=Time.frameCount;
        try
        {
            double elapsed=Time.timeAsDouble-since;
            if(elapsed>25) throw new Exception("Timed out at step "+step);
            if(Time.timeSinceLevelLoad<.45f) return;
            var audio=TransferAudio.Current;
            var m=Object.FindAnyObjectByType<MainMenuManager>();
            if(step==0 && m)
            {
                if(Application.isBatchMode)
                {
                    Time.captureFramerate=30;
                    File.WriteAllText(Dir+"frames.txt","");
                    capture=new BinaryWriter(File.Create(Dir+"mix.f32"));
                    recording=AudioRenderer.Start();
                    if(SessionState.GetBool(Key+"Video",false))
                    {
                        Directory.CreateDirectory(Dir+"Frames");
                        frame=0;
                        video=new Texture2D(1280,720,TextureFormat.RGB24,false);
                    }
                    audio.StartCoroutine(CaptureFrames());
                    File.AppendAllText(Dir+"result.txt","Recording "+recording+" at "+AudioSettings.outputSampleRate+" Hz "+AudioSettings.speakerMode+"\n");
                }
                var clips=Resources.LoadAll<AudioClip>("ControlAudio");
                Check(clips.Length>=21 && clips.All(c=>c.channels==2 && c.frequency==48000 && c.samples>0),"production imports and stereo sample rate");
                foreach(TransferAudio.Bus bus in Enum.GetValues(typeof(TransferAudio.Bus)))
                    Check(audio.Group(bus),bus+" routing");
                var loops=audio.GetComponentsInChildren<AudioSource>().Where(v=>v.loop && v.isPlaying).ToArray();
                Check(loops.Length==3 && loops.All(v=>v.outputAudioMixerGroup),"room, air and score playing");
                RelayChecks.Capture(m.view,"AudioCheck/Control");
                Next();
            }
            else if(step==1 && elapsed>2.4)
            {
                int before=audio.Hovers;
                m.Hover();m.Hover();
                Check(audio.Hovers==before+1,"overlapping hover suppressed");
                Next();
            }
            else if(step==2 && elapsed>.7){m.play.onClick.Invoke();Next();}
            else if(step==3 && m.Docked && elapsed>1.4)
            {
                RelayChecks.Capture(m.view,"AudioCheck/Terminal");
                m.next.onClick.Invoke();
                Check(m.Selection==1,"terminal selection");
                Next();
            }
            else if(step==4 && elapsed>.6){m.GoToIdleScreen();Next();}
            else if(step==5 && elapsed>1.4){m.play.onClick.Invoke();Next();}
            else if(step==6 && m.Docked && elapsed>.47){
                if(m.Selection<4){m.next.onClick.Invoke();since=Time.timeAsDouble;}
                else{m.start.onClick.Invoke();Check(audio.Launches==1,"start interlock");Next();}
            }
            else if(step>=7 && SceneManager.GetActiveScene().name=="Relay07")
            {
                var trial=Object.FindAnyObjectByType<RelayTrial>();
                var body=trial.runner;
                var tool=trial.transfer;
                var camera=tool.cam.GetComponent<Camera>();
                if(step==7)
                {
                    Check(!audio.InMenu && !audio.FlameActive,"silent hands on arrival");
                    trial.loadout.maxTransferAmount=tool.transferAmount=2;
                    var fire=body.GetComponent<IgnitionThrowable>();
                    trial.loadout.maxIgnitionAmount=fire.ignitionAmount=1;
                    tool.SpawnHandKnife();
                    fire.SpawnHandKnife();
                    pad=InputSystem.AddDevice<Gamepad>();
                    Next();
                }
                else if(step==8 && elapsed>1.1)
                {
                    Check(!audio.FlameActive && !tool.VisibleBlade,"available abilities stay silent until summoned");
                    RelayChecks.Capture(camera,"AudioCheck/Relay");
                    InputSystem.QueueStateEvent(pad,new GamepadState{rightTrigger=1});
                    Next();
                }
                else if(step==9 && elapsed>.235)
                {
                    RelayChecks.Capture(camera,"AudioCheck/Roll");
                    Next();
                }
                else if(step==10 && elapsed>.59)
                {
                    Check(audio.Rolls==1 && audio.Catches==1,"one grip release and catch");
                    InputSystem.QueueStateEvent(pad,new GamepadState());
                    Next();
                }
                else if(step==11 && elapsed>.32)
                {
                    Check(tool.HasActiveTransfer,"blade in flight");
                    InputSystem.QueueStateEvent(pad,new GamepadState{rightTrigger=1});
                    Next();
                }
                else if(step==12 && elapsed>.13)
                {
                    InputSystem.QueueStateEvent(pad,new GamepadState());
                    Next();
                }
                else if(step==13 && elapsed>1.75)
                {
                    Check(audio.Shifts==1 && body.position.z>2.9f,"actual displacement");
                    var pool=body.GetComponents<AudioSource>();
                    Check(pool.Any(v=>v.clip && v.clip.name=="Cast" && v.outputAudioMixerGroup==audio.Group(TransferAudio.Bus.Weapons)),"throw routed");
                    Check(pool.Any(v=>v.clip && v.clip.name.StartsWith("Shift") && v.outputAudioMixerGroup==audio.Group(TransferAudio.Bus.Teleportation)),"destination response");
                    if(recording) Check(peak>.001f && peak<1,"captured output peak "+peak);
                    Finish("PASS slice");
                }
            }
        }
        catch(Exception e){Finish("FAIL step "+step+" "+e);}
    }
    static void Finish(string result)
    {
        EditorApplication.update-=Tick;
        if(recording){AudioRenderer.Stop();Time.captureFramerate=0;}
        recording=false;
        capture?.Dispose();
        capture=null;
        if(video) Object.DestroyImmediate(video);
        SessionState.EraseBool(Key+"Video");
        if(pad!=null && pad.added) InputSystem.RemoveDevice(pad);
        File.AppendAllText(Dir+"result.txt",result+"\n");
        EditorApplication.ExitPlaymode();
    }
}
