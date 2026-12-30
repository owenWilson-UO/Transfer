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
    static Mesh bevel;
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
    static Transform Case(string name,Vector3 p,Vector3 size,Material material,Transform parent=null)
    {
        var part=Panel(name,p,size,material,parent);
        part.GetComponent<MeshFilter>().sharedMesh=bevel;
        return part;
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
        bevel=AssetDatabase.LoadAssetAtPath<Mesh>("Assets/Lab/Panel.asset");
        RenderSettings.ambientMode=AmbientMode.Flat;
        RenderSettings.ambientLight=new Color(.038f,.067f,.112f);
        RenderSettings.skybox=null;
        var sun=new GameObject("Key").AddComponent<Light>();
        sun.type=LightType.Directional;
        sun.color=new Color(.77f,.89f,1);
        sun.intensity=.084f;
        sun.transform.rotation=Quaternion.Euler(44,32,0);
        sun.shadows=LightShadows.Soft;
        LightAt(new(.456f,1.26f,-.18f),new(.32f,.71f,1),.73f,1.68f);
        LightAt(new(1.61f,1.48f,.96f),new(.095f,.4f,1),1.9f,1.85f);
        LightAt(new(1.48f,1.88f,-.41f),new(1,.65f,.28f),1.19f,1.42f);
        LightAt(new(.63f,.47f,-.39f),new(.035f,.52f,1),.34f,.94f);
        LightAt(new(-1.7f,1.3f,.8f),new(.1f,.72f,1),.46f,1.5f);
        Panel("Slab",new(0,-.15f,2),new(17,.23f,18),black);
        Panel("Rear",new(0,2,-6),new(17,4,.16f),steel);
        for(int i=-5;i<=5;i++)
        {
            float x=i*1.55f;
            Panel("Ceiling",new(x,3.85f,3),new(1.53f,.18f,16),steel);
            for(int j=-3;j<6;j++)
                Panel("Floor",new(x,-.05f,j*2+1),new(1.538f,.1f,1.984f),j>=2?deck:j==1?steel:black);
            Panel("Light recess",new(x,3.69f,3),new(.18f,.15f,15),black);
            for(int j=0;j<4;j++) Panel("Luminaire",new(x,3.6f,-2+j*3.7f),new(.089f,.04f,3.29f),lamp);
        }
        for(int s=-1;s<=1;s+=2)
        {
            Panel("Bulkhead",new(s*8,2,2),new(.2f,4,18),deck);
            Panel("Pod aisle",new(s*2.61f,.004f,6),new(.03f,.006f,8),blue);
        }
        Booth();
        SecurityCenter();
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
                Panel("Status",new(-1.61f+s*1.1f,.91f+.057f*k,1.67f),new(.21f,.024f,.05f),k==10?amber:k==9?blue:black);
        }
        var seq=menu.opening;
        LightAt(new(0,1.95f,3.85f),new(.33f,.64f,1),1.7f,3.5f);
        LightAt(new(0,2.5f,5.56f),new(.11f,.7f,1),3,4.3f);
        LightAt(new(0,2.36f,8.2f),new(.42f,.71f,1),1.25f,2.6f);
        LightAt(new(-2.14f,2.36f,8.1f),new(.49f,.72f,1),.7f,2.3f);
        LightAt(new(2.14f,2.36f,8.1f),new(.49f,.72f,1),.7f,2.3f);
        Pods(seq);
    }

    // Keep the observation window sealed between the two sets.
    static void Booth()
    {
        Panel("Cab roof",new(-.4f,2.87f,-2),new(6.2f,.18f,8.32f),steel);
        Panel("Terminal bulkhead",new(-1.86f,1.4f,2),new(3.28f,2.8f,.32f),steel);
        Panel("Window sill",new(1.24f,.49f,2),new(2.92f,.98f,.32f),steel);
        Panel("Window header",new(1.24f,2.62f,2),new(2.92f,.36f,.32f),steel);
        // Suppress the practical lights' hot spots over the pod labels.
        var pane=RelayBuilder.Surface("Observation glass","24465F",0,.5f);
        pane.CopyPropertiesFromMaterial(Mat("Safety glass"));
        pane.SetColor("_BaseColor",new(.13f,.26f,.36f,.29f));
        pane.SetFloat("_SpecularHighlights",0);
        pane.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
        Panel("Sealed observation glass",new(1.14f,1.71f,2),new(2.72f,1.46f,.04f),pane);
        // Shade the upper bank behind the worker, keeping the Pod 07 sightline open.
        Panel("Blind",new(1.74f,2.15f,1.93f),new(1.51f,.613f,.032f),rubber);
        Panel("Blind guide",new(.985f,2.15f,1.92f),new(.032f,.616f,.082f),black);
        Panel("Bottom rail",new(1.74f,1.844f,1.92f),new(1.51f,.034f,.082f),black);
        for(int i=0;i<10;i++)
            Panel("Slat",new(1.74f,1.878f+i*.059f,1.90f),new(1.51f,.055f,.033f),steel)
                .localRotation=Quaternion.Euler(24,0,0);
        for(int s=-1;s<=1;s+=2)
        {
            float wall=-.4f+s*3;
            Panel("Cab wall",new(wall,1.4f,-2),new(.2f,2.8f,8.32f),steel);
            Panel("Compression seal",new(1.14f+s*1.31f,1.71f,2),new(.1f,1.46f,.25f),rubber);
            Panel("Window rail",new(1.14f,1.71f+s*.71f,2),new(2.64f,.06f,.23f),rubber);
            Panel("Jamb",new(1.14f+s*1.39f,1.65f,2),new(.2f,2.42f,.54f),deck);
            Panel("Cabinet",new(1.14f+s*.65f,.48f,1.81f),new(1.27f,.88f,.12f),rubber);
            for(int i=0;i<8;i++)
                Panel("Vent",new(1.14f+s*.65f,.33f+i*.046f,1.74f),new(.97f,.024f,.025f),steel);
            for(int i=0;i<4;i++)
            {
                float z=1.1f-i*2;
                Panel("Rib",new(wall-s*.14f,1.4f,z),new(.12f,2.8f,.16f),rubber);
                Panel("Vertical lamp",new(wall-s*.21f,1.68f,z),new(.03f,.41f,.026f),blue);
                Panel("Ceiling channel",new(-.4f+s*1.67f,2.73f,z-.76f),new(.32f,.1f,1.97f),black);
                Panel("Diffuser",new(-.4f+s*1.67f,2.67f,z-.76f),new(.035f,.025f,1.7f),blue);
            }
            // Trim on each face of the glass.
            Panel("Observation ledge",new(1.14f,.949f,2+s*.199f),new(2.96f,.08f,.24f),deck);
            Panel("Inset",new(1.14f,2.6f,2+s*.19f),new(2.99f,.32f,.12f),black);
            Panel("Task light",new(1.14f,2.46f,2+s*.258f),new(2.69f,.016f,.05f),s==1?lamp:blue);
            Sign(s==1?"CONTROL   /   03":"OBSERVATION",new(1.14f,2.61f,2+s*.256f),1.12f,Snow)
                .transform.rotation=Quaternion.Euler(0,s==1?180:0,0);
            for(int side=-1;side<=1;side+=2)
            {
                float x=1.14f+side*1.38f;
                Panel("Seal indicator",new(x,1.71f,2+s*.279f),new(.028f,1.44f,.024f),blue);
                Panel("Latch",new(x,.96f,2+s*.33f),new(.13f,.17f,.06f),rubber);
                for(int k=0;k<3;k++)
                    Panel("Caution",new(x-side*(.2f+.068f*k),2.61f,2+s*.26f),new(.034f,.104f,.01f),amber)
                        .localRotation=Quaternion.Euler(0,0,-23);
            }
        }
        // Equipment behind the chair in the final interior shot.
        for(int bay=0;bay<4;bay++)
        {
            var rack=Group("Power distribution",new(2.34f,1.38f,-.44f-.74f*bay),90);
            Case("Housing",Vector3.zero,new(.71f,2.49f,.18f),black,rack);
            for(int j=0;j<8;j++)
            {
                float y=j*.284f-.994f;
                Case("Module",new(0,y,-.112f),new(.644f,.254f,.07f),steel,rack);
                Panel("Recess",new(-.054f,y,-.152f),new(.434f,.134f,.019f),rubber,rack);
                for(int k=0;k<3;k++)
                    Panel("Power level",new(.207f,y+.043f*(k-1),-.154f),new(.077f,.016f,.015f),
                        k==2 && j%3==0?amber:k==1?blue:rubber,rack);
            }
        }
        LightAt(new(1.9f,2.26f,.32f),new(1,.56f,.21f),.85f,1.91f);
        Case("Service hatch",new(-1.71f,1.36f,2.18f),new(2.14f,2.38f,.08f),rubber);
        Sign("03",new(-1.71f,1.97f,2.29f),6,Muted).transform.rotation=Quaternion.Euler(0,180,0);
        for(int s=-1;s<=1;s+=2)
        {
            Case("Locked leaf",new(-1.71f+s*.49f,1.36f,2.245f),new(.967f,2.17f,.06f),steel);
            Panel("Interlock",new(-1.71f+s*.49f,1.16f,2.286f),new(.65f,.058f,.04f),amber);
            for(int k=0;k<6;k++)
                Panel("Louver",new(-1.71f+s*.49f,.51f+k*.068f,2.28f),new(.64f,.035f,.03f),rubber);
        }
    }



    // Keep the shared test-unit prefab rigid. Only Kestrel needs a neck joint.
    static Renderer Prototype(GameObject unit,Renderer source,WakeSequence seq)
    {
        var body=unit.transform;
        seq.head=Group("Neck swivel",new(0,1.592f,0),0,body);
        var mesh=Object.Instantiate(unit.GetComponent<MeshFilter>().sharedMesh);
        mesh.name="Prototype07";
        mesh.bindposes=new[]{Matrix4x4.identity,Matrix4x4.Translate(-seq.head.localPosition)};
        var vertices=mesh.vertices;
        var weights=new BoneWeight[vertices.Length];
        for(int i=0;i<weights.Length;i++)
            weights[i]=new BoneWeight{boneIndex0=vertices[i].y>1.584f?1:0,weight0=1};
        mesh.boneWeights=weights;
        const string path="Assets/Lab/Prototype07.asset";
        var saved=AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if(saved)
        {
            EditorUtility.CopySerialized(mesh,saved);
            Object.DestroyImmediate(mesh);
        }
        else { AssetDatabase.CreateAsset(mesh,path); saved=mesh; }
        var skin=Group("Prototype",Vector3.zero,0,body).gameObject.AddComponent<SkinnedMeshRenderer>();
        skin.sharedMesh=saved;
        skin.rootBone=body;
        skin.bones=new[]{body,seq.head};
        skin.sharedMaterials=source.sharedMaterials;
        skin.localBounds=saved.bounds;
        source.enabled=false;
        PrefabUtility.RecordPrefabInstancePropertyModifications(source);
        seq.head.localRotation=Quaternion.Euler(16,0,0);
        return skin;
    }

    static void Pods(WakeSequence seq)
    {
        Panel("Far wall",new(0,2,9.87f),new(17,4,.34f),steel);
        seq.latches=new Transform[6];
        seq.doors=new Transform[2];
        for(int i=0;i<7;i++)
        {
            bool prototype=i==3;
            var trim=prototype?Mat("Hardhat"):steel;
            var pod=new GameObject("Pod "+(4+i).ToString("00")).transform;
            pod.SetParent(room);
            pod.position=new Vector3((i-3)*2.14f,0,9);
            // Keep the cabinet face 10 mm behind the socket to prevent depth flicker.
            Panel("Cabinet",new(0,1.66f,.4f),new(2.11f,3.32f,.57f),steel,pod);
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
            if(prototype) seq.sleeper=Prototype(robot,skin,seq);
            Panel("Sill",new(0,.14f,0),new(1.96f,.28f,1.18f),deck,pod);
            Panel("Lintel",new(0,2.84f,0),new(1.96f,.68f,1.09f),rubber,pod);
            Case("Pod ID",new(0,2.875f,-.548f),new(1.83f,.49f,.034f),black,pod);
            Sign("POD   "+(i+4).ToString("00"),new(0,2.95f,-.57f),2.24f,Snow,pod);
            Sign(prototype?"P R O T O T Y P E":"T E S T    U N I T",new(0,2.73f,-.57f),.90f,
                prototype?new Color(1,.65f,.13f):Muted,pod);
            Case("Channel",new(0,2.565f,-.55f),new(1.91f,.058f,.026f),trim,pod);
            Case("Supply riser",new(0,3.58f,-.02f),new(1.71f,.55f,.74f),black,pod);
            for(int j=0;j<6;j++)
                Case("Filter vane",new(0,3.37f+j*.071f,-.405f),new(1.54f,.035f,.115f),steel,pod);
            Case("Grate",new(0,.025f,-.94f),new(2.04f,.05f,1.11f),black,pod);
            for(int j=0;j<7;j++)
                Panel("Tread",new(0,.054f,-.63f-j*.12f),new(1.81f,.009f,.067f),steel,pod);
            Panel("Threshold",new(0,.012f,-1.54f),new(1.88f,.012f,.048f),trim,pod);
            if(prototype)
            {
                seq.selection=Panel("Manual wake",new(0,2.565f,-.57f),new(1.89f,.042f,.014f),amber,pod)
                    .GetComponent<Renderer>();
                seq.selection.enabled=false;
                var glow=seq.chamberLight=Group("Wake light",new(0,1.91f,-.72f),0,pod).gameObject.AddComponent<Light>();
                glow.color=new(.09f,.77f,1);
                glow.range=1.78f;
                glow.intensity=0;
            }
            for(int s=-1;s<=1;s+=2)
            {
                Case("Rail",new(s*1.023f,1.93f,-.229f),new(.077f,3.83f,.78f),rubber,pod);
                Case("Spine",new(s*.466f,1.45f,.012f),new(.159f,2.17f,.207f),steel,pod);
                Panel("Guide",new(s*.467f,1.435f,-.097f),new(.022f,2.04f,.02f),prototype?blue:rubber,pod);
                Case("Track",new(s*.863f,1.419f,-.449f),new(.225f,2.28f,.082f),trim,pod);
                for(int k=0;k<3;k++)
                {
                    float y=.77f+k*.681f;
                    Case("Lock",new(s*.861f,y,-.492f),new(.19f,.219f,.082f),black,pod);
                    if(!prototype) continue;
                    int index=k*2+(s>0?1:0);
                    var latch=seq.latches[index]=Group("Bolt",new(s*.742f,y,-.52f),0,pod);
                    Case("Cam",Vector3.zero,new(.27f,.127f,.092f),steel,latch);
                    Panel("Tab",new(-s*.078f,0,-.051f),new(.068f,.079f,.019f),amber,latch);
                }
                Panel("Piston",new(s*.867f,1.423f,0),new(.23f,2.49f,.87f),ivory,pod);
                Panel("Light",new(s*.705f,1.391f,-.24f),new(.039f,2.24f,.05f),lamp,pod);
                var door=new GameObject("Split shutter").transform;
                door.SetParent(pod,false);
                door.localPosition=new(s*.32f,1.41f,-.4f);
                if(prototype) seq.doors[(s+1)/2]=door;
                Panel("Cover",new(0,-.72f,0),new(.636f,.742f,.09f),deck,door);
                Panel("Crossbar",new(0,.04f,0),new(.637f,.099f,.097f),steel,door);
                Panel("Indicator",new(0,.04f,-.054f),new(.39f,.018f,.013f),prototype?amber:blue,door);
                if(prototype)
                {
                    Case("Armor",new(0,-.547f,-.052f),new(.536f,.39f,.052f),steel,door);
                    if(s<0)
                    {
                        Sign("P7",new(0,-.49f,-.081f),1.89f,Snow,door);
                        Sign("KESTREL",new(0,-.64f,-.081f),.89f,Cyan,door);
                    }
                    else
                    {
                        Sign("TRIALS",new(0,-.47f,-.081f),.78f,Muted,door);
                        Sign("000",new(0,-.6f,-.081f),1.75f,Snow,door);
                    }
                    for(int j=-2;j<=2;j++)
                        Panel("Mark",new(j*.081f,-.844f,-.057f),new(.044f,.15f,.029f),amber,door)
                            .localRotation=Quaternion.Euler(0,0,-24);
                }
                Panel("Frame",new(s*.294f,0,0),new(.055f,2.23f,.1f),rubber,door);
                for(int k=0;k<5;k++)
                    Panel("Vent",new(0,-.87f+k*.084f,-.05f),new(.42f,.04f,.02f),rubber,door);
            }
        }
    }
}

