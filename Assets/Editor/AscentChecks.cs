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
    static int stage,step,frame,shot;
    static bool receivedThroughOpenDoors;
    static readonly bool record=Environment.GetCommandLineArgs().Contains("-roomPreview");
    static float wait;
    static bool failed;
    static Camera lens;
    static Rigidbody body;
    static PlayerUpgradeData data;
    static EndScreen end;
    static RenderTexture target;
    static readonly Vector3[] probes={new(.3f,1,15),new(-.95f,1,27),new(-1,1,40),new(0,1,57)};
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
                if(stage==0){step=20;wait=Time.unscaledTime+.25f;return;}
                step=5;
            }
            if(step==20)
            {
                Shot("Move");
                Crossings();
                Place(probes[0]);step=1;return;
            }
            if(step<=4)
            {
                Shot("Lesson"+step);
                if(++step<=4) { Place(probes[step-1]);return; }
                // The old first pit is now a walkable practice lane.
                Place(new(-1,.26f,48));step=21;return;
            }
            if(step==21)
            {
                if(Mathf.Abs(body.position.y-.22f)>.12f || body.position.z<InductionRoute.Practice)
                    throw new Exception("Missed first wall did not land on the recovery lane");
                Place(new(0,-1.23f,72));step=5;return;
            }
            if(step==5)
            {
                if(stage==0 && Vector3.Distance(body.position,InductionRoute.Retry(72))>.32f)
                    throw new Exception("Missed second wall did not return to crossover");
                if(stage==3)
                {
                    if(data.maxIgnitionAmount!=1 || Object.FindAnyObjectByType<IgnitionAbilityPickup>())
                        throw new Exception("Incorrect Ignition progression");
                    step=8;
                }
                else
                {
                    station=stage==0?Object.FindAnyObjectByType<AbilityPickup>().transform.position:
                        stage==2?Object.FindAnyObjectByType<PsylinkAbilityPickup>().transform.position:
                        Object.FindAnyObjectByType<IgnitionAbilityPickup>().transform.position;
                    Debug.Log("Pickup "+stage+" "+station);
                    var dock=Object.FindAnyObjectByType<EquipmentDock>();
                    foreach(var id in new[]{"Capacitors","LinkMeter","ThermalPlate","IgniterTip"})
                    {
                        var inserts=Object.FindObjectsByType<MeshRenderer>().Where(r=>r.name==id).ToArray();
                        if(inserts.Length!=(id=="ThermalPlate"?3:1) || inserts.Any(r=>!r.enabled))
                            throw new Exception("Missing factory hardware "+id);
                        if(stage==0) foreach(var part in inserts)
                        {
                            var props=new MaterialPropertyBlock();
                            part.GetPropertyBlock(props);
                            if(props.GetVector("_Cells")!=Vector4.zero) throw new Exception("Charged before pickup "+id);
                        }
                    }
                    Debug.Log("PASS installed hardware "+stage);
                    if(record)
                    {
                        var look=Object.FindAnyObjectByType<PlayerLook>();
                        typeof(PlayerLook).GetField("yRotation",BindingFlags.Instance|BindingFlags.NonPublic)
                            .SetValue(look,dock.transform.eulerAngles.y);
                        Time.captureFramerate=30;
                        shot=0;
                        Place(dock.transform.position-dock.transform.forward*11.15f+Vector3.up*1.02f);
                        wait=Time.unscaledTime+.65f;
                        step=15;return;
                    }
                    Place(dock.transform.position-dock.transform.forward*3.9f+Vector3.up*1.02f);
                    wait=Time.unscaledTime+.75f;
                    step=6;return;
                }
            }
            if(step==15)
            {
                // A staged approach through the active player camera. Hold
                // short of the trigger, then move into it at the end.
                var dock=Object.FindAnyObjectByType<EquipmentDock>();
                if(stage==2 && shot>=128)
                {
                    var projection=GameObject.Find("Psylink field/LabPsylink(Clone)");
                    if(receivedThroughOpenDoors && projection)
                    {
                        var palm=GameObject.Find("PsySocket(Clone)").transform;
                        if(Vector3.Distance(projection.transform.position,palm.TransformPoint(0,0,.008f))>.003f)
                            throw new Exception("Psylink ejected without a target after pickup");
                    }
                    var reception=GameObject.Find("Module reception");
                    if(reception && reception.GetComponentInChildren<MeshFilter>() &&
                       GameObject.Find("PsySocket(Clone)") is GameObject socket)
                    {
                        var model=reception.GetComponentsInChildren<MeshRenderer>()
                            .FirstOrDefault(m=>m.name.StartsWith("LabPsylink"));
                        if(model)
                        {
                            if(projection)
                                throw new Exception("Duplicate Psylink during intake");
                            var inlet=socket.transform.TransformPoint(0,0,.008f);
                            if(Vector3.Distance(model.bounds.center,inlet)<.025f)
                            {
                                foreach(var door in new[]{"Distal","Proximal"})
                                    if(Quaternion.Angle(socket.transform.Find(door).localRotation,Quaternion.identity)<90)
                                        throw new Exception("Psylink entered closed compartment");
                                receivedThroughOpenDoors=true;
                            }
                        }
                    }
                }
                Shot($"Issue{stage}_{shot:D3}");
                ++shot;
                float depth=Mathf.SmoothStep(11.15f,2.91f,shot/118f);
                var look=Object.FindAnyObjectByType<PlayerLook>();
                float glance=Mathf.SmoothStep(0,1,Mathf.InverseLerp(41,70,shot))*(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(79,110,shot)));
                typeof(PlayerLook).GetField("yRotation",BindingFlags.Instance|BindingFlags.NonPublic)
                    .SetValue(look,dock.transform.eulerAngles.y+glance*(stage==1?53:58));
                if(shot>=128) depth=Mathf.SmoothStep(2.91f,2.02f,(shot-128)/17f);
                float ramp=stage==0?Mathf.Clamp01((depth-5.85f)/6.5f)*1.63f:0;
                body.position=dock.transform.position-dock.transform.forward*depth+Vector3.up*(1.02f-ramp);
                body.linearVelocity=Vector3.zero;
                if(shot==123 && dock.indicator.text!="READY") throw new Exception("Presentation failed");
                if(shot==202)
                {
                    if(stage==2)
                    {
                        if(!receivedThroughOpenDoors) throw new Exception("Missing Psylink intake");
                        var palm=GameObject.Find("PsySocket(Clone)").transform;
                        foreach(var door in new[]{"Distal","Proximal"})
                            if(Quaternion.Angle(palm.Find(door).localRotation,Quaternion.identity)>1)
                                throw new Exception("Psylink compartment left open after pickup");
                        Debug.Log("PASS Psylink seated, both covers closed without ejecting");
                    }
                    Time.captureFramerate=0;
                    step=7;
                }
                return;
            }
            if(step==6)
            {
                var dock=Object.FindAnyObjectByType<EquipmentDock>();
                if(dock.indicator.text!="READY") throw new Exception("Room not open "+stage+" "+dock.indicator.text+" "+body.position);
                var tool=dock.Instrument;
                float length=tool.GetComponent<MeshFilter>().sharedMesh.bounds.size.y*tool.lossyScale.y;
                float expected=stage==0?.365f:stage==1?.341f:.1122f;
                if(Mathf.Abs(length-expected)>.002f || !tool.gameObject.activeInHierarchy)
                    throw new Exception("Wrong instrument scale "+length);
                Debug.Log($"PASS instrument {stage} size {length:F4} m");
                // The room's collision must not seal the approach, warp lane
                // or link wall. Probe body clearance excluding floor contact.
                void Clear(Vector3 p)
                {
                    foreach(var hit in Physics.OverlapCapsule(p+Vector3.up*.54f,p+Vector3.up*1.46f,.43f,
                        ~0,QueryTriggerInteraction.Ignore))
                        if(hit.transform.IsChildOf(dock.transform))
                            throw new Exception("Blocked lane at "+p+" by "+hit.name);
                }
                // Include existing environment collisions ahead of the new
                // partition, particularly the support columns in Magnetics.
                if(stage==2)
                {
                    var p=dock.transform.position-dock.transform.forward*11.15f;
                    if(Physics.CapsuleCast(p+Vector3.up*.56f,p+Vector3.up*1.46f,.44f,dock.transform.forward,
                        out var obstruction,5.8f,~0,QueryTriggerInteraction.Ignore))
                        throw new Exception("Blocked Magnetics entrance "+obstruction.collider.name);
                }
                for(int i=0;i<41;i++)
                    Clear(dock.transform.position-dock.transform.forward*(1.75f+i*.17f));
                for(int i=0;i<12;i++)
                {
                    if(stage==0) Clear(new(-.82f,-32.16f,84-i*.3f));
                    if(stage==1) Clear(new(-25.4f+i*.3f,.08f,16.05f));
                    if(stage==2) Clear(new(27,-18,104+i*.36f));
                }
                Debug.Log("PASS approach and exit clearance "+stage);
                var savedPosition=lens.transform.position;
                var savedRotation=lens.transform.rotation;
                lens.transform.SetPositionAndRotation(dock.transform.position+Vector3.up*1.62f-dock.transform.forward*3.9f,dock.transform.rotation);
                Shot("Pod"+stage);
                lens.transform.position=dock.transform.position+Vector3.up*1.62f-dock.transform.forward*2.75f;
                Shot("Bay"+stage);
                lens.transform.SetPositionAndRotation(savedPosition,savedRotation);
                Place(station-dock.transform.forward*.35f);step++;return;
            }
            if(step==7)
            {
                if(Object.FindAnyObjectByType<EquipmentDock>().indicator.text!="ISSUED")
                    throw new Exception("Room did not dispense "+stage);
                var dock=Object.FindAnyObjectByType<EquipmentDock>();
                var rotation=lens.transform.rotation;
                lens.transform.rotation=dock.transform.rotation;
                Shot("Receive"+stage);
                lens.transform.rotation=rotation;
                if(stage==1 && !record)
                {
                    var first=Object.FindAnyObjectByType<IgnitionThrowable>();
                    if(data.maxIgnitionAmount!=1 || !GameObject.Find("Module reception"))
                        throw new Exception("Ignition was not issued during the animation");
                    var input=typeof(IgnitionThrowable).GetMethod("HandleInput",BindingFlags.Instance|BindingFlags.NonPublic);
                    input.Invoke(first,new object[]{true,false});
                    step=16;wait=Time.unscaledTime+.3f;return;
                }
                step=stage==1?11:8;wait=Time.unscaledTime+1f;return;
            }
            if(step>=16 && step<=19)
            {
                var fire=Object.FindAnyObjectByType<IgnitionThrowable>();
                if(fire.Charging!=(step<19) || GameObject.Find("Module reception"))
                    throw new Exception("Cast failed to take priority over issue");
                var plates=Object.FindObjectsByType<MeshRenderer>().Where(r=>r.name=="ThermalPlate")
                    .OrderByDescending(r=>r.transform.parent.name).ToArray();
                int count=step==19?0:step-15;
                var block=new MaterialPropertyBlock();
                for(int i=0;i<4;i++)
                {
                    var part=i==3?Object.FindObjectsByType<MeshRenderer>().Single(r=>r.name=="IgniterTip"):plates[i];
                    part.GetPropertyBlock(block);
                    if(!part.enabled || block.GetVector("_Cells").x!=(count>(i%3)?1:0))
                        throw new Exception("Thermal cell mismatch "+count+" at "+i);
                }
                Debug.Log("PASS tip-first charge "+count);
                if(step==19)
                {
                    fire.CancelPreparation();
                    data.maxIgnitionAmount=fire.ignitionAmount=1;
                    step=11;wait=Time.unscaledTime+.6f;return;
                }
                Shot("Cell"+count);
                data.maxIgnitionAmount=3;
                fire.ignitionAmount=count==3?0:count+1;
                step++;wait=Time.unscaledTime+.215f;return;
            }
            if(step==11)
            {
                if(data.maxIgnitionAmount!=1) throw new Exception("No cutter in Cultivation");
                Place(new(-25.4f,1.11f,16.05f));
                step=12;return;
            }
            if(step==12)
            {
                lens.transform.rotation=Quaternion.Euler(0,90,0);
                Shot("Roots");
                Debug.Log($"Cutter aim {body.position} {lens.transform.position} {lens.transform.forward}");
                var fire=Object.FindAnyObjectByType<IgnitionThrowable>();
                // Route a quick click through the live hand, charge and launch checks.
                var handle=typeof(IgnitionThrowable).GetMethod("HandleInput",BindingFlags.Instance|BindingFlags.NonPublic);
                handle.Invoke(fire,new object[]{true,true});
                if(fire.ignitionAmount!=0) throw new Exception("Ignition did not launch");
                step++;wait=Time.unscaledTime+.52f;return;
            }
            if(step==13)
            {
                if(!Object.FindAnyObjectByType<IgnitionBurn>()) throw new Exception("Roots failed to ignite");
                lens.transform.rotation=Quaternion.Euler(0,90,0);
                Shot("Burn");
                step++;wait=Time.unscaledTime+2.32f;return;
            }
            if(step==14)
            {
                if(GameObject.Find("Root tangle")) throw new Exception("Lane still blocked");
                Debug.Log("PASS Cultivation root burn");
                step=8;
            }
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
        if(!Physics.Raycast(new Vector3(0,-30,94),Vector3.down,out var approach,5,LayerMask.GetMask("Ground")) ||
            Mathf.Abs(approach.point.y+33.79f)>.04f) throw new Exception("Ramp foot not on shaft floor");
        for(int i=0;i<=20;i++)
        {
            float z=94-i*.5f;
            float expected=Mathf.Lerp(-32.16f,-33.79f,(z-87.5f)/6.5f);
            if(!Physics.Raycast(new Vector3(0,-30,z),Vector3.down,out var tread,5,LayerMask.GetMask("Ground")) ||
                Mathf.Abs(tread.point.y-expected)>.04f) throw new Exception("Broken approach at "+z);
        }
        Debug.Log("PASS shaft ramp to chamber");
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
                float startZ=side==0?18:side<0?46.4f:67.4f;
                float finishZ=side==0?InductionRoute.Landing:side<0?InductionRoute.Crossing:InductionRoute.Catch;
                body.position=new Vector3(side==0?0:side<0?-3.44f:2.29f,1.02f,startZ);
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
                if(wall.ContactSide!=0 || body.position.z<finishZ || body.position.y<(side>0?.55f:.85f) || body.position.y>1.16f || (side!=0 && ticks<35)) throw new Exception("Cannot ride lane "+side);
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
