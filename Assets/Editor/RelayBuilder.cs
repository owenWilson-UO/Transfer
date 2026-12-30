using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;
using Object = UnityEngine.Object;

// Author ordinary scene objects offline so geometry and collision remain editable.
public static partial class RelayBuilder
{
    const string ScenePath = "Assets/Lab/Relay07.unity";
    static Transform room;
    static Material shell, rail, rubber, blue, amber, violet, lamp, floor, glass;

    public static Material Surface(string name, string hex, float metallic, float smooth, float glow = 0)
    {
        string path = "Assets/Lab/" + name + ".mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!mat)
        {
            mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(mat, path);
        }
        ColorUtility.TryParseHtmlString("#" + hex, out var c);
        mat.SetColor("_BaseColor", c);
        mat.SetFloat("_Metallic", metallic);
        mat.SetFloat("_Smoothness", smooth);
        if (glow > 0)
        {
            // The small status lamps must retain their hue in the shadowed bays.
            mat.shader=Shader.Find("Universal Render Pipeline/Unlit");
            mat.SetColor("_BaseColor",c * Mathf.Pow(glow,.45f));
        }
        EditorUtility.SetDirty(mat);
        return mat;
    }

    static GameObject Part(string name, float x, float y, float z,
        float w, float h, float d, Material m, bool solid = false)
    {
        var o = GameObject.CreatePrimitive(PrimitiveType.Cube);
        o.name = name;
        if(name is "Roof" or "Inset ceiling" or "Soffit" or "Overhead light" or "Run wall")
            o.GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;
        o.transform.SetParent(room);
        o.transform.position = new Vector3(x,y,z);
        o.transform.localScale = new Vector3(w,h,d);
        o.GetComponent<Renderer>().sharedMaterial = m;
        if (solid) o.layer = LayerMask.NameToLayer("Ground");
        else Object.DestroyImmediate(o.GetComponent<Collider>());
        return o;
    }

    static void Sign(string text, float x, float y, float z, float size, Color color)
    {
        var t = new GameObject(text, typeof(TextMeshPro)).GetComponent<TextMeshPro>();
        t.transform.SetParent(room);
        t.transform.position = new Vector3(x,y,z);
        t.font=AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/TextMesh Pro/Resources/Fonts & Materials/Anta-Regular SDF.asset");
        t.fontSize = size;
        t.alignment = TextAlignmentOptions.Center;
        t.color = color;
        t.text = text;
        t.ForceMeshUpdate();
        // RectTransform initialization can overwrite the two serialized offsets.
        t.rectTransform.anchoredPosition3D=new Vector3(x,y,z);
        EditorUtility.SetDirty(t.rectTransform);
    }

