using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object=UnityEngine.Object;

[InitializeOnLoad]
public static class AscentChecks
{
    const string Key="Transfer.checkJourney";
    static int stage,step,frame;
    static float wait;
    static bool failed;
    static Camera lens;
    static Rigidbody body;
    static PlayerUpgradeData data;
    static EndScreen end;
    static RenderTexture target;
    static readonly Vector3[] probes={new(.3f,1,11),new(.95f,1.12f,22),new(0,1,36),new(0,.91f,57)};
    static AscentChecks()
    {
        if(!Application.isBatchMode || !SessionState.GetBool(Key,false)) return;
        EditorApplication.update+=Step;
        ShaderUtil.allowAsyncCompilation=false;
        Application.logMessageReceived+=(m,s,t)=>{if(t==LogType.Error || t==LogType.Exception || t==LogType.Assert) failed=true;};
    }
    public static void Run()
    {
        if(!Application.isBatchMode) throw new Exception("Batch only");
        SessionState.SetBool(Key,true);
        EditorSceneManager.OpenScene("Assets/Scenes/Owen/IntroSequence.unity");
        EditorApplication.delayCall+=EditorApplication.EnterPlaymode;
    }
    static void Shot(string name)
    {
        var previous=RenderTexture.active;
        Canvas.ForceUpdateCanvases();
        lens.Render(); RenderTexture.active=target;
        var img=new Texture2D(target.width,target.height,TextureFormat.RGB24,false);
        img.ReadPixels(new Rect(0,0,target.width,target.height),0,0);
        File.WriteAllBytes("Logs/"+name+".png",img.EncodeToPNG());
        RenderTexture.active=previous;
        Object.Destroy(img);
    }
    static void Place(Vector3 p)
    {
        body.position=p;
        body.linearVelocity=Vector3.zero;
        wait=Time.unscaledTime+.33f;
    }
    static Vector3 station;
    static float start;
    static int balance;
    static void Step()
    {
        if(!EditorApplication.isPlaying || Time.timeSinceLevelLoad<1 || Time.frameCount==frame) return;
        frame=Time.frameCount;
        try
        {
            if(Time.unscaledTime<wait) return;
            if(Time.unscaledTime-start>32 && step!=0) throw new Exception("Stalled at "+stage+" / "+step);
            if(step==0)
            {
                if(CampaignFloors.Number(SceneManager.GetActiveScene().name)!=stage) throw new Exception("Incorrect destination");
                start=Time.unscaledTime;
                var tool=Object.FindAnyObjectByType<TransferThrowable>();
                body=tool.GetComponent<Rigidbody>();
                lens=tool.cam.GetComponent<Camera>();
                end=Object.FindAnyObjectByType<EndScreen>();
                data=(PlayerUpgradeData)new SerializedObject(tool).FindProperty("upgradeData").objectReferenceValue;
                balance=data.batteries;
                target=RenderTexture.GetTemporary(1280,720,24);
                lens.targetTexture=target;
                foreach(var c in Object.FindObjectsByType<Canvas>())
                    if(c.isRootCanvas && c.renderMode==RenderMode.ScreenSpaceOverlay){
                        c.renderMode=RenderMode.ScreenSpaceCamera;c.worldCamera=lens;c.planeDistance=lens.nearClipPlane+.02f;
                    }
                foreach(var m in Object.FindObjectsByType<ManageTimer>())Debug.Log($"GATE {m.name} {m.transform.position}");
                if(stage==0){Crossings();Place(probes[0]);step=1;return;}
                step=5;
            }
            if(step<=4)
            {
                Shot("Lesson"+step);
                if(++step<=4) { Place(probes[step-1]);return; }
                Place(new(-1,-1.23f,48));return;
            }
            if(step==5)
            {
                if(stage==0 && body.position.z>40) throw new Exception("Did not return to launch");
                if(stage==1) step=8;
                else
                {
                    station=stage==0?Object.FindAnyObjectByType<AbilityPickup>().transform.position:
                        stage==2?Object.FindAnyObjectByType<PsylinkAbilityPickup>().transform.position:
                        Object.FindAnyObjectByType<IgnitionAbilityPickup>().transform.position;
                    Debug.Log("Pickup "+stage+" "+station);
                    Place(station-Vector3.forward*3.6f);
                    step=6;return;
                }
            }
            if(step==6){Shot("Pod"+stage);Place(station);step++;return;}
            if(step==7){Shot("Receive"+stage);step++;wait=Time.unscaledTime+1f;return;}
            if(step==8)
            {
                var finish=Object.FindObjectsByType<ManageTimer>().Single(m=>!new SerializedObject(m).FindProperty("start").boolValue &&
                    !new SerializedObject(m).FindProperty("closeDoorOnly").boolValue);
                var timer=(Timer)new SerializedObject(end).FindProperty("timer").objectReferenceValue;
                typeof(Timer).GetProperty("currentTime").SetValue(timer,26.31f);
                Place(finish.GetComponent<Collider>().bounds.center);
                step++;return;
            }
            if(step==9)
            {
                if(!end.levelComplete)throw new Exception("Missed finish "+stage);
                if(!end.animationDone){wait=Time.unscaledTime+.18f;return;}
                if(step==9){step=10;wait=Time.unscaledTime+.3f;return;}
            }
            if(step==10)
            {
                Shot("Lift"+stage);
                int earned=stage==2?3:2;
                if(data.batteries!=balance+earned || CampaignFloors.Credit(data,stage,earned)!=0)
                    throw new Exception("Credit error "+stage+" "+data.batteries+" / "+balance);
                Debug.Log($"PASS lift {stage} with {earned} batteries, total {data.batteries}");
                lens.targetTexture=null;
                RenderTexture.ReleaseTemporary(target);
                var next=(Button)typeof(EndScreen).GetField("next",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(end);
                if(++stage==4)
                {
                    if(!next.interactable || data.batteries!=9)throw new Exception("Final balance "+data.batteries);
                    Finish();return;
                }
                step=0;wait=0;
                next.onClick.Invoke();
            }
        }
        catch(Exception e){Debug.LogException(e);failed=true;Finish();}
    }
    // Check takeoffs at normal run speed in the actual hall. Use the live
    // collision scene and movement forces with scripted input between ticks.
    static void Crossings()
    {
        var m=body.GetComponent<PlayerMovement>();
        var wall=body.GetComponent<WallRun>();
        var sim=Physics.simulationMode;
        var flags=BindingFlags.Instance|BindingFlags.NonPublic;
        void RunMethod(object obj,string name)=>obj.GetType().GetMethod(name,flags).Invoke(obj,null);
        void Flag(string name,object value)=>typeof(PlayerMovement).GetProperty(name).SetValue(m,value);
        Physics.simulationMode=SimulationMode.Script;
        try
        {
            foreach(int side in new[]{0,-1,1})
            {
                float startZ=side==0?16:side<0?42.4f:64.1f;
                float finishZ=side==0?20:side<0?55.22f:78.2f;
                body.position=new Vector3(side==0?.7f:side*2.29f,side>0?.93f:1.02f,startZ);
                body.linearVelocity=Vector3.forward*8.75f;
                Physics.SyncTransforms();
                Flag("verticalMovement",1f);
                Flag("horizontalMovement",0f);
                Flag("isGrounded",false);
                typeof(PlayerMovement).GetField("moveDir",flags).SetValue(m,Vector3.forward);
                m.gravityMultiplier=0;
                RunMethod(m,"Jump");
                int ticks=0;
                for(int i=0;i<140 && body.position.y>-.8f;i++)
                {
                    typeof(WallRun).GetMethod("StepContact",flags).Invoke(wall,new object[]{.02f});
                    if(wall.ContactSide==side && side!=0) ticks++;
                    m.moveSpeed=wall.ContactSide==0?5:9;
                    RunMethod(m,"ControlDrag");
                    RunMethod(m,"MovePlayer");
                    RunMethod(wall,"FixedUpdate");
                    Physics.Simulate(.02f);
                    if(body.position.z>finishZ && body.linearVelocity.y>=-.05f && body.position.y<1.16f) break;
                }
                Debug.Log($"CROSS {side} {body.position} ticks {ticks}");
                if(wall.ContactSide!=0 || body.position.z<finishZ || body.position.y<.85f || body.position.y>1.16f || (side!=0 && ticks<35)) throw new Exception("Cannot ride lane "+side);
                wall.LeaveWall();
            }
        }
        finally { Physics.simulationMode=sim; }
    }
    static void Finish()
    {
        SessionState.EraseBool(Key);
        EditorApplication.update-=Step;
        Debug.Log(failed?"Journey failed":"PASS journey");
        EditorApplication.Exit(failed?1:0);
    }
}
