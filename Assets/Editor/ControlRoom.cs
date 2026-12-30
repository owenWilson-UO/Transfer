using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.UI;
using TMPro;
using Object = UnityEngine.Object;

public static partial class ControlRoom
{
    static Material ivory,steel,rubber,blue,amber,lamp,deck,glass,black;
    static Transform room;
    static MainMenuManager menu;
    static TMP_FontAsset face;
    static readonly Color Cyan=new(.12f,.95f,1);
    static readonly Color Ink=new(.012f,.051f,.074f);
    static readonly Color Snow=new(.86f,.95f,1);
    static readonly Color Muted=new(.46f,.72f,.79f);

    static Material Mat(string name)=>AssetDatabase.LoadAssetAtPath<Material>("Assets/Lab/"+name+".mat");
    static AudioClip Sound(string name)=>AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Lab/Audio/"+name+".wav");

    static Transform Panel(string name,Vector3 p,Vector3 size, Material m,Transform parent=null)
    {
        var obj=GameObject.CreatePrimitive(PrimitiveType.Cube);
        Object.DestroyImmediate(obj.GetComponent<Collider>());
        obj.name=name;
        obj.GetComponent<Renderer>().sharedMaterial=m;
        var tr=obj.transform;
        tr.SetParent(parent?parent:room,false);
        tr.localPosition=p;
        tr.localScale=size;
        return tr;
    }
    static void LightAt(Vector3 p, Color c,float power,float range)
    {
        var l=new GameObject("Practical").AddComponent<Light>();
        l.transform.position=p;
        l.type=LightType.Point;
        l.range=range;
        l.color=c;
        l.intensity=power;
    }
    static TextMeshPro Sign(string text,Vector3 p,float size,Color color,Transform parent=null)
    {
        var tmp=new GameObject("Stencil",typeof(TextMeshPro)).GetComponent<TextMeshPro>();
        tmp.transform.SetParent(parent?parent:room,false);
        tmp.transform.localPosition=p;
        tmp.font=face;
        tmp.fontSize=size;
        tmp.alignment=TextAlignmentOptions.Center;
        tmp.color=color;
        tmp.text=text;
        return tmp;
    }

