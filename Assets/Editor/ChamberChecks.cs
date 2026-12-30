using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

[InitializeOnLoad]
public static class ChamberChecks
{
    const string Key="Transfer.ChamberCheck";
    static string[] levels={"IntroSequence","Level1","Level2","Level3"};
    static int stage;
    static float wait;
    static bool pickup;
    static bool failed;
    static void Next()
    {
        if(++stage<levels.Length) SceneManager.LoadScene(levels[stage]);
        else Finish(0);
    }
    static readonly Vector3[] eyes={new(9,1.66f,0),new(-26,1.65f,7.75f),new(0,1.6f,7.9f),new(0,1.64f,8.3f)};
    public static void Rebuild() { RelayBuilder.Generate(); Apply(); }
    public static void Apply() { RelayBuilder.Campaign(); Run(); }
    public static void Before()
    {
        SessionState.SetBool(Key+".Before",true);
        Run();
    }
    static void Measure(Camera cam,string label)
    {
        var target=RenderTexture.GetTemporary(1280,720,24);
        var old=RenderTexture.active;
        var prev=cam.targetTexture;
        cam.targetTexture=target;
        var pixel=new Texture2D(1,1,TextureFormat.RGB24,false);
        double[] times=new double[15];
        for(int i=-3;i<times.Length;i++)
        {
            var timer=System.Diagnostics.Stopwatch.StartNew();
            cam.Render();
            RenderTexture.active=target;
            pixel.ReadPixels(new Rect(0,0,1,1),0,0,false);
            if(i>=0) times[i]=timer.Elapsed.TotalMilliseconds;
        }
        Array.Sort(times);
        Debug.Log($"COST {label} median {times[7]:F3}ms p90 {times[13]:F3}ms");
        cam.targetTexture=prev;RenderTexture.active=old;
        RenderTexture.ReleaseTemporary(target);Object.Destroy(pixel);
    }
    static ChamberChecks()
    {
        if(!Application.isBatchMode || !SessionState.GetBool(Key,false)) return;
        ShaderUtil.allowAsyncCompilation=false;
        Application.logMessageReceived+=(message,stack,type)=>{
            if(type==LogType.Exception || type==LogType.Error || type==LogType.Assert) failed=true;
        };
        EditorApplication.update+=Tick;
    }
    public static void Run()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Owen/IntroSequence.unity");
        SessionState.SetBool(Key,true);
        EditorApplication.delayCall+=EditorApplication.EnterPlaymode;
    }
    static void Tick()
    {
        if(!EditorApplication.isPlaying || Time.timeSinceLevelLoad<1f) return;
        try
        {
            var scene=SceneManager.GetActiveScene();
            if(stage>=levels.Length || scene.name!=levels[stage]) return;
            var tool=Object.FindAnyObjectByType<TransferThrowable>();
            var camera=tool.cam.GetComponent<Camera>();
            var data=(PlayerUpgradeData)new SerializedObject(tool).FindProperty("upgradeData").objectReferenceValue;
            if(pickup)
            {
                if(Time.timeSinceLevelLoad<wait) return;
                bool granted=stage switch {
                    0=>data.maxTransferAmount==1 && tool.Available && !tool.VisibleBlade,
                    2=>data.maxPsylinkAmount==1,
                    _=>data.maxIgnitionAmount==1 && tool.GetComponent<IgnitionThrowable>().ignitionAmount==1};
                if(!granted) throw new Exception("Pickup failed in "+scene.name);
                Debug.Log("PASS station collision in "+scene.name);
                // These are independent fresh-entry tests.
                data.maxTransferAmount=data.maxPsylinkAmount=data.maxIgnitionAmount=0;
                pickup=false;
                Next();
                return;
            }
            Debug.Log($"CHAMBER {scene.name} {tool.transform.position} {tool.cam.forward} loadout {tool.transferAmount} light {RenderSettings.ambientMode} {RenderSettings.ambientLight}");
            foreach(var b in Object.FindObjectsByType<MonoBehaviour>())
                if(b is AbilityPickup || b is PsylinkAbilityPickup || b is IgnitionAbilityPickup)
                    Debug.Log($"STATION {b} {b.transform.position} {b.transform.lossyScale} parent {b.transform.parent} renders {b.GetComponentsInChildren<Renderer>().Length}");
            foreach(var a in Object.FindObjectsByType<AudioSource>())
                if(a.isPlaying) Debug.Log($"SOUND {a} {a.clip} loop={a.loop} volume={a.volume}");
            foreach(var t in Object.FindObjectsByType<TMPro.TextMeshPro>())
                if(t.text.Contains(" / ")) Debug.Log($"SIGN {t.text} {t.transform.position}");
            var audio=tool.GetComponent<LabFoley>();
            if(!audio || audio.Played!=0) throw new Exception("Expected silence before walking");
            audio.Stride(true,false,false,false,false);
            LabFoley.Emit(LabFoley.Cue.Run);
            Debug.Log("ACOUSTICS "+scene.name+" hall="+audio.Hall);
            if(stage==3 && audio.Hall) throw new Exception("Lift should have a short return");
            if(tool.VisibleBlade || tool.transferAmount>0) throw new Exception("Uncollected Transfer at spawn");
            var prefix=SessionState.GetBool(Key+".Before",false)?"Before":"After";
            camera.transform.position=eyes[stage];
            camera.transform.rotation=Quaternion.identity;
            Measure(camera,scene.name);
            RelayChecks.Capture(camera,prefix+scene.name);
            if (stage==0)
            {
                camera.transform.position=new(0,1.65f,9);
                RelayChecks.Capture(camera,prefix+"Train");
            }
            if (stage==1)
            {
                camera.transform.SetPositionAndRotation(new(2,.12f,-28.8f),Quaternion.Euler(7,180,0));
                RelayChecks.Capture(camera,prefix+"Basin");
            }
            if (stage==2)
            {
                camera.transform.SetPositionAndRotation(new(26.8f,3.05f,32.2f),Quaternion.Euler(9,0,0));
                RelayChecks.Capture(camera,prefix+"Ice");
            }
            if(SessionState.GetBool(Key+".Before",false)) {Next();return;}
            Vector3 point=stage switch {
                0=>Object.FindAnyObjectByType<AbilityPickup>().transform.position,
                1=>Object.FindAnyObjectByType<IgnitionAbilityPickup>().transform.position,
                2=>Object.FindAnyObjectByType<PsylinkAbilityPickup>().transform.position,
                _=>Object.FindObjectsByType<LabStation>().Single(s=>s.kind==AbilityFX.Effect.Ignition).transform.position};
            tool.GetComponent<Rigidbody>().position=point;
            pickup=true;
            wait=Time.timeSinceLevelLoad+1.06f;
        }
        catch(Exception e){ Debug.LogException(e); Finish(1); }
    }
    static void Finish(int result)
    {
        SessionState.EraseBool(Key);
        SessionState.EraseBool(Key+".Before");
        EditorApplication.update-=Tick;
        Debug.Log(result==0 && !failed?"Chamber checks passed":"Chamber checks failed");
        EditorApplication.Exit(failed?1:result);
    }
}