    static void Set(Object target, string field, Object value)
    {
        var so = new SerializedObject(target);
        so.FindProperty(field).objectReferenceValue = value;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static TextMeshProUGUI Label(Transform parent, string name, float x, float y, int size)
    {
        var t = new GameObject(name, typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
        t.transform.SetParent(parent, false);
        t.rectTransform.anchorMin = t.rectTransform.anchorMax = new Vector2(.5f, 1);
        t.rectTransform.sizeDelta = new Vector2(850, 50);
        t.rectTransform.anchoredPosition = new Vector2(x, y);
        t.font=AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/TextMesh Pro/Resources/Fonts & Materials/Anta-Regular SDF.asset");
        t.fontSize = size;
        t.alignment = TextAlignmentOptions.Center;
        t.raycastTarget = false;
        t.fontStyle = FontStyles.Bold;
        t.outlineWidth = .18f;
        return t;
    }

    static void Gate(float z, string label, Material accent)
    {
        Part("Header",0,7.5f,z,24,3,1,rubber,true);
        Part("Lintel",0,6.05f,z-.51f,24,.09f,.03f,accent);
        Part("Timing line",0,.009f,z,24,.015f,.17f,accent);
        Sign(label,0,7.27f,z-.53f,10,Color.white);
        foreach(int s in new[]{-1,1})
        {
            Part("Gate",s*11.6f,3,z,.8f,6.1f,1,rail,true);
            Part("Beacon",s*11.43f,3,z-.54f,.17f,5.8f,.08f,accent);
        }
    }

    static void Enclosure()
    {
        var key = new GameObject("Skylight").AddComponent<Light>();
        key.type = LightType.Directional;
        key.transform.rotation = Quaternion.Euler(54,-31,0);
        key.intensity = 1.09f;
        key.shadows = LightShadows.Soft;
        key.shadowStrength = .78f;
        key.color = new Color(1,.965f,.922f);
        Part("Roof",0,9.5f,52.5f,26,1,117,rubber,true);
        Part("Catch floor",0,-5.5f,52.5f,26,1,117,rubber,true);
        foreach (float z in new[]{-5.5f,110.5f})
            Part("Bulkhead",0,2,z,26,14,1,rail,true);
        foreach(int s in new[]{-1,1})
        {
            // Each side has a single uninterrupted contact surface for wall runs.
            Part("Run wall",s*12.5f,2,52.5f,1,14,117,shell,true);
            for (int i=0;i<19;i++)
            {
                float z = -2+i*6;
                Part("Vertical seam",s*11.99f,3,z,.023f,12,.045f,rail);
                Part("Observation frame",s*11.965f,5.5f,z,.08f,2.65f,5.85f,rail);
                Part("Observation glass",s*11.91f,5.5f,z,.04f,2.27f,5.5f,glass);
                Part("Safety stripe",s*11.98f,1.22f,z,.05f,.12f,5.85f,blue);
                Part("Overhead light",s*5,8.92f,z,.52f,.14f,5.5f,lamp);
                Part("Cable tray",s*6,8.92f,z,.26f,.14f,6,rail);
            }
        }
        for (int z=0;z<=108;z+=12)
        {
            var l = new GameObject("Ceiling wash").AddComponent<Light>();
            l.transform.SetParent(room);
            l.transform.position = new Vector3(0,7.4f,z);
            l.type = LightType.Point;
            l.intensity = 24;
            l.range = 16;
            l.color = z>=52 && z<86 ? new(.4f,.7f,1) : new(.88f,.96f,1);
        }
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientEquatorColor=new(.45f,.52f,.59f);
        RenderSettings.ambientGroundColor=new(.31f,.37f,.44f);
        RenderSettings.ambientLight = new Color(.55f,.61f,.69f);
        RenderSettings.reflectionIntensity = .45f;
    }

    static void Deck(float left, float right, float start, float end)
    {
        Part("Deck",(left+right)/2,-.5f,(start+end)/2,right-left,1,end-start,floor,true);
        foreach(float x in new[]{left+.14f,right-.14f})
            Part("Deck edge",x,.006f,(start+end)/2,.08f,.01f,end-start,lamp);
        for(float z=start+2;z<end;z+=3)
            Part("Expansion joint",(left+right)/2,.002f,z,right-left,.004f,.025f,rail);
    }

    public static void Generate()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        LabEquipment.Build();
        shell = Surface("Porcelain","D6DFDE",.17f,.53f);
        rail = Surface("Carbide","33414E",.57f,.52f);
        floor = Surface("Deck","AAB9C4",.13f,.46f);
        rubber = Surface("Seal","182532",.08f,.29f);
        glass = Surface("Glass","163548",.52f,.9f);
        blue = Surface("TransferBlue","00BBFF",.15f,.62f,1.8f);
        amber = Surface("IgnitionAmber","FF550C",.17f,.53f,1.8f);
        violet = Surface("LinkViolet","AD64FF",.12f,.6f,1.8f);
        lamp = Surface("Light","C1F1FF",.1f,.43f,2.5f);
        Glazing();
        room = new GameObject("07   /   Transit lab").transform;
        Enclosure();
        var rig = (GameObject)PrefabUtility.InstantiatePrefab(
            AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/PlayerAndCam.prefab"));
        rig.transform.position = new Vector3(0,.03f,0);
        PrefabUtility.RecordPrefabInstancePropertyModifications(rig.transform);
        var trial = new GameObject("Relay 07").AddComponent<RelayTrial>();
        trial.runner = rig.GetComponentInChildren<PlayerMovement>().GetComponent<Rigidbody>();
        trial.transfer = rig.GetComponentInChildren<TransferThrowable>();
        trial.loadout = ScriptableObject.CreateInstance<PlayerUpgradeData>();
        trial.loadout.name = "Practice loadout";
        foreach(var behaviour in rig.GetComponentsInChildren<MonoBehaviour>(true))
        {
            if (!behaviour) continue;
            var serialized = new SerializedObject(behaviour);
            foreach(var n in new[]{"upgradeData","playerUpgradeData"})
            {
                var prop = serialized.FindProperty(n);
                if (prop != null && prop.objectReferenceValue is PlayerUpgradeData)
                    prop.objectReferenceValue = trial.loadout;
            }
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
        var ui = rig.GetComponentInChildren<UpgradeManagerUI>(true);
        Set(ui,"volume",rig.GetComponentInChildren<Volume>(true));
        var retry = new SerializedObject(ui).FindProperty("retryPause").objectReferenceValue as GameObject;
        if (retry) UnityEventTools.AddPersistentListener(retry.GetComponent<Button>().onClick,trial.Retry);
        var hud = new GameObject("Split display",typeof(Canvas),typeof(CanvasScaler));
        hud.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        var scale = hud.GetComponent<CanvasScaler>();
        scale.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scale.referenceResolution = new Vector2(1920,1080);
        trial.timer = hud.AddComponent<Timer>();
        Set(trial.timer,"timerText",Label(hud.transform,"Time",0,-48,42));
        trial.readout = Label(hud.transform,"Best",200,-48,20);
        trial.prompt = Label(hud.transform,"Section",0,-92,21);

        Part("Start line",0,.009f,5,24,.015f,.17f,blue);
        Chambers();
        Gate(101,"EXIT   /   07",amber);
        Deck(-12,12,-5,16);
        Deck(4,12,16,34);
        Deck(-12,-7,16,20);
        Deck(-12,-7,30,34);
        Deck(-12,12,34,60);
        Deck(-12,-5,60,77);
        Deck(-12,12,77,110);
        // The outside route is always open. Take the wall or throw across the gap.
        Part("Baffle A",6.4f,2.5f,23,4.8f,5,1,shell,true);
        Part("Baffle B",9.65f,2.5f,30,4.7f,5,1,shell,true);
        Sign("01   /   TRANSIT",6.4f,2.6f,22.48f,4,Color.black);
        Part("Run panel",-8.5f,2,25,1,14,10,rail,true);
        Part("Run guide",-9.015f,1.3f,25,.03f,.12f,10,blue);
        Part("Slide shutter",0,3.2f,45,15,3.4f,1.4f,rail,true);
        Part("Slide line",0,1.57f,44.28f,15,.1f,.05f,blue);


        // Aim ahead to call the shuttle into the gap while still approaching.
        var shuttle = Part("Service shuttle",7,-.5f,68.5f,6,1,15,rail,true);
        shuttle.tag = "PsylinkInteractable";
        var link = shuttle.AddComponent<PsylinkInteractableObject>();
        var dock = new GameObject("Dock").transform;
        dock.position = new Vector3(0,-.5f,68.5f);
        Set(link,"pt",rig.GetComponentInChildren<PsylinkThrowable>());
        Set(link,"b",dock);
        Part("Baffle C",-10,2.5f,66,4,5,1,shell,true);
        Part("Baffle D",-7,2.5f,73,4,5,1,shell,true);
        var seal = Part("Thermal seal",0,3,90,7,6,1,rubber,true);
        // Keep each mechanism on a single collision surface.
        void Trim(GameObject body,string name, float x,float y,float z,float w,float h,float d,Material mat)
        {
            var panel = Part(name,x,y,z,w,h,d,mat);
            panel.transform.SetParent(body.transform,true);
        }
        for (int j=0;j<8;j++)
        {
            Trim(shuttle,"Tread",7,.006f,61.94f+j*1.874f,4.99f,.012f,1.83f,floor);
            Trim(seal,"Heat shield",0,.375f+j*.75f,89.468f,6.43f,.69f,.08f,rail);
            Trim(seal,"Coil",0,.375f+j*.75f,89.42f,1.68f,.12f,.04f,amber);
        }
        foreach (int side in new[]{-1,1})
        {
            Trim(shuttle,"Link strip",7+side*2.76f,0,68.5f,.26f,.03f,15,violet);
            Trim(shuttle,"Pickup",7,-.5f,68.5f+side*7.505f,5.8f,.36f,.02f,violet);
            Trim(seal,"Latch",side*1.18f,3,89.397f,.51f,5.86f,.12f,floor);
            Trim(seal,"Thermal limit",side*3.26f,3,89.406f,.14f,5.91f,.12f,amber);
            for (int j=0;j<6;j++) Trim(seal,"Interlock",side*1.18f,.55f+j,89.31f,.32f,.12f,.08f,rubber);
        }
        seal.tag = "IgnitionInteractable";
        foreach(int s in new[]{-1,1})
        {
            Part("Containment",s*6,3,90,5,6,1,rail,true);
            Sign("07",s*6,3.5f,89.47f,14,Color.white);
            float x = s*4.8f;
            Part("Pod",x,1.58f,8,2.65f,3.16f,1.1f,rail,true);
            Part("Dock face",x,1.37f,7.43f,2.02f,2.42f,.06f,rubber);
            Part("Dock base",x,.125f,7.14f,2.65f,.25f,.62f,rail,true);
            foreach (int edge in new[]{-1,1})
            {
                Part("Ceramic cover",x+edge*1.14f,1.48f,7.39f,.33f,2.41f,.18f,shell);
                Part("Dock strip",x+edge*.84f,1.36f,7.35f,.045f,2.16f,.065f,lamp);
            }
            Part("Pod trim",x,2.62f,7.35f,2.62f,.065f,.1f,blue);
            Sign(s<0?"06    /    STANDBY":"08    /    STANDBY",x,2.91f,7.41f,2.3f,Color.white);
            for(int i=0;i<7;i++)
                Part("Vent",x+.65f,1.17f+.064f*i,7.37f,.19f,.022f,.055f,rail);
            Part("Lane",s*2,.007f,8,.065f,.01f,15,blue);
            for(int i=0;i<3;i++)
                Part("Chevron",s*.32f,.01f,10+1.25f*i,.78f,.01f,.11f,lamp)
                    .transform.rotation=Quaternion.Euler(0,s*32,0);
            var unit = LabEquipment.Place("Unit07",room);
            unit.transform.position = new Vector3(x,.255f,7.1f);
            unit.transform.rotation = Quaternion.Euler(0,180,0);
        }
        Sign("FINISH",0,3.45f,109.94f,16,Color.white);
        EditorSceneManager.SaveScene(scene,ScenePath);
        var profiles = EditorBuildSettings.scenes;
        if (!profiles.Any(p=>p.path==ScenePath))
            EditorBuildSettings.scenes = profiles.Append(new EditorBuildSettingsScene(ScenePath,true)).ToArray();
        AssetDatabase.SaveAssets();
        Debug.Log("Relay 07 saved");
    }
}
