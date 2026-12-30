using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public sealed class TransferAudioReview : EditorWindow
{
    const string Root="AudioProduction/";
    const string Context="Transfer.Review.StartScene";
    static readonly string[] tabs={"Room","Music","Console","Transition","Knives","Shift","Ignition","Steps","Slide","Jump","Floors","Servos","Wrist"};
    static readonly string[][] lists={
        new[]{"Facility","Ventilation","Valve","Rail","Circulation","PressureBleed","CellIndex","ShuttleBrake"},
        new[]{"InsideGlass","OpenCircuit","PedalStudy"},
        new[]{"HoverA","HoverB","HoverC","SelectA","SelectB","SelectC","Back","ReturnB"},
        new[]{"Traverse","Start","StartB"},
        new[]{"Ignition","EmberB","Electrical","Flip","FlipB","Catch","Cast","CastB"},
        new[]{"ShiftBay","ShiftHall","ShiftB"},
        new[]{"SparkTip","Kindle","Crucible","Fracture","Ignition","FireCast","Cinders","Char","FlareHit","Timber","Splinter","Buckle"},
        (from gait in new[]{"Walk","Run"} from room in new[]{"Bay","Hall"}
         from i in Enumerable.Range(0,5) select gait+i+room).ToArray(),
        new[]{"SlideBay","GlideBay","SettleBay","SlideAir","SlideHall","GlideHall","SettleHall"},
        (from action in new[]{"Takeoff","Land"} from room in new[]{"Bay","Hall"}
         from i in Enumerable.Range(0,3) select action+i+room).ToArray(),
        (from FootstepSurface.Kind floor in Enum.GetValues(typeof(FootstepSurface.Kind))
         where floor!=FootstepSurface.Kind.HardFloor
         from i in Enumerable.Range(0,3) select "Floor"+floor+i).ToArray(),
        (from drive in new[]{"ArmDrive","LegDrive"} from i in Enumerable.Range(0,4) select drive+i).ToArray(),
        new[]{"WristOnline","WristFocus","WristAccept","WristOffline","SuitFailure"}};
    static readonly Type Util=typeof(AudioImporter).Assembly.GetType("UnityEditor.AudioUtil");
    const BindingFlags Flags=BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic;
    static readonly MethodInfo Play=Util.GetMethod("PlayPreviewClip",Flags,null,new[]{typeof(AudioClip),typeof(int),typeof(bool)},null);
    static readonly MethodInfo StopAll=Util.GetMethod("StopAllPreviewClips",Flags);
    [SerializeField] int tab,index;
    [SerializeField] float volume=.8f,pitch=1;
    bool loop,mixer;
    Vector2 scroll;
    AudioClip preview;
    float[] wave;
    string[] layers;
    float[] levels;
    string loaded;
    string Cue=>lists[tab][index];
    string FileName=>Root+"Candidates/"+Cue+".wav";
    string Decision=>Root+"Review/"+Cue+".decision.txt";
    static string Original(string key)
    {
        if(key.StartsWith("Land"))return "Assets/Lab/Resources/Foley/"+(key.EndsWith("Hall")?"LandHall":"LandBay")+".wav";
        if(key.StartsWith("Walk") || key.StartsWith("Run") || key=="SlideBay" || key=="SlideHall")
            return "Assets/Lab/Resources/Foley/"+key+".wav";
        if(key=="InsideGlass" || key=="PedalStudy")return "Assets/Audio/Transfer_Theme.mp3";
        if(key.StartsWith("Hover"))return "Assets/Lab/Audio/Focus.wav";
        if(key.StartsWith("Select") || key.StartsWith("Start"))return "Assets/Lab/Audio/Switch.wav";
        if(key=="Back" || key=="Traverse" || key=="ReturnB")return "Assets/Lab/Audio/Travel.wav";
        if(key.StartsWith("Cast"))return "Assets/Lab/Resources/Foley/ArcHall.wav";
        if(key.StartsWith("Shift"))return "Assets/Lab/Resources/Foley/"+(key=="ShiftBay"?"ShiftBay":"ShiftHall")+".wav";
        if(key=="Electrical")return "Assets/Audio/knife lightining sfx.wav";
        if(key=="Ignition" || key=="EmberB")return "Assets/Vefects/Free Fire VFX URP/Audio/SFX_FireSmall_L.wav";
        return null;
    }
    [MenuItem("Tools/Transfer/Audio Review")]
    public static void Open()=>GetWindow<TransferAudioReview>("Audio Review");
    [InitializeOnLoadMethod]
    static void Restore()
    {
        EditorApplication.playModeStateChanged+=state=>{
            if(state!=PlayModeStateChange.EnteredEditMode) return;
            var path=SessionState.GetString(Context,"-");
            if(path=="-")return;
            EditorSceneManager.playModeStartScene=AssetDatabase.LoadAssetAtPath<SceneAsset>(path);
            SessionState.EraseString(Context);
        };
    }
    void ContextPlay(string path)
    {
        Stop();
        SessionState.SetString(Context,AssetDatabase.GetAssetPath(EditorSceneManager.playModeStartScene));
        EditorSceneManager.playModeStartScene=AssetDatabase.LoadAssetAtPath<SceneAsset>(path);
        EditorApplication.EnterPlaymode();
    }
    // Candidate and layer files are canonical PCM16 stereo from produce.py.
    static float[] Samples(string path)
    {
        byte[] bytes=File.ReadAllBytes(path);
        if(BitConverter.ToInt32(bytes,24)!=48000 || BitConverter.ToInt16(bytes,22)!=2 ||
           BitConverter.ToInt16(bytes,34)!=16 || BitConverter.ToInt32(bytes,40)!=bytes.Length-44)
            throw new InvalidDataException("Rebuild the review WAV with produce.py");
        float[] x=new float[(bytes.Length-44)/2];
        for(int i=0;i<x.Length;i++) x[i]=BitConverter.ToInt16(bytes,44+i*2)/32768f;
        return x;
    }
    void Stop()
    {
        StopAll?.Invoke(null,null);
        if(preview) DestroyImmediate(preview);
    }
    void OnDisable()=>Stop();
    void Listen(float[] x)
    {
        Stop();
        preview=AudioClip.Create("Transfer / "+Cue,x.Length/2,2,Mathf.RoundToInt(48000*pitch),false);
        var samples=new float[x.Length];
        for(int i=0;i<x.Length;i++) samples[i]=x[i]*volume;
        preview.SetData(samples,0);
        Play.Invoke(null,new object[]{preview,0,loop});
    }
    void ListenOnFloor(LabFoley.Cue gait,bool baseline)
    {
        var floor=baseline?FootstepSurface.Kind.HardFloor:
            (FootstepSurface.Kind)Enum.Parse(typeof(FootstepSurface.Kind),Cue.Substring(5,Cue.Length-6));
        var step=Samples(Root+"Candidates/"+gait+"0Hall.wav");
        var mix=new float[Math.Max(step.Length,wave.Length)];
        float gain=.84f*LabFoley.TreadGain(floor);
        float response=LabFoley.ResponseGain(floor,gait);
        for(int i=0;i<step.Length;i++) mix[i]=gain*step[i];
        for(int i=0;i<wave.Length;i++) mix[i]+=gain*response*wave[i];
        Listen(mix);
    }
    void Blend()
    {
        float[] x=Array.Empty<float>();
        for(int i=0;i<layers.Length;i++)
        {
            var a=Samples(layers[i]);
            if(x.Length<a.Length) Array.Resize(ref x,a.Length);
            for(int j=0;j<a.Length;j++) x[j]+=a[j]*levels[i];
        }
        float gain=.55f;
        foreach(float v in x) if(Mathf.Abs(v)*gain>.9f) gain=.9f/Mathf.Abs(v);
        for(int i=0;i<x.Length;i++) x[i]*=gain;
        Listen(x);
    }
    void SwitchCue()
    {
        Stop();
        loaded=Cue;
        wave=File.Exists(FileName)?Samples(FileName):null;
        var dir=Root+"Processed/"+Cue;
        layers=Directory.Exists(dir)?Directory.GetFiles(dir,"*.wav").OrderBy(f=>f).ToArray():Array.Empty<string>();
        levels=Enumerable.Repeat(1f,layers.Length).ToArray();
        loop=false;
    }
    void Waveform()
    {
        var rect=GUILayoutUtility.GetRect(1,74,GUILayout.ExpandWidth(true));
        EditorGUI.DrawRect(rect,new Color(.043f,.09f,.12f));
        if(Event.current.type!=EventType.Repaint) return;
        int stride=Mathf.Max(1,Mathf.FloorToInt(wave.Length/rect.width));
        for(int i=0;i<rect.width;i++){
            float p=0;
            for(int j=i*stride;j<Math.Min((i+1)*stride,wave.Length);j+=Math.Max(1,stride/256))
                p=Mathf.Max(p,Mathf.Abs(wave[j]));
            float h=Mathf.Max(.7f,Mathf.Sqrt(p)*35);
            EditorGUI.DrawRect(new Rect(rect.x+i,rect.center.y-h,1,h*2),new Color(.18f,.83f,.85f));
        }
    }
    void OnGUI()
    {
        minSize=new Vector2(490,430);
        scroll=EditorGUILayout.BeginScrollView(scroll);
        GUILayout.Label("TRANSFER    /    CONTROL 03",EditorStyles.boldLabel);
        int next=GUILayout.SelectionGrid(tab,tabs,6);
        if(next!=tab){tab=next;index=0;}
        index=GUILayout.SelectionGrid(index,lists[tab],4);
        if(loaded!=Cue) SwitchCue();
        if(wave!=null && Play!=null)
        {
            Waveform();
            GUILayout.Label($"{wave.Length/96000f:0.000} s    •    48 kHz stereo    •    "+(File.Exists(Decision)?File.ReadAllText(Decision):"Awaiting review"));
            volume=EditorGUILayout.Slider("Preview level",volume,0,1);
            pitch=EditorGUILayout.Slider("Playback rate",pitch,.6f,1.4f);
            loop=EditorGUILayout.Toggle("Loop audition",loop);
            EditorGUILayout.BeginHorizontal();
            if(GUILayout.Button("Play mix")) Listen(wave);
            if(GUILayout.Button("Next take")){index=(index+1)%lists[tab].Length;SwitchCue();if(wave!=null) Listen(wave);}
            var old=Original(Cue);
            using(new EditorGUI.DisabledScope(old==null))
                if(GUILayout.Button("Original • unity gain")){
                    Stop();
                    Play.Invoke(null,new object[]{AssetDatabase.LoadAssetAtPath<AudioClip>(old),0,false});
                }
            if(GUILayout.Button("Stop")) Stop();
            EditorGUILayout.EndHorizontal();
            if(Cue.StartsWith("Floor"))
            {
                GUILayout.Label("Compare the same robot step on each floor",EditorStyles.boldLabel);
                EditorGUILayout.BeginHorizontal();
                if(GUILayout.Button("Walk + floor")) ListenOnFloor(LabFoley.Cue.Walk,false);
                if(GUILayout.Button("Run + floor")) ListenOnFloor(LabFoley.Cue.Run,false);
                if(GUILayout.Button("Run on hard floor")) ListenOnFloor(LabFoley.Cue.Run,true);
                EditorGUILayout.EndHorizontal();
            }
            if(layers.Length>0)
            {
                GUILayout.Label("Source layers before master processing",EditorStyles.boldLabel);
                for(int i=0;i<layers.Length;i++) levels[i]=EditorGUILayout.Slider(Path.GetFileNameWithoutExtension(layers[i]),levels[i],0,1.5f);
                if(GUILayout.Button("Play layer balance")) Blend();
            }
            EditorGUILayout.BeginHorizontal();
            foreach(var choice in new[]{"Approve","Reject","Reset"})
                if(GUILayout.Button(choice)) File.WriteAllText(Decision,choice=="Reset"?"Awaiting review":choice=="Approve"?"Approved":"Rejected");
            EditorGUILayout.EndHorizontal();
        }
        else EditorGUILayout.HelpBox("Check the candidate folder and Unity preview API. Run Tools/Audio/produce.py from the project root.",MessageType.Warning);
        GUILayout.Space(10);
        GUILayout.Label("Play in context",EditorStyles.boldLabel);
        using(new EditorGUI.DisabledScope(EditorApplication.isPlayingOrWillChangePlaymode)){
            EditorGUILayout.BeginHorizontal();
            if(GUILayout.Button("Control room")) ContextPlay("Assets/Scenes/Owen/MainMenu.unity");
            if(GUILayout.Button("Relay 07")) ContextPlay("Assets/Lab/Relay07.unity");
            if(GUILayout.Button("Animated run")){Stop();TransferAudioCheck.Run();}
            EditorGUILayout.EndHorizontal();
        }
        if(EditorApplication.isPlaying && GUILayout.Button("Exit Play Mode")) EditorApplication.ExitPlaymode();
        mixer=EditorGUILayout.Foldout(mixer,"Player mix • saved locally");
        if(mixer) foreach(TransferAudio.Bus b in Enum.GetValues(typeof(TransferAudio.Bus))){
            float prior=TransferAudio.Level(b);
            float v=EditorGUILayout.Slider(b.ToString(),prior,0,1);
            if(v!=prior) TransferAudio.SetLevel(b,v);
        }
        EditorGUILayout.EndScrollView();
    }
}
