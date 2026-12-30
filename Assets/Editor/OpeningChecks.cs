using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

[InitializeOnLoad]
public static class OpeningChecks
{
    const string Key="Transfer.Opening";
    static int step,shot;
    static int last;
    static double since;
    static readonly float[] moments={1.8f,5,8,10,14.3f,17.6f,22.7f,24.3f};
    static OpeningChecks()
    {
        if(!Application.isBatchMode || !SessionState.GetBool(Key,false)) return;
        ShaderUtil.allowAsyncCompilation=false;
        EditorApplication.update+=Tick;
    }
    public static void RunSkip()
    {
        SessionState.SetBool(Key+".Skip",true);
        Run();
    }
    public static void Run()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Owen/MainMenu.unity");
        SessionState.SetBool(Key,true);
        EditorApplication.delayCall+=EditorApplication.EnterPlaymode;
    }
    static void Require(bool success,string name)
    {
        if(!success) throw new Exception("FAIL "+name);
        Debug.Log("PASS "+name);
    }
    static void Click(Camera cam,Vector3 position)
    {
        var e=new PointerEventData(EventSystem.current){position=cam.WorldToScreenPoint(position)};
        var hits=new System.Collections.Generic.List<RaycastResult>();
        EventSystem.current.RaycastAll(e,hits);
        Require(hits.Count>0,"pointer target "+string.Join("/",hits.Select(h=>h.gameObject.name)));
        ExecuteEvents.ExecuteHierarchy(hits[0].gameObject,e,ExecuteEvents.pointerClickHandler);
    }
    static void Tick()
    {
        if(!EditorApplication.isPlaying || last==Time.frameCount || Time.timeSinceLevelLoad<.65f) return;
        last=Time.frameCount;
        try
        {
            if(Time.time>55) throw new Exception("FAIL opening timeout step "+step);
            if(SceneManager.GetActiveScene().name=="IntroSequence")
            {
                if(SessionState.GetBool(Key+".Skip",false))
                    Require(step==5 && Time.time<20,"skip enters tutorial early");
                else Require(shot==moments.Length,"opening enters tutorial");
                Finish(0);return;
            }
            var m=Object.FindAnyObjectByType<MainMenuManager>();
            double elapsed=Time.timeAsDouble-since;
            if(step==0)
            {
                var skin=m.worker.GetComponent<SkinnedMeshRenderer>();
                var chassis=Resources.Load<GameObject>("LabUnit07").GetComponent<MeshFilter>().sharedMesh;
                Require(skin.sharedMesh.vertexCount==chassis.vertexCount &&
                    skin.sharedMesh.subMeshCount==skin.sharedMaterials.Length &&
                    skin.sharedMaterials.Any(mat=>mat.name=="Coverall"),"coverall and body buffers match");
                Debug.Log("RIG vertices "+chassis.vertexCount+" sections "+chassis.subMeshCount);
                RelayChecks.Capture(m.view,"Control");
                Require(m.click && m.focus && m.travel && m.opening.track,"menu audio");
                var beds=Object.FindObjectsByType<AudioSource>().Where(a=>a.loop).ToArray();
                Require(beds.Length==3 && beds.All(a=>a.clip && !a.playOnAwake && a.outputAudioMixerGroup) &&
                    beds.Select(a=>a.clip.name).OrderBy(n=>n).SequenceEqual(new[]{"Facility","InsideGlass","Ventilation"}),
                    "three routed control room layers");
                Click(m.view,m.worker.transform.position+Vector3.up);
                since=Time.timeAsDouble;
                step++;
            }
            else if(step==1 && elapsed>.84)
            {
                var rig=m.worker.GetComponent<Animator>();
                RelayChecks.Capture(m.view,"Flip");
                Require(rig.GetCurrentAnimatorStateInfo(0).IsName("Backflip") || rig.GetNextAnimatorStateInfo(0).IsName("Backflip"),"worker backflip");
                step++;
            }
            else if(step==2 && elapsed>3.9)
            {
                Click(m.view,m.play.transform.position);
                step++;
            }
            else if(step==3 && m.Docked)
            {
                RelayChecks.Capture(m.view,"Terminal");
                Click(m.view,m.next.transform.position);
                Require(m.Selection==1,"advance");
                Click(m.view,m.prev.transform.position);
                Require(m.Selection==0,"return to tutorial");
                Click(m.view,m.start.transform.position);
                step++;
            }
            else if(step==4 && SessionState.GetBool(Key+".Skip",false) && m.opening.Elapsed>.3f)
            {
                m.opening.Skip();
                step++;
            }
            else if(step==4 && shot<moments.Length && m.opening.Elapsed>=moments[shot])
                RelayChecks.Capture(m.view,"Shot"+shot++);
        }
        catch(Exception e){Debug.LogException(e);Finish(1);}
    }
    static void Finish(int result)
    {
        SessionState.EraseBool(Key);
        SessionState.EraseBool(Key+".Skip");
        EditorApplication.update-=Tick;
        EditorApplication.Exit(result);
    }
}
