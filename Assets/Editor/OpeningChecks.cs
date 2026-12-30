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
    static int contacts, glances;
    static Vector3 leftStart,rightStart,mouseStart;
    static float drift,mouseTravel;
    static bool anchored,mousePressed;
    static double since;
    static readonly float[] moments={1,3.8f,5,8.19f,9,10.4f,11.9f,12.4f,14.9f,15.6f,18.4f,19.6f,22.7f,24.9f};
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
    public static void RebuildAndRun()
    {
        ControlRoom.Generate();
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
    static void CheckWork(MainMenuManager m)
    {
        var worker=m.worker;
        var rig=worker.GetComponent<Animator>();
        var head=rig.GetBoneTransform(HumanBodyBones.Head);
        var left=rig.GetBoneTransform(HumanBodyBones.LeftHand).position;
        var right=rig.GetBoneTransform(HumanBodyBones.RightHand).position;
        if(!anchored)
        {
            leftStart=left; rightStart=right; mouseStart=worker.mouse.position; anchored=true;
        }
        drift=Mathf.Max(drift,Vector3.Distance(left,leftStart));
        if(Time.timeSinceLevelLoad<2.65f)
            drift=Mathf.Max(drift,Vector3.Distance(right,rightStart));
        if(Vector3.Distance(right,worker.mouse.TransformPoint(.027f,.0985f,-.116f))<.002f)
            mouseTravel=Mathf.Max(mouseTravel,Vector3.Distance(mouseStart,worker.mouse.position));
        var corners=new Vector3[4];
        ((RectTransform)m.play.transform).GetWorldCorners(corners);
        foreach(var p in corners)
        {
            var v=m.view.WorldToViewportPoint(p);
            if(!m.play.IsInteractable() || m.home.alpha<.999f || v.x<0 || v.x>1 || v.y<0 || v.y>1 || v.z<=0)
                throw new Exception("FAIL idle Play visibility");
        }
        var forward=head.rotation*worker.visorToHead*Vector3.forward;
        if(!mousePressed && TransferAudio.Current.MouseClicks>0)
        {
            var block=new MaterialPropertyBlock();
            worker.displays.GetPropertyBlock(block);
            var finger=worker.fingers[4].TransformPoint(IdleBehaviorController.IndexTip);
            var tip=worker.mouseButton.InverseTransformPoint(finger);
            Require(worker.mouseButton.localPosition.y<.024f && Mathf.Abs(tip.x)<.5f &&
                Mathf.Abs(tip.z)<.5f && Mathf.Abs(tip.y-.5f)<.05f,"index presses primary mouse button");
            Require(Vector3.Angle(forward,worker.monitors[3].position-head.position)<2 &&
                worker.feedLabel.text==IdleBehaviorController.FeedLabels[1] &&
                block.GetFloat("_SelectedFeed")==6,"watched camera and label switch with click sound");
            mousePressed=true;
        }
        for(int i=0;i<worker.monitors.Length;i++)
            if(Vector3.Angle(forward,worker.monitors[i].position-head.position)<2)
                glances|=1<<i;
        for(int i=0;i<worker.keycaps.Length;i++)
        {
            var key=worker.keycaps[i];
            if(key.localPosition.y>.0194f) continue;
            var pad=i==8?new Vector3(-.04981f,-.05074f,0):
                new Vector3(i<4?.05874f:-.05874f,i%4==3?-.056716f:-.064716f,0);
            var tip=key.InverseTransformPoint(worker.fingers[i].TransformPoint(pad));
            if(Mathf.Abs(tip.x)<.5f && Mathf.Abs(tip.z)<.5f && Mathf.Abs(tip.y-.5f)<.06f)
                contacts|=1<<i;
        }
    }
    // Check the rendered finger links independently of the arm's target.
    static void CheckRelease(MainMenuManager menu)
    {
        var worker=menu.worker;
        var skin=worker.GetComponent<SkinnedMeshRenderer>();
        var mesh=skin.sharedMesh;
        var weights=mesh.boneWeights;
        var vertices=mesh.vertices;
        var bones=skin.bones;
        var bind=mesh.bindposes;
        var wake=menu.opening;
        float surface=wake.pad.TransformPoint(0,.5f,0).y;
        Require(Mathf.Abs(wake.PadTop.y-surface-WakeSequence.Travel)<.001f,"full release travel");
        for(int i=4;i<worker.fingers.Length;i++)
        {
            int bone=Array.IndexOf(bones,worker.fingers[i]);
            var pose=bones[bone].localToWorldMatrix*bind[bone];
            float gap=float.PositiveInfinity;
            for(int j=0;j<vertices.Length;j++)
                if(weights[j].boneIndex0==bone)
                    gap=Mathf.Min(gap,pose.MultiplyPoint3x4(vertices[j]).y-surface);
            if(i==4)
            {
                var tip=wake.pad.InverseTransformPoint(bones[bone].TransformPoint(IdleBehaviorController.IndexTip));
                Require(Mathf.Abs(tip.x)<.5f && Mathf.Abs(tip.z)<.5f && Mathf.Abs(gap)<.0005f,
                    "index stays on the depressed release");
            }
            else Require(gap>.01f,"finger "+i+" clears the release");
        }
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
            if(step==0 && Time.timeSinceLevelLoad<5.1f)
            {
                CheckWork(m);
                return;
            }
            if(step==0)
            {
                Require((contacts&15)!=0 && (contacts&240)!=0,"both hands contact moving keys");
                Require((contacts&256)!=0 && m.worker.keycaps[8].name=="Space","thumb presses space bar");
                Require(drift<.001f && mouseTravel>.05f,"anchored wrists and right hand tracks mouse");
                Require(TransferAudio.Current.KeyPresses>0,"key sounds during typing");
                Require(mousePressed && TransferAudio.Current.MouseClicks==1 &&
                    Mathf.Approximately(m.worker.mouseButton.localPosition.y,.025f),"one click and release on first mouse move");
                Require((glances&(glances-1))!=0,"visor checks distinct monitors");
                var skin=m.worker.GetComponent<SkinnedMeshRenderer>();
                var chassis=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Lab/Models/Worker03.fbx")
                    .GetComponentInChildren<MeshFilter>().sharedMesh;
                var materials=skin.sharedMaterials.Select(mat=>mat.name).ToArray();
                Require(skin.sharedMesh.vertexCount==chassis.vertexCount &&
                    skin.sharedMesh.subMeshCount==materials.Length &&
                    materials.Contains("Maintenance") && materials.Contains("Hardhat") &&
                    !materials.Contains("Calibration"),"maintenance uniform");
                var hat=skin.sharedMesh.GetTriangles(Array.IndexOf(materials,"Hardhat"));
                var head=m.worker.GetComponent<Animator>().GetBoneTransform(HumanBodyBones.Head);
                var bones=skin.bones;
                var weights=skin.sharedMesh.boneWeights;
                var vertices=skin.sharedMesh.vertices;
                var crown=hat.Where(i=>vertices[i].y>1.74f).ToArray();
                Require(crown.Length>0 && crown.All(i=>bones[weights[i].boneIndex0]==head),"hard hat follows the head");
                Require(m.opening.sleeper.sharedMaterials.Any(mat=>mat.name=="Calibration"),"pod keeps test markings");
                for(int id=4;id<=10;id++)
                {
                    var pod=GameObject.Find($"Control room/Pod {id:00}").transform;
                    float cabinet=pod.Find("Cabinet").GetComponent<Renderer>().bounds.min.z;
                    float socket=pod.Find("Socket").GetComponent<Renderer>().bounds.min.z;
                    Require(cabinet-socket>.005f,$"pod {id:00} socket clears the cabinet face");
                }
                var pane=GameObject.Find("Sealed observation glass").GetComponent<Renderer>();
                var sightline=m.opening.sleeper.bounds.center-head.position;
                Require(pane.enabled && pane.bounds.IntersectRay(new Ray(head.position,sightline),out float distance)
                    && distance<sightline.magnitude,"observation window separates worker and pod");
                Debug.Log("RIG vertices "+chassis.vertexCount+" sections "+chassis.subMeshCount);
                RelayChecks.Capture(m.view,"Control");
                var playLabel=m.play.GetComponent<ConsoleKey>().playLabel;
                var restColor=playLabel.color;
                Require(m.play.image.color.a==0 && restColor.a>0,"Play has no idle fill");
                var pointer=new PointerEventData(EventSystem.current){position=m.view.WorldToScreenPoint(m.play.transform.position)};
                ExecuteEvents.Execute(m.play.gameObject,pointer,ExecuteEvents.pointerEnterHandler);
                Require(m.play.image.color.a==1 && playLabel.color!=restColor,"Play hover reverses label and background");
                RelayChecks.Capture(m.view,"PlayHover");
                ExecuteEvents.Execute(m.play.gameObject,pointer,ExecuteEvents.pointerExitHandler);
                Require(m.play.image.color.a==0 && playLabel.color==restColor,"Play clears on exit");
                var axis=new AxisEventData(EventSystem.current);
                ExecuteEvents.Execute(m.play.gameObject,axis,ExecuteEvents.selectHandler);
                Require(m.play.image.color.a==0 && playLabel.fontStyle.HasFlag(TMPro.FontStyles.Underline),
                    "keyboard focus uses an underline");
                ExecuteEvents.Execute(m.play.gameObject,axis,ExecuteEvents.deselectHandler);
                Require(m.click && m.focus && m.travel && m.opening.machinery && m.opening.score &&
                    m.opening.transmission && m.opening.press && m.opening.rebound && m.opening.visorOnline,
                    "menu, transmission and visor audio");
                var beds=Object.FindObjectsByType<AudioSource>().Where(a=>a.loop).ToArray();
                Require(beds.Length==3 && beds.All(a=>a.clip && !a.playOnAwake && a.outputAudioMixerGroup) &&
                    beds.Select(a=>a.clip.name).OrderBy(n=>n).SequenceEqual(new[]{"Facility","InsideGlass","Ventilation"}),
                    "three routed control room layers");
                Click(m.view,m.worker.transform.position+Vector3.up);
                since=Time.timeAsDouble;
                step++;
            }
            else if(step==1 && elapsed>1.05)
            {
                var rig=m.worker.GetComponent<Animator>();
                RelayChecks.Capture(m.view,"Greeting");
                Require(m.worker.keycaps.All(k=>Mathf.Approximately(k.localPosition.y,.024f)),"all keys released for greeting");
                Require(Vector3.Dot(m.worker.seat.forward,Vector3.back)>.95f &&
                    rig.GetBoneTransform(HumanBodyBones.Hips).position.y<.6f,"worker swivels while seated");
                step++;
            }
            else if(step==2 && elapsed>3.9)
            {
                Require(Mathf.Abs(Mathf.DeltaAngle(m.worker.seat.eulerAngles.y,IdleBehaviorController.DeskAngle))<1,"returns to desk");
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
            {
                var wake=m.opening;
                if(shot==2) Require(!wake.selection.enabled && wake.confirmation.intensity==0 &&
                    wake.pad.GetComponent<Renderer>().sharedMaterial!=wake.accepted,"no override before contact");
                if(shot==3)
                {
                    CheckRelease(m);
                    Require(wake.confirmation.intensity>0 && wake.pad.GetComponent<Renderer>().sharedMaterial==wake.accepted &&
                        wake.status.text.Contains("OVERRIDE ACCEPTED"),"override lights on contact");
                }
                if(shot==4)
                {
                    var finger=m.worker.fingers[4].TransformPoint(IdleBehaviorController.IndexTip);
                    float travel=wake.PadTop.y-wake.pad.TransformPoint(0,.5f,0).y;
                    Require(wake.selection.enabled && wake.confirmation.intensity>0 && wake.status.text.Contains("P7-KESTREL") &&
                        wake.line.text.Contains("Kestrel") &&
                        Mathf.Abs(travel)<.001f && finger.y>wake.PadTop.y+.04f,"release returns after selecting Pod 07");
                }
                if(shot==7) Require(!wake.sleeper.sharedMaterials.Contains(wake.live),"visor is dark before startup");
                if(shot==8) Require(wake.sleeper.sharedMaterials.Contains(wake.live) &&
                    wake.latches.All(b=>Mathf.Abs(b.localPosition.x)>.89f) &&
                    Quaternion.Angle(wake.head.localRotation,Quaternion.identity)<3,
                    "prototype wakes and bolts retract");
                if(shot==8) Require(wake.sender.text=="" && wake.line.text=="",
                    "startup leaves the visor close-up free of captions");
                if(shot==9) Require(wake.sender.text.Contains("W-03") && wake.line.text.Contains("tested"),
                    "W-03 resumes after the motor settles");
                if(shot==10) Require(wake.doors.All(d=>Mathf.Abs(d.localPosition.x)>.96f),"Pod 07 opens");
                if(shot==12) Require(wake.feedStatus.isActiveAndEnabled && wake.feedStatus.text.Contains("LOOP ACTIVE") &&
                    m.worker.feedLabel.text==IdleBehaviorController.FeedLabels[2],"pod camera loop");
                RelayChecks.Capture(m.view,"Shot"+shot++);
            }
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