    static void Set()
    {
        RenderSettings.ambientMode=AmbientMode.Flat;
        RenderSettings.ambientLight=new Color(.22f,.31f,.4f);
        RenderSettings.skybox=null;
        var sun=new GameObject("Key").AddComponent<Light>();
        sun.type=LightType.Directional;
        sun.color=new Color(.77f,.89f,1);
        sun.intensity=1.19f;
        sun.transform.rotation=Quaternion.Euler(44,32,0);
        sun.shadows=LightShadows.Soft;
        LightAt(new(2.3f,2.28f,-1.36f),new(1,.72f,.52f),4,4.2f);
        LightAt(new(.89f,1.74f,1.36f),new(.06f,.64f,1),4,3);
        LightAt(new(-1.7f,1.3f,.8f),new(.1f,.72f,1),1.3f,2);
        LightAt(new(.6f,11.54f,-.81f),Snow,1.5f,3);
        Panel("Slab",new(0,-.15f,3),new(17,.23f,16),black);
        Panel("Rear",new(0,2,-4),new(17,5,.1f),steel);
        for(int i=-5;i<=5;i++)
        {
            float x=i*1.55f;
            Panel("Ceiling",new(x,3.85f,3),new(1.53f,.18f,16),steel);
            for(int j=-2;j<6;j++)
                Panel("Floor",new(x,-.05f,j*2+1),new(1.538f,.1f,1.984f),j>=2?deck:steel);
            Panel("Light recess",new(x,3.69f,3),new(.18f,.15f,15),black);
            for(int j=0;j<4;j++) Panel("Luminaire",new(x,3.6f,-2+j*3.7f),new(.089f,.04f,3.29f),lamp);
        }
        for(int s=-1;s<=1;s+=2)
        {
            Panel("Bulkhead",new(s*8,2,3),new(.2f,4,16),deck);
            Panel("Side wall",new(s*4,1.92f,.22f),new(.24f,3.86f,8),steel);
            Panel("Floor strip",new(s*2.61f,.004f,3),new(.03f,.006f,14),blue);
            Panel("Beacon",new(s*3.74f,1.69f,2),new(.16f,3.2f,.16f),lamp);
            Panel("Instrument wall",new(s*2.8f,1.88f,3.61f),new(3.6f,3.76f,.36f),rubber);
            Panel("Observation rail",new(s*2.8f,.45f,3.3f),new(3.6f,.9f,.24f),deck);
            Panel("Header",new(s*2.8f,3.11f,3.3f),new(3.6f,1.1f,.24f),deck);
            Panel("Strip",new(s*2.8f,2.56f,3.16f),new(3.6f,.033f,.059f),lamp);
            Panel("Door jamb",new(s*.97f,1.9f,3.35f),new(.24f,3.8f,.62f),steel);
            Panel("Guide",new(s*.94f,1.51f,3.02f),new(.036f,2.7f,.02f),blue);
            for(int j=0;j<3;j++)
            {
                float x=s*(1.65f+j*1.1f);
                Panel("Rack",new(x,1.76f,3.31f),new(1.03f,1.48f,.14f),black);
                Panel("Bus",new(x,1.76f,3.229f),new(.926f,1.32f,.03f),glass);
                for(int k=0;k<15;k++)
                {
                    float h=.04f+.43f*Mathf.Abs(Mathf.Sin(k*76.71f+j));
                    Panel("Readout",new(x-.38f+k*.054f,1.32f+h/2,3.206f),new(.024f,h,.009f),k==j+3?amber:blue);
                }
                for(int k=0;k<5;k++)
                    Panel("Bank",new(x-.22f+k*.029f,2.22f-k*.065f,3.208f),new(.4f+k*.066f,.014f,.009f),k==0?lamp:deck);
                for(int k=0;k<8;k++) Panel("Vent",new(x,.3f+k*.053f,3.171f),new(.75f,.027f,.036f),rubber);
            }
        }
        Panel("Airlock lintel",new(0,3.32f,3.3f),new(2.1f,1,.4f),ivory);
        Panel("Airlock marker",new(0,2.91f,3.08f),new(1.48f,.055f,.04f),rubber);
        Panel("Station",new(-1.61f,.36f,1.79f),new(2.66f,.72f,.69f),steel);
        Panel("Desk lip",new(-1.61f,.74f,1.51f),new(2.81f,.08f,1.01f),ivory);
        Panel("Terminal",new(-1.61f,1.32f,1.75f),new(1.76f,1.035f,.16f),black);
        Panel("Screen",new(-1.61f,1.32f,1.664f),new(1.616f,.916f,.02f),black);
        for(int k=0;k<14;k++)
            for(int j=0;j<4;j++)
                Panel("Key",new(-1.93f+.046f*k,.797f,1.18f+.053f*j),new(.041f,.032f,.046f),k==13?blue:rubber);
        for(int s=-1;s<=1;s+=2)
        {
            Panel("Bay",new(-1.61f+s*1.1f,1.21f,1.83f),new(.32f,.83f,.29f),steel);
            for(int k=0;k<11;k++)
                Panel("Status",new(-1.61f+s*1.1f,.91f+.057f*k,1.67f),new(.21f,.024f,.05f),k==8?amber:k==6?blue:black);
        }
        Panel("Step",new(1.06f,.022f,.15f),new(1.66f,.044f,1.28f),rubber);
        Panel("Paint",new(1.06f,.046f,-.469f),new(1.61f,.006f,.028f),amber);
        var seq=menu.opening;
        Panel("Override post",new(.69f,.464f,-.25f),new(.23f,.91f,.22f),steel);
        Panel("Housing",new(.69f,.947f,-.25f),new(.412f,.104f,.33f),ivory);
        seq.pad=Panel("Contact",new(.69f,1.014f,-.25f),new(.278f,.046f,.19f),amber);
        Panel("Local display",new(.69f,.867f,-.44f),new(.486f,.258f,.045f),black).rotation=Quaternion.Euler(30,0,0);
        seq.status=Sign("MANUAL RELEASE",new(.69f,.884f,-.472f),.245f,Cyan);
        seq.status.transform.rotation=Quaternion.Euler(30,0,0);
        // The player sees the reverse of the airlock after wake.
        for(int s=-1;s<=1;s+=2)
        {
            Panel("Rear light",new(s*.91f,1.45f,3.81f),new(.06f,2.78f,.08f),blue);
            Panel("Access housing",new(s*2.66f,1.35f,3.82f),new(3.05f,2.7f,.125f),steel);
            Panel("Trim",new(s*2.66f,2.75f,3.88f),new(3.05f,.06f,.14f),lamp);
            Panel("Inset",new(s*2.66f,1.49f,3.92f),new(2.74f,1.65f,.092f),rubber);
            Sign("03",new(s*2.66f,1.58f,3.98f),9,Snow).transform.rotation=Quaternion.Euler(0,180,0);
            for(int k=0;k<10;k++)
                Panel("Duct",new(s*2.66f,.22f+k*.039f,3.92f),new(2.53f,.018f,.08f),black);
        }
        LightAt(new(0,2.5f,5.56f),new(.11f,.7f,1),3,4.3f);
        LightAt(new(0,2.36f,8.2f),new(.42f,.71f,1),1.25f,2.6f);
        LightAt(new(-2.14f,2.36f,8.1f),new(.49f,.72f,1),.7f,2.3f);
        LightAt(new(2.14f,2.36f,8.1f),new(.49f,.72f,1),.7f,2.3f);
        Pods(seq);
    }

