using System;
using System.IO;
using UnityEditor;
using UnityEditor.Media;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using Unity.Collections;
using Object=UnityEngine.Object;

// Capture the live stereo mix, including contact-driven switch sounds.
[InitializeOnLoad]
public static class OpeningPreview
{
    const string Key="Transfer.Preview";
    const int Fps=24;
    static bool cinema;
    static int Width=>cinema?1920:1280;
    static int Height=>cinema?1080:720;
    static MediaEncoder movie;
    static RenderTexture target;
    static Texture2D frame;
    static int count, last;
    static bool recording;
    static bool started;
    static OpeningPreview()
    {
        if(!Application.isBatchMode || !SessionState.GetBool(Key,false)) return;
        cinema=SessionState.GetBool(Key+".Cinema",false);
        ShaderUtil.allowAsyncCompilation=false;
        EditorApplication.update+=Capture;
    }
    public static void Cinema()
    {
        SessionState.SetBool(Key+".Cinema",true);
        Run();
    }
    public static void Run()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Owen/MainMenu.unity");
        SessionState.SetBool(Key,true);
        EditorApplication.delayCall+=EditorApplication.EnterPlaymode;
    }

    static void Begin(Camera camera)
    {
        Time.captureFramerate=Fps;
        var video=new VideoTrackAttributes {frameRate=new MediaRational(Fps),width=(uint)Width,height=(uint)Height,
            includeAlpha=false,bitRateMode=VideoBitrateMode.High};
        recording=AudioRenderer.Start();
        if(!recording || AudioSettings.speakerMode!=AudioSpeakerMode.Stereo)
            throw new Exception("Opening preview requires Unity stereo audio");
        var sound=new AudioTrackAttributes {channelCount=2,sampleRate=new MediaRational(AudioSettings.outputSampleRate),language=""};
        movie=new MediaEncoder(Path.GetFullPath(cinema?"Logs/EarlyWake.mp4":"Logs/TransferOpening.mp4"),video,sound);
        target=new RenderTexture(Width,Height,24);
        camera.targetTexture=target;
        camera.enabled=false;
        frame=new Texture2D(Width,Height,TextureFormat.RGBA32,false);
    }
    static void RenderAudio(bool encode)
    {
        int samples=AudioRenderer.GetSampleCountForCaptureFrame()*2;
        if(samples<=0) return;
        using var block=new NativeArray<float>(samples,Allocator.Temp);
        if(!AudioRenderer.Render(block)) throw new Exception("preview mixer failed");
        if(encode && !movie.AddSamples(new ReadOnlySpan<float>(block.ToArray())))
            throw new Exception("encoder audio "+count);
    }
    static void Capture()
    {
        if(!EditorApplication.isPlaying || last==Time.frameCount || Time.time<.6f) return;
        last=Time.frameCount;
        try
        {
            var m=Object.FindAnyObjectByType<MainMenuManager>();
            if(!m && started) {Finish(0);return;}
            if(!m || count>35*Fps) throw new Exception("Preview stalled");
            if(movie==null)
            {
                Begin(m.view);
                if(cinema)
                {
                    foreach(var caption in m.opening.titles.GetComponentsInChildren<TMPro.TMP_Text>(true))
                        if(caption.text.Contains("SKIP")) caption.gameObject.SetActive(false);
                    m.GoToLevelSelectScreen();
                }
                return;
            }
            if(cinema && !m.opening.enabled)
            {
                if(started) {Finish(0);return;}
                if(m.Docked) m.PlayLevel();
                if(Time.time>6) throw new Exception("Opening did not start");
                RenderAudio(false);
                return;
            }
            if(!cinema && count==18) m.worker.OnPointerClick(new PointerEventData(EventSystem.current)
                {position=m.view.WorldToScreenPoint(m.worker.transform.position+Vector3.up)});
            if(!cinema && count==124) m.play.onClick.Invoke();
            if(!cinema && count==180) m.start.onClick.Invoke();
            if(!started && m.opening.enabled)
            {
                started=true;
                Debug.Log("Opening starts at frame "+count);
            }
            m.view.Render();
            var active=RenderTexture.active;
            RenderTexture.active=target;
            frame.ReadPixels(new Rect(0,0,Width,Height),0,0,false);
            frame.Apply(false);
            RenderTexture.active=active;
            if(!movie.AddFrame(frame)) throw new Exception("encoder frame "+count);
            RenderAudio(true);
            if(!cinema && (count==9||count==66||count==168||count==373||count==519||count==728))
                File.WriteAllBytes("Logs/Frame"+count+".png",frame.EncodeToPNG());
            if(++count%120==0) Debug.Log("Captured "+count);
        }
        catch(Exception e){Debug.LogException(e);Finish(1);}
    }
    static void Finish(int result)
    {
        EditorApplication.update-=Capture;
        SessionState.EraseBool(Key);
        SessionState.EraseBool(Key+".Cinema");
        movie?.Dispose();
        if(recording) AudioRenderer.Stop();
        if(target) target.Release();
        Debug.Log("Movie frames "+count);
        EditorApplication.Exit(result);
    }
}
