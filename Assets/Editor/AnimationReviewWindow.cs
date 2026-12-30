using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

public sealed class AnimationReviewWindow : EditorWindow
{
    [MenuItem("Tools/Transfer/Animation Review")]
    static void Open()=>GetWindow<AnimationReviewWindow>("Animation Review");

    [SerializeField] TransferReview.Shot scenario;
    [SerializeField] AnimationClip clip,variant;
    [SerializeField] string version="original",pathA="",pathB="";
    [SerializeField] int rate=30;
    string[] a={}, b={};
    int frame,rateA=30,rateB=30;
    Texture2D first,second;
    bool playing;
    double then;
    float speed=1;
    Vector2 scroll;

    void OnEnable()
    {
        if(!clip) clip=AssetDatabase.LoadAssetAtPath<AnimationClip>(TransferReview.Idle);
        Load(false,pathA);
        Load(true,pathB);
    }

    void OnDisable()
    {
        if(first) DestroyImmediate(first);
        if(second) DestroyImmediate(second);
    }

    void Update()
    {
        if(!playing || a.Length==0) return;
        double t=EditorApplication.timeSinceStartup;
        int n=(int)((t-then)*speed*rateA);
        if(n<1) return;
        then+=n/(speed*rateA);
        Seek((frame+n)%a.Length);
        Repaint();
    }

    [Serializable] class Take {public int fps=30;}
    void Load(bool compare,string folder)
    {
        if(string.IsNullOrEmpty(folder)||!Directory.Exists(folder)) return;
        var frames=Directory.GetFiles(folder,"f*ms.png").OrderBy(f=>f).ToArray();
        var file=Path.Combine(folder,"request.json");
        if(frames.Length==0 || !File.Exists(file)) return;
        int fps=JsonUtility.FromJson<Take>(File.ReadAllText(file)).fps;
        if(compare){b=frames;rateB=fps;pathB=folder;}
        else {a=frames;rateA=fps;pathA=folder;}
        playing=false;
        Seek(0);
    }

    static void Decode(ref Texture2D tex,string file)
    {
        if(!tex) tex=new Texture2D(2,2,TextureFormat.RGB24,false){hideFlags=HideFlags.HideAndDontSave};
        tex.LoadImage(File.ReadAllBytes(file));
    }

    void Seek(int n)
    {
        if(a.Length==0) return;
        frame=Mathf.Clamp(n,0,a.Length-1);
        Decode(ref first,a[frame]);
        if(b.Length>0) Decode(ref second,b[Mathf.Min(b.Length-1,Mathf.RoundToInt((float)frame*rateB/rateA))]);
    }

    void OnGUI()
    {
        scroll=EditorGUILayout.BeginScrollView(scroll);
        EditorGUILayout.LabelField("Relay 07   /   Live capture",EditorStyles.boldLabel);
        scenario=(TransferReview.Shot)EditorGUILayout.EnumPopup("Sequence",scenario);
        if(scenario==TransferReview.Shot.Clip)
            clip=(AnimationClip)EditorGUILayout.ObjectField("Arm clip",clip,typeof(AnimationClip),false);
        variant=(AnimationClip)EditorGUILayout.ObjectField("Optional idle override",variant,typeof(AnimationClip),false);
        version=EditorGUILayout.TextField("Iteration",version);
        rate=EditorGUILayout.IntPopup("Capture fps",rate,new[]{"30","60"},new[]{30,60});
        EditorGUILayout.HelpBox("Benchmark runs idle, walk, sprint, throw, teleport and recovery. Clip isolates an arm clip. Keep the Game tab visible until capture ends.",MessageType.Info);
        using(new EditorGUI.DisabledScope(EditorApplication.isPlayingOrWillChangePlaymode))
        {
            if(GUILayout.Button("Record in Play Mode"))
                TransferReview.Start(scenario.ToString(),rate,version,
                    scenario==TransferReview.Shot.Clip?AssetDatabase.GetAssetPath(clip):"",variant?AssetDatabase.GetAssetPath(variant):"");
        }
        using(new EditorGUI.DisabledScope(EditorApplication.isPlayingOrWillChangePlaymode))
            if(GUILayout.Button("Run all scenarios and FP_Idle")) TransferReview.Suite(rate);
        if(GUILayout.Button("Save current Game view") && EditorApplication.isPlaying)
        {
            string folder=Path.GetFullPath(Path.Combine(TransferReview.Root,"Stills"));
            Directory.CreateDirectory(folder);
            ScreenCapture.CaptureScreenshot(Path.Combine(folder,DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fff")+".png"));
        }
        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Review captured frames",EditorStyles.boldLabel);
        using(new EditorGUILayout.HorizontalScope())
        {
            if(GUILayout.Button("Latest → A")) Load(false,SessionState.GetString("Transfer.LastTake",""));
            if(GUILayout.Button("Open A")) Load(false,EditorUtility.OpenFolderPanel("Original take",Path.GetFullPath(TransferReview.Root),""));
            if(GUILayout.Button("Open B")) Load(true,EditorUtility.OpenFolderPanel("Modified take",Path.GetFullPath(TransferReview.Root),""));
            if(GUILayout.Button("Clear B")){b=Array.Empty<string>();pathB="";if(second) DestroyImmediate(second);}
        }
        if(a.Length>0)
        {
            EditorGUILayout.LabelField("A",pathA);
            if(b.Length>0) EditorGUILayout.LabelField("B",pathB);
            using(new EditorGUILayout.HorizontalScope())
            {
                if(GUILayout.Button("Restart")){Seek(0);then=EditorApplication.timeSinceStartup;}
                if(GUILayout.Button("−1")){playing=false;Seek(frame-1);}
                if(GUILayout.Button(playing?"Freeze":"Play")){playing=!playing;then=EditorApplication.timeSinceStartup;}
                if(GUILayout.Button("+1")){playing=false;Seek(frame+1);}
                speed=EditorGUILayout.Slider(speed,.1f,2f);
            }
            int n=EditorGUILayout.IntSlider("Frame",frame,0,a.Length-1);
            float t=EditorGUILayout.DelayedFloatField("Seconds",(float)frame/rateA);
            if(n!=frame){playing=false;Seek(n);}
            else if(Mathf.Abs(t-(float)frame/rateA)>.0001f){playing=false;Seek(Mathf.RoundToInt(t*rateA));}
            float w=(position.width-24)/(second?2:1);
            using(new EditorGUILayout.HorizontalScope())
            {
                foreach(var tex in new[]{first,second})
                    if(tex) GUI.DrawTexture(GUILayoutUtility.GetRect(w,w*tex.height/tex.width),tex,ScaleMode.ScaleToFit);
            }
            if(GUILayout.Button("Reveal frozen frame")) EditorUtility.RevealInFinder(a[frame]);
        }
        EditorGUILayout.EndScrollView();
    }
}