    static void Pods(WakeSequence seq)
    {
        Panel("Far wall",new(0,2,9.87f),new(17,4,.34f),steel);
        seq.lamps=new Renderer[7];
        seq.doors=new Transform[2];
        for(int i=0;i<7;i++)
        {
            var pod=new GameObject("Pod "+(4+i).ToString("00")).transform;
            pod.SetParent(room);
            pod.position=new Vector3((i-3)*2.14f,0,9);
            Panel("Cabinet",new(0,1.66f,.39f),new(2.11f,3.32f,.57f),steel,pod);
            Panel("Socket",new(0,1.36f,.195f),new(1.63f,2.38f,.18f),black,pod);
            var robot=LabEquipment.Place("Unit07",pod);
            robot.transform.localPosition=new(0,.28f,0);
            robot.transform.localRotation=Quaternion.Euler(0,180,0);
            var skin=robot.GetComponent<Renderer>();
            var mats=skin.sharedMaterials;
            for(int j=0;j<mats.Length;j++) if(mats[j]==blue) mats[j]=glass;
            skin.sharedMaterials=mats;
            PrefabUtility.RecordPrefabInstancePropertyModifications(robot.transform);
            PrefabUtility.RecordPrefabInstancePropertyModifications(skin);
            if(i==3) seq.sleeper=skin;
            Panel("Sill",new(0,.14f,0),new(1.96f,.28f,1.18f),deck,pod);
            Panel("Lintel",new(0,2.84f,0),new(1.96f,.68f,1.09f),rubber,pod);
            Sign("POD     "+(i+4).ToString("00"),new(0,2.91f,-.557f),2.46f,Snow,pod);
            var light=Panel("Selection",new(0,2.588f,-.557f),new(1.91f,.066f,.026f),amber,pod).GetComponent<Renderer>();
            seq.lamps[i]=light;
            light.enabled=false;
            for(int s=-1;s<=1;s+=2)
            {
                Panel("Piston",new(s*.867f,1.423f,0),new(.23f,2.49f,.87f),ivory,pod);
                Panel("Light",new(s*.705f,1.391f,-.24f),new(.039f,2.24f,.05f),lamp,pod);
                var door=new GameObject("Split shutter").transform;
                door.SetParent(pod,false);
                door.localPosition=new(s*.32f,1.41f,-.4f);
                if(i==3) seq.doors[(s+1)/2]=door;
                Panel("Cover",new(0,-.72f,0),new(.636f,.742f,.09f),deck,door);
                Panel("Crossbar",new(0,.04f,0),new(.637f,.099f,.097f),steel,door);
                Panel("Indicator",new(0,.04f,-.054f),new(.39f,.018f,.013f),blue,door);
                Panel("Frame",new(s*.294f,0,0),new(.055f,2.23f,.1f),rubber,door);
                for(int k=0;k<5;k++)
                    Panel("Vent",new(0,-.87f+k*.084f,-.05f),new(.42f,.04f,.02f),rubber,door);
            }
        }
        seq.tools=new Transform[3];
        for(int i=0;i<3;i++)
        {
            float x=(i-1)*.477f;
            Panel("Diagnostic plate",new(x,11,.22f),new(.465f,1.2f,.13f),rubber);
            Panel("Channel",new(x,11.281f,.14f),new(.31f,.005f,.01f),i==0?blue:i==1?amber:Mat("LinkViolet"));
            string name=new[]{"Transfer","Ignition","Psylink"}[i];
            Sign(name.ToUpperInvariant(),new(x,11.326f,.13f),.497f,Snow);
            var tool=LabEquipment.Place(name,room);
            tool.transform.position=new(x,11,0);
            tool.SetActive(false);
            PrefabUtility.RecordPrefabInstancePropertyModifications(tool);
            PrefabUtility.RecordPrefabInstancePropertyModifications(tool.transform);
            seq.tools[i]=tool.transform;
        }
    }
}

