using System;
using System.IO;
using UnityEditor;
using UnityEditor.Media;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using Object=UnityEngine.Object;

// Capture the actual menu and opening. Reuse the same PCM cues in batch mode,
// which can run on machines with no audio device.
[InitializeOnLoad]
public static class OpeningPreview
{
    const string Key="Transfer.Preview";
    const int Fps=24, Rate=48000;
    static bool cinema;
    static int Width=>cinema?1920:1280;
    static int Height=>cinema?1080:720;
    static MediaEncoder movie;
    static RenderTexture target;
    static Texture2D frame;
    static int count, last;
    static float[] audio;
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
    static void Mix(string clip,int start)
    {
        byte[] data=File.ReadAllBytes("Assets/Lab/Audio/"+clip+".wav");
        for(int i=44,j=start*(Rate/Fps);i<data.Length && j<audio.Length;i+=2,j++)
            audio[j]=Mathf.Clamp(audio[j]+BitConverter.ToInt16(data,i)/32768f,-1,1);
    }
    static void Begin(Camera camera)
    {
        Time.captureFramerate=Fps;
        var video=new VideoTrackAttributes {frameRate=new MediaRational(Fps),width=(uint)Width,height=(uint)Height,
            includeAlpha=false,bitRateMode=VideoBitrateMode.High};
        var sound=new AudioTrackAttributes {channelCount=1,sampleRate=new MediaRational(Rate),language=""};
        movie=new MediaEncoder(Path.GetFullPath(cinema?"Logs/EarlyWake.mp4":"Logs/TransferOpening.mp4"),video,sound);
        audio=new float[36*Rate];
        target=new RenderTexture(Width,Height,24);
        camera.targetTexture=target;
        camera.enabled=false;
        frame=new Texture2D(Width,Height,TextureFormat.RGBA32,false);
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
                return;
            }
            if(!cinema && count==18) m.worker.OnPointerClick(new PointerEventData(EventSystem.current)
                {position=m.view.WorldToScreenPoint(m.worker.transform.position+Vector3.up)});
            if(!cinema && count==124) {Mix("Travel",count);m.play.onClick.Invoke();}
            if(!cinema && count==180) {Mix("Switch",count);m.start.onClick.Invoke();}
            if(!started && m.opening.enabled)
            {
                Mix("Override",count);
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
            var block=new ReadOnlySpan<float>(audio,count*(Rate/Fps),Rate/Fps);
            if(!movie.AddSamples(block)) throw new Exception("encoder audio "+count);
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
        if(target) target.Release();
        Debug.Log("Movie frames "+count);
        EditorApplication.Exit(result);
    }
}
