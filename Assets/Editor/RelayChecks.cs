using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using System.Linq;
using System;
using Object = UnityEngine.Object;

// Batch entry point: -batchmode -executeMethod RelayChecks.Run (omit -quit).
[InitializeOnLoad]
public static class RelayChecks
{
    const string Key = "Transfer.RelayChecks";
    static int step;
    static bool fire;
    static double since;
    static bool failed;
    static Gamepad pad;
    static void SelectUpgrades()
    {
        InputSystem.QueueStateEvent(pad,new GamepadState().WithButton(GamepadButton.Select));
        since=Time.realtimeSinceStartupAsDouble;
    }
    static RelayChecks()
    {
        if (!Application.isBatchMode || !SessionState.GetBool(Key, false)) return;
        ShaderUtil.allowAsyncCompilation = false;
        EditorApplication.update += Tick;
        Application.logMessageReceived += Log;
    }

    public static void Run()
    {
        foreach (var entry in EditorBuildSettings.scenes.Where(s=>s.enabled))
        {
            var scene = EditorSceneManager.OpenScene(entry.path);
            var objects = scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<Transform>(true));
            foreach (var t in objects)
                if (GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject)>0)
                    throw new Exception("Missing script: "+entry.path+" "+t.name);
        }
        EditorSceneManager.OpenScene("Assets/Lab/Relay07.unity");
        SessionState.SetBool(Key,true);
        EditorApplication.delayCall += EditorApplication.EnterPlaymode;
    }

    public static void Interface()
    {
        WristBuilder.Build();
        Run();
    }

    static void CheckDials(params string[] expected)
    {
        var dials=Object.FindObjectsByType<AbilityDial>().OrderBy(d=>d.transform.GetSiblingIndex()).ToArray();
        Require(dials.Length>0 && !dials[0].transform.parent.parent.Find("Charge"),
            "no battery balance on the gameplay HUD");
        Require(dials.Length==expected.Length && dials.All(d=>
            d.transform.Find("Icon").GetComponent<UnityEngine.UI.RawImage>().texture &&
            d.canvasRenderer.GetMesh()?.vertexCount>0) &&
            dials.Select(d=>d.name+" "+d.transform.Find("Count").GetComponent<TMPro.TMP_Text>().text)
                .SequenceEqual(expected),"HUD icons and counters: "+string.Join(", ",expected));
    }

    static void Screen(Camera camera,string label)
    {
        var layers=Object.FindObjectsByType<Canvas>().Where(c=>c.isRootCanvas &&
            c.renderMode==RenderMode.ScreenSpaceOverlay).ToArray();
        // Batch mode has no overlay framebuffer. Composite the same canvases on
        // a pixel-matched orthographic camera, including the shader UV channels.
        var scene=RenderTexture.GetTemporary(1440,900,24);
        camera.targetTexture=scene;
        camera.Render();
        camera.targetTexture=null;
        var ui=new GameObject("Overlay capture").AddComponent<Camera>();
        ui.enabled=false;
        ui.orthographic=true;
        ui.orthographicSize=450;
        ui.transform.position=new(0,1000,0);
        ui.cullingMask=1<<5;
        ui.targetTexture=RenderTexture.GetTemporary(1440,900,24);
        var bg=GameObject.CreatePrimitive(PrimitiveType.Quad);
        bg.layer=5;
        bg.transform.position=ui.transform.position+Vector3.forward*8;
        bg.transform.localScale=new(1440,900,1);
        var mat=new Material(Shader.Find("Universal Render Pipeline/Unlit"));
        mat.SetTexture("_BaseMap",scene);
        bg.GetComponent<MeshRenderer>().sharedMaterial=mat;
        var originalLayers=layers.Select(c=>c.gameObject.layer).ToArray();
        foreach(var c in layers)
        {
            c.gameObject.layer=5;
            foreach(var graphic in c.GetComponentsInChildren<UnityEngine.UI.Graphic>(true))
                graphic.gameObject.layer=5;
            c.renderMode=RenderMode.ScreenSpaceCamera;
            c.worldCamera=ui;
            c.planeDistance=2;
        }
        Canvas.ForceUpdateCanvases();
        Object.FindAnyObjectByType<WristDisplay>().Layout();
        Canvas.ForceUpdateCanvases();
        Capture(ui,label);
        for(int i=0;i<layers.Length;i++)
        {
            layers[i].renderMode=RenderMode.ScreenSpaceOverlay;
            layers[i].gameObject.layer=originalLayers[i];
        }
        var blank=ui.targetTexture;
        ui.targetTexture=null;
        RenderTexture.ReleaseTemporary(blank);
        RenderTexture.ReleaseTemporary(scene);
        Object.Destroy(bg);
        Object.Destroy(mat);
        Object.Destroy(ui.gameObject);
    }

    public static void RebuildAndRun()
    {
        RelayBuilder.Generate();
        Run();
    }

    static void Log(string message, string trace, LogType type)
    {
        if (type == LogType.Exception || type == LogType.Error || type == LogType.Assert)
        {
            failed = true;
            System.IO.File.AppendAllText("Logs/RelayErrors.txt",message+"\n");
        }
    }

    static void Require(bool condition, string text)
    {
        if (!condition) throw new Exception("FAIL "+text);
        Debug.Log("PASS " + text);
    }

    public static void Capture(Camera camera,string name)
    {
        if(SystemInfo.graphicsDeviceType==UnityEngine.Rendering.GraphicsDeviceType.Null) return;
        var rt = RenderTexture.GetTemporary(1440,900,24);
        var active = RenderTexture.active;
        var old = camera.targetTexture;
        camera.targetTexture = rt;
        camera.Render();
        RenderTexture.active = rt;
        var image = new Texture2D(1440,900,TextureFormat.RGB24,false);
        image.ReadPixels(new Rect(0,0,1440,900),0,0);
        image.Apply();
        System.IO.File.WriteAllBytes("Logs/"+name+".png",image.EncodeToPNG());
        camera.targetTexture = old;
        RenderTexture.active = active;
        RenderTexture.ReleaseTemporary(rt);
        Object.Destroy(image);
    }

    static void Tick()
    {
        if (!EditorApplication.isPlaying || Time.timeSinceLevelLoad < 1 || EditorApplication.isPaused) return;
        try
        {
            if (Time.time > 60) throw new Exception("Timeout");
            if (step == 8 || step==81 || step==82 || step==83)
            {
                var menu = Object.FindAnyObjectByType<MainMenuManager>();
                if (step==8)
                {
                    Require(menu, "main menu opens");
                    menu.play.onClick.Invoke();
                    step=81;
                }
                else if(step==81 && menu.Docked)
                {
                    menu.GoToIdleScreen();
                    step=82;
                }
                else if(step==82 && menu.home.interactable)
                {
                    Require(menu.play.IsInteractable(),"return to home");
                    menu.play.onClick.Invoke();
                    step=83;
                }
                else if(step==83 && menu.Docked)
                {
                    for (int i=0; i<4; i++) menu.next.onClick.Invoke();
                    menu.start.onClick.Invoke();
                    step=9;
                }
                return;
            }
            if(step==9 && SceneManager.GetActiveScene().name=="MainMenu") return;
            var trial = Object.FindAnyObjectByType<RelayTrial>();
            var body = trial.runner;
            var tool = trial.transfer;
            if (step == 0)
            {
                var foley=body.GetComponent<LabFoley>();
                var clips=Resources.LoadAll<AudioClip>("Foley");
                Require(clips.Length==40 && clips.All(c=>c.channels==2 && c.length>.6f && c.samples>0),"stereo chamber bank");
                Require(foley.Played==0,"quiet before movement");
                var rest=body.linearVelocity;
                body.linearVelocity=Vector3.forward*4;
                foley.Stride(true,false,false,false,true);
                Require(foley.Has(LabFoley.Cue.Walk),"walking footfall");
                Require(foley.Hall,"open relay bay uses longer reflections");
                foley.Stride(true,false,false,false,false);
                body.linearVelocity=Vector3.forward*11;
                foley.Stride(true,true,false,false,true);
                Require(foley.Has(LabFoley.Cue.Run),"sprint footfall");
                int count=foley.Played;
                foley.Stride(true,true,true,false,true);
                Require(foley.Played==count,"no footsteps under slide");
                LabFoley.Emit(LabFoley.Cue.Slide);
                Require(foley.LastCue==LabFoley.Cue.Slide,"slide cue");
                body.linearVelocity=rest;
                Require(body.position.y > .8f && body.position.y < 1.3f,"player grounded");
                Require(tool.transferAmount==0 && !tool.VisibleBlade && trial.loadout.maxPsylinkAmount==0 &&
                        trial.loadout.maxIgnitionAmount==0,"empty hands at spawn");
                body.GetComponent<IgnitionThrowable>().CancelPreparation();
                tool.SendMessage("OnThrowEnded",default(InputAction.CallbackContext));
                Require(!tool.HasActiveTransfer,"no unearned throw");
                Screen(tool.cam.GetComponent<Camera>(),"NoTools");
                CheckDials("Slow 1.0s");
                Capture(tool.cam.GetComponent<Camera>(),"LabEntry");
                pad=InputSystem.AddDevice<Gamepad>();
                since=Time.realtimeSinceStartupAsDouble;
                step=58;
            }
            else if(step==58 && Time.realtimeSinceStartupAsDouble-since>.18)
            {
                SelectUpgrades();
                step=59;
            }
            else if(step==59 && Time.realtimeSinceStartupAsDouble-since>.8)
            {
                InputSystem.QueueStateEvent(pad,new GamepadState());
                var ui=Object.FindAnyObjectByType<UpgradeManagerUI>();
                var display=ui.GetComponent<WristDisplay>();
                var second=display.FirstUpgrade;
                Require(ui.isOpen && second && second.IsInteractable() &&
                    second.transform.parent.parent.GetComponentsInChildren<UpgradeNode>().Length==3 &&
                    !second.navigation.selectOnRight,"only slow motion before pickups");
                var events=UnityEngine.EventSystems.EventSystem.current;
                var pointer=new UnityEngine.EventSystems.PointerEventData(events) {
                    position=second.transform.position
                };
                var hits=new System.Collections.Generic.List<UnityEngine.EventSystems.RaycastResult>();
                events.RaycastAll(pointer,hits);
                Require(hits.Count>0 && hits[0].gameObject==second.gameObject,"upgrade pointer hit");
                var third=(UpgradeNode)second.navigation.selectOnDown;
                third.OnPointerEnter(pointer);
                Require(events.currentSelectedGameObject==third.gameObject,"mouse tier selection");
                since=Time.realtimeSinceStartupAsDouble;
                step=60;
            }
            else if(step==60 && Time.realtimeSinceStartupAsDouble-since>.22)
            {
                var ui=Object.FindAnyObjectByType<UpgradeManagerUI>();
                var third=ui.GetComponent<WristDisplay>().FirstUpgrade.navigation.selectOnDown;
                Screen(tool.cam.GetComponent<Camera>(),"UpgradesStart");
                var close=(UnityEngine.UI.Button)third.navigation.selectOnDown;
                close.onClick.Invoke();
                Require(!ui.isOpen && Time.timeScale==1,"close button resumes");
                body.position=new(0,1.04f,9.6f);
                since=Time.timeAsDouble;step=41;
            }
            else if(step==41 && Time.timeAsDouble-since>.58)
            {
                Require(tool.Available && !tool.VisibleBlade && tool.transferAmount==1 && trial.loadout.maxPsylinkAmount==0,"collect Transfer");
                Capture(tool.cam.GetComponent<Camera>(),"Botany");
                SelectUpgrades();
                step=61;
            }
            else if(step==42 && Time.timeAsDouble-since>.48)
            {
                Require(trial.loadout.maxPsylinkAmount==1 && trial.loadout.maxIgnitionAmount==0,"collect Psylink");
                SelectUpgrades();
                step=62;
            }
            else if((step==61 || step==62) && Time.realtimeSinceStartupAsDouble-since>.8)
            {
                InputSystem.QueueStateEvent(pad,new GamepadState());
                var ui=Object.FindAnyObjectByType<UpgradeManagerUI>();
                int columns=step==61?2:3;
                var item=ui.GetComponent<WristDisplay>().FirstUpgrade;
                Require(ui.isOpen && item.transform.parent.parent.GetComponentsInChildren<UpgradeNode>().Length==columns*3,
                    columns+" acquired trees");
                for(int i=1;i<columns;i++) item=(UnityEngine.UI.Button)item.navigation.selectOnRight;
                Require(item && !item.navigation.selectOnRight,"navigation stops at final acquired ability");
                Screen(tool.cam.GetComponent<Camera>(),"UpgradeTrees"+columns);
                ui.CloseUpgrades();
                body.position=new(0,1.04f,step==61?39:56);
                since=Time.timeAsDouble;
                step=step==61?42:43;
            }
            else if(step==43 && Time.timeAsDouble-since>.25)
            {
                Capture(tool.cam.GetComponent<Camera>(),"Cryogenics");
                body.position=new(0,1.04f,80.2f);
                since=Time.timeAsDouble;step=44;
            }
            else if(step==44 && Time.timeAsDouble-since>.45)
            {
                Require(trial.loadout.maxIgnitionAmount==1,"collect Ignition");
                body.position=new(0,1.04f,0);
                since=Time.timeAsDouble;step=45;
            }
            else if(step==45 && Time.timeAsDouble-since>.35)
            {
                Require(trial.prompt.transform.parent.name=="Course time" &&
                        trial.prompt.isActiveAndEnabled && trial.timer.currentTime>0,"live timer on HUD");
                Screen(tool.cam.GetComponent<Camera>(),"Equipment");
                CheckDials("Slow 1.0s","Transfer 1","Psylink 1","Ignition 1");
                since=Time.realtimeSinceStartupAsDouble;
                step=53;
            }
            else if(step==53 && Time.realtimeSinceStartupAsDouble-since>.15)
            {
                SelectUpgrades();
                step=54;
            }
            else if(step==54 && Time.realtimeSinceStartupAsDouble-since>.15)
            {
                InputSystem.QueueStateEvent(pad,new GamepadState());
                step=55;
            }
            else if(step==55 && Time.realtimeSinceStartupAsDouble-since>1.1)
            {
                var ui=Object.FindAnyObjectByType<UpgradeManagerUI>();
                var display=ui.GetComponent<WristDisplay>();
                var tree=display.FirstUpgrade.transform.parent;
                var panel=tree.parent;
                Require(display.FirstUpgrade.IsInteractable() && panel.gameObject.activeInHierarchy &&
                    panel.GetComponentsInChildren<UpgradeNode>().Length==12,"four upgrade trees visible");
                Require(display.FirstUpgrade.name=="Slow Motion II" &&
                    display.FirstUpgrade.navigation.selectOnRight.name=="Transfer II","gamepad tier navigation");
                Require(ui.isOpen && Time.timeScale==0,"Select opens upgrade menu");
                Require(panel.GetComponentsInChildren<TMPro.TMP_Text>().Any(t=>t.text=="0  BATTERIES"),
                    "battery balance on the upgrade menu");
                Screen(tool.cam.GetComponent<Camera>(),"UpgradesSelected");
                var next=display.FirstUpgrade;
                next.onClick.Invoke();
                Require(trial.loadout.maxSlowMotionDuration==1 && trial.loadout.batteries==0,
                    "insufficient batteries blocked");
                // Exercise the real buttons with a temporary balance, restoring
                // the test loadout before resuming the timed course.
                trial.loadout.batteries=3;
                var third=(UpgradeNode)next.navigation.selectOnDown;
                third.onClick.Invoke();
                Require(trial.loadout.maxSlowMotionDuration==1 && trial.loadout.batteries==3,
                    "cannot skip tier II");
                next.onClick.Invoke();
                next.onClick.Invoke();
                Require(trial.loadout.maxSlowMotionDuration==2 && trial.loadout.batteries==2,
                    "tier II debits once");
                third.Select();
                since=Time.realtimeSinceStartupAsDouble;
                step=57;
            }
            else if(step==57 && Time.realtimeSinceStartupAsDouble-since>.2)
            {
                Screen(tool.cam.GetComponent<Camera>(),"Upgrades");
                var display=Object.FindAnyObjectByType<WristDisplay>();
                var third=display.FirstUpgrade;
                third.onClick.Invoke();
                Require(trial.loadout.maxSlowMotionDuration==3 && trial.loadout.batteries==0,
                    "tier III costs two batteries");
                trial.loadout.maxSlowMotionDuration=1;
                var tree=third.transform.parent.parent;
                foreach(var ability in new[]{"Transfer","Psylink","Ignition"})
                {
                    trial.loadout.batteries=3;
                    var column=tree.Find(ability+" tree");
                    column.Find(ability+" II").GetComponent<UpgradeNode>().onClick.Invoke();
                    column.Find(ability+" III").GetComponent<UpgradeNode>().onClick.Invoke();
                    Require(trial.loadout.batteries==0,"both upgrades for "+ability);
                }
                Require(trial.loadout.maxTransferAmount==3 && trial.loadout.maxPsylinkAmount==3 &&
                    trial.loadout.maxIgnitionAmount==3,"each upgrade affects its own capacity");
                trial.loadout.maxTransferAmount=trial.loadout.maxPsylinkAmount=trial.loadout.maxIgnitionAmount=1;
                display.RefreshUpgrades();
                SelectUpgrades();
                step=56;
            }
            else if(step==56 && Time.realtimeSinceStartupAsDouble-since>.5)
            {
                InputSystem.QueueStateEvent(pad,new GamepadState());
                InputSystem.RemoveDevice(pad);
                var ui=Object.FindAnyObjectByType<UpgradeManagerUI>();
                Require(!ui.isOpen && Time.timeScale==1,"Select returns to the HUD");
                ui.TogglePause(true);
                Require(ui.isPaused && Time.timeScale==0,"pause simulation");
                since=Time.realtimeSinceStartupAsDouble;
                step=46;
            }
            else if(step==46 && Time.realtimeSinceStartupAsDouble-since>.7)
            {
                var ui=Object.FindAnyObjectByType<UpgradeManagerUI>();
                var display=ui.GetComponent<WristDisplay>();
                Require(display.ResumeKey.IsInteractable() && Time.timeScale==0,"wrist controls");
                Require(!display.ResumeKey.transform.parent.GetComponentsInChildren<TMPro.TMP_Text>()
                    .Any(t=>t.text.Contains("BATTER")), "no battery balance on pause");
                Screen(tool.cam.GetComponent<Camera>(),"Pause");
                var slider=display.ResumeKey.transform.parent.GetComponentInChildren<UnityEngine.UI.Slider>();
                float oldValue=trial.loadout.sensMultiplier;
                slider.value=3;
                Require(trial.loadout.sensMultiplier==3,"sensitivity input");
                slider.SetValueWithoutNotify(oldValue);
                trial.loadout.sensMultiplier=oldValue;
                display.ResumeKey.onClick.Invoke();
                Require(!ui.isPaused && Time.timeScale==1,"resume simulation");
                since=Time.timeAsDouble;
                step=47;
            }
            else if(step==47 && Time.timeAsDouble-since>.35)
            {
                Require(KnifePhysics.CanLaunch(body,body.position+Vector3.forward,tool.objectToThrow),"open launch");
                Require(!KnifePhysics.CanLaunch(body,body.position+Vector3.right*14,tool.objectToThrow),"wall occlusion");
                // Weapons now materialize on demand. Exercise both real
                // windups before inspecting the generated light ribbons.
                Require(!tool.VisibleBlade && !body.GetComponent<IgnitionThrowable>().BladeReady,"empty hands before summoning");
                tool.SendMessage("OnThrowStarted",default(InputAction.CallbackContext));
                typeof(IgnitionThrowable).GetMethod("HandleInput",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance)
                    .Invoke(body.GetComponent<IgnitionThrowable>(),new object[]{true,false});
                since=Time.timeAsDouble;
                step=48;
            }
            else if(step==48 && Time.timeAsDouble-since>.89)
            {
                Require(tool.VisibleBlade && body.GetComponent<IgnitionThrowable>().BladeReady,"both summons ready");
                var views = trial.transform.root.gameObject.scene.GetRootGameObjects()
                    .SelectMany(g=>g.GetComponentsInChildren<MeshRenderer>(true))
                    .Where(m=>m.name.StartsWith("Lab")).ToArray();
                foreach(var m in views) Debug.Log("View "+m.name+" "+m.bounds);
                Require(views.Any(v=>v.name.StartsWith("LabTransfer")) &&
                        views.Any(v=>v.name.StartsWith("LabIgnition")) &&
                        views.Any(v=>v.name.StartsWith("LabPsylink")),"ability models on rig");
                if (SystemInfo.graphicsDeviceType != UnityEngine.Rendering.GraphicsDeviceType.Null)
                {
                    Require(tool.transform.parent.GetComponentsInChildren<SkinnedMeshRenderer>(true)
                        .Count(r=>r.sharedMesh.name.StartsWith("Manipulator"))==2,"articulated arms");
                    var camera = tool.cam.GetComponent<Camera>();
                    Capture(camera,"Relay");
                    Require(Resources.Load<Shader>("AbilityLight").isSupported,"ability shader supported");
                    var effects=Object.FindObjectsByType<AbilityFX>();
                    foreach(var type in new[]{AbilityFX.Effect.Transfer,AbilityFX.Effect.Ignition})
                        Require(effects.Any(f=>f.Kind==type && f.transform.Find("Light ribbons")?.GetComponent<MeshFilter>().sharedMesh.vertexCount>0),type+" emits");
                }
                var thin = GameObject.CreatePrimitive(PrimitiveType.Cube);
                thin.transform.position = new Vector3(0,2,4);
                thin.transform.localScale = new Vector3(6,4,.025f);
                Physics.SyncTransforms();
                tool.SendMessage("LaunchTransfer");
                Require(tool.HasActiveTransfer,"throw live Transfer");
                since = Time.timeAsDouble;
                step=1;
            }
            else if (step == 1 && Time.timeAsDouble-since>.45)
            {
                Require(!tool.HasActiveTransfer && body.position.z>2.9f &&
                        body.position.z<3.51f,"thin wall stops knife and landing clears wall");
                Screen(tool.cam.GetComponent<Camera>(),"Recharge");
                CheckDials("Slow 1.0s","Transfer 0","Psylink 1","Ignition 1");
                Require(trial.timer.currentTime > 0,"run clock started");
                var foley=body.GetComponent<LabFoley>();
                Require(foley.Has(LabFoley.Cue.Arc) && foley.Has(LabFoley.Cue.Shift),"Transfer cast and landing audio");
                body.position = new Vector3(0,1.05f,7);
                since = Time.timeAsDouble;
                step++;
            }
            else if (step == 2 && Time.timeAsDouble-since>.25)
            {
                // Aim the original controller at the side of a test shuttle.
                var shuttle = Object.FindAnyObjectByType<PsylinkInteractableObject>();
                shuttle.enabled = false;
                shuttle.transform.position = new Vector3(0,1.6f,20);
                Physics.SyncTransforms();
                pad = InputSystem.AddDevice<Gamepad>();
                since = Time.timeAsDouble;
                step=30;
            }
            else if (step==30 && Time.timeAsDouble-since>.15)
            {
                var link=body.GetComponent<PsylinkThrowable>();
                var action = (InputActionReference)new SerializedObject(link).FindProperty("throwButton").objectReferenceValue;
                Physics.Raycast(tool.cam.position,tool.cam.forward,out var hit,30f);
                Debug.Log($"Aim {hit.transform} {link.psylinkInSight} / {action.action} / {action.action.enabled}");
                Require(link.psylinkInSight, "shuttle acquired");
                action.action.performed += _ => Debug.Log("LeftHandThrow input received");
                InputSystem.QueueStateEvent(pad,new GamepadState {leftTrigger = 1});
                since = Time.timeAsDouble;
                step=3;
            }
            else if (step == 3 && Time.timeAsDouble-since>.12)
            {
                Debug.Log("Launched "+!body.GetComponent<PsylinkThrowable>().readyToThrow);
                InputSystem.QueueStateEvent(pad,new GamepadState());
                step++;
            }
            else if (step == 4 && Time.timeAsDouble-since>.65)
            {
                var link = body.GetComponent<PsylinkThrowable>();
                Require(link.readyToThrow && link.activePsylinks.Count==1, "Psylink attaches");
                var foley=body.GetComponent<LabFoley>();
                Require(foley.Has(LabFoley.Cue.Pull) && foley.Has(LabFoley.Cue.Clamp),"Psylink cast and latch audio");
                Require(body.GetComponent<IgnitionThrowable>().ignitionAmount==1,"link preserves Ignition charge");
                Require(Object.FindObjectsByType<AbilityFX>().Any(f=>f.Linked),"Psylink marker");
                Capture(tool.cam.GetComponent<Camera>(),"Linked");
                InputSystem.RemoveDevice(pad);
                body.position = new Vector3(0,1.03f,84);
                since = Time.timeAsDouble;
                step++;
            }
            else if (step == 5 && Time.timeAsDouble-since>.16)
            {
                body.SendMessage("PerformThrow");
                since = Time.timeAsDouble;
                step++;
            }
            else if (step==6 && !fire && Time.timeAsDouble-since>.92)
            {
                fire=true;
                var burn=Object.FindAnyObjectByType<IgnitionBurn>();
                Require(burn && burn.Burning && burn.HasBurnAudio,"thermal ignition and spatial burn audio");
                Capture(tool.cam.GetComponent<Camera>(),"Ignited");
            }
            else if (step == 6 && Time.timeAsDouble-since>2.6)
            {
                Require(!Object.FindObjectsByType<IgnitionBurn>().Any(b=>b.Burning),"fire clears");
                Require(GameObject.Find("Thermal seal")==null, "Ignition removes seal");
                Require(TransferAudio.Current.FireCasts>0 && !TransferAudio.Current.FlameActive,"Ignition cast and ready loop cleanup");
                Require(body.position.z<85 && !tool.HasActiveTransfer, "Ignition never teleports player");
                body.position = new Vector3(0,-4,30);
                step++;
                return;
            }
            else if (step == 7 && trial.timer.currentTime==0)
            {
                Require(body.position.z < 1 && tool.transferAmount == 0 && !tool.VisibleBlade, "fall resets pickups");
                SceneManager.LoadScene("MainMenu");
                step++;
                return;
            }
            else if (step == 9)
            {
                Require(trial.gameObject.scene.name=="Relay07", "level select opens Relay 07");
                Finish();
            }
        }
        catch(Exception e)
        {
            Debug.LogException(e);
            failed = true;
            Finish();
        }
    }

    static void Finish()
    {
        SessionState.EraseBool(Key);
        EditorApplication.update -= Tick;
        Debug.Log("Relay checks " + (failed ? "failed" : "passed"));
        EditorApplication.Exit(failed ? 1 : 0);
    }
}
