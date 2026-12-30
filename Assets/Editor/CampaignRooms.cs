using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Object=UnityEngine.Object;

// Author the campaign directly in the original scenes so existing progression,
// timed gates, checkpoint and elevator references survive the new layout.
public static partial class RelayBuilder
{
    static Mesh bevel,garden,crystal;
    static Material[] greenery,iceSet;
    static Material Finish(string name)=>AssetDatabase.LoadAssetAtPath<Material>("Assets/Lab/"+name+".mat");
    static readonly Color White=new(.83f,.94f,1), Warm=new(1,.57f,.27f), Cold=new(.33f,.75f,1);
    const string Group="Transfer   /   Lab architecture";

    public static void Campaign()
    {
        bevel=ChassisParts.Trim();
        ceramic=Finish("Glazed enamel");window=Finish("Safety glass");cleanroom=Finish("Clean room");
        icicles=AssetDatabase.LoadAssetAtPath<Mesh>("Assets/Lab/Icicles.asset");
        garden=AssetDatabase.LoadAssetAtPath<Mesh>("Assets/Lab/Hydroponics.asset");
        crystal=AssetDatabase.LoadAssetAtPath<Mesh>("Assets/Lab/Ice core.asset");
        shell=Surface("Lab white","FDFBF5",.046f,.43f);rail=Finish("Carbide");rubber=Finish("Seal");glass=Finish("Glass");
        floor=Finish("Deck");satin=Finish("Alloy");lamp=Finish("Light");blue=Finish("TransferBlue");
        violet=Finish("LinkViolet");amber=Finish("IgnitionAmber");leaf=Finish("Chlorophyll");frost=Finish("Cold strip");
        greenery=new[]{Finish("Myrtle"),Finish("Fern"),Finish("Lime"),Finish("Veins")};
        iceSet=new[]{Finish("Ice dark"),Finish("Ice mid"),Finish("Ice pale"),Finish("Ice tips")};
        foreach(var entry in EditorBuildSettings.scenes.Where(e=>e.enabled).Skip(1).Take(4))
        {
            var scene=EditorSceneManager.OpenScene(entry.path);
            var old=scene.GetRootGameObjects().FirstOrDefault(g=>g.name==Group);
            if(old) Object.DestroyImmediate(old);
            room=new GameObject(Group).transform;
            Refinish(scene.name);
            switch(scene.name)
            {
                case "IntroSequence": Diagnostics(); break;
                case "Level1": Cultivation(); break;
                case "Level2": Refrigeration(); break;
                case "Level3": Lockdown(); break;
                default: throw new System.Exception("Unexpected scene "+scene.name);
            }
            foreach(var r in room.GetComponentsInChildren<MeshRenderer>())
                if(!r.GetComponent<TMPro.TMP_Text>())
                    GameObjectUtility.SetStaticEditorFlags(r.gameObject,StaticEditorFlags.BatchingStatic);
            if(!EditorSceneManager.SaveScene(scene)) throw new System.Exception("Unable to save "+entry.path);
        }
        AssetDatabase.SaveAssets();
    }

    static void Refinish(string stage)
    {
        foreach(var r in Object.FindObjectsByType<MeshRenderer>())
        {
            var old=r.sharedMaterial;
            if(!old || r.GetComponentInParent<TransferThrowable>()) continue;
            var c=r.bounds.center;
            if(stage=="Level3" && c.z>14 && c.z<34 &&
               (old.name.Contains("Pallet") || old.name.Contains("Crate") || old.name.Contains("Garbage") || old.name=="Cart Mat"))
            {
                var root=r.transform.root;
                if(root.name.StartsWith("Pallet") || root.name=="Cart" || root.name=="Garbage Bin")
                    root.gameObject.SetActive(false);
                else continue;
                PrefabUtility.RecordPrefabInstancePropertyModifications(root.gameObject);
                continue;
            }
            if(old.name=="M_Torch")
            {
                r.gameObject.SetActive(false);
                PrefabUtility.RecordPrefabInstancePropertyModifications(r.gameObject);
                continue;
            }
            Material mat=old.name switch
            {
                "Diffuse_01" =>cleanroom,
                "example-water-02" => Water(stage,old),
                "Porcelain" when r.name.StartsWith("Wall") || r.name.Contains("Floor Tile") || r.name.StartsWith("Tile_") =>shell,
                "M_Wall" => r.bounds.size.y<.45f?floor:shell,
                "M_Tile" or "Floor Tile Mat" => r.bounds.size.y<.45f?floor:shell,
                "M_Pillar_A" or "M_Arch_A" or "Pallet Mat" =>rail,
                "M_Handrail" or "Ceiling Mat"=>satin,
                "AlterBase" or "Tree" or "AlterRocks"=>rail,
                "AlterRaised" or "Arches" or "Crate Short Mat" or "Crate Long Mat"=>shell,
                "Walls" or "Wall12" =>shell,
                "Barrel Mat"=>satin,
                _=>null
            };
            if(!mat) continue;
            r.sharedMaterial=mat;
            PrefabUtility.RecordPrefabInstancePropertyModifications(r);
        }
        foreach(var l in Object.FindObjectsByType<Light>())
        {
            if(l.type!=LightType.Point || l.GetComponentInParent<TransferThrowable>()) continue;
            // A point shadow costs six atlas faces. Keep the high-resolution
            // shadow budget for key lights near the path, away from the wall wash.
            if(l.shadows!=LightShadows.None)
            {
                l.shadows=LightShadows.None;
                PrefabUtility.RecordPrefabInstancePropertyModifications(l);
            }
            if(l.name.ToLowerInvariant().Contains("wall light") || l.color.b<.55f)
            {
                l.color=stage=="Level2"?Cold:White;
                l.intensity=Mathf.Min(l.intensity,4);
                PrefabUtility.RecordPrefabInstancePropertyModifications(l);
            }
        }
        if(stage=="Level2")
        {
            foreach(var p in Object.FindObjectsByType<ParticleSystem>())
                if(p.name.ToLowerInvariant().Contains("fire") || p.name.ToLowerInvariant().Contains("flame"))
                {
                    p.gameObject.SetActive(false);
                    PrefabUtility.RecordPrefabInstancePropertyModifications(p.gameObject);
                }
        }
    }

    static GameObject Case(string name,float x,float y,float z,float w,float h,float d,Material m,bool collider=false)
    {
        var part=Part(name,x,y,z,w,h,d,m,collider);
        part.GetComponent<MeshFilter>().sharedMesh=bevel;
        return part;
    }

    static void Board(string words,float x,float y,float z,float w,Material signal,float size=3.4f)
    {
        Case("Instrument",x,y,z,w,.86f,.12f,rubber);
        Case("Status",x-w*.453f,y,z-.067f,.064f,.54f,.017f,signal);
        Sign(words,x+.066f,y,z-.12f,size,Color.white);
    }

    static void Chevrons(float x,float y,float z,Material m,int facing=0)
    {
        var rot=Quaternion.Euler(0,facing,0);
        for(int j=0;j<3;j++)
            for(int s=-1;s<=1;s+=2)
            {
                var pt=rot*new Vector3(s*.25f,.018f,j*.62f);
                Part("Lane",x+pt.x,y+pt.y,z+pt.z,.61f,.013f,.104f,m).transform.rotation=rot*Quaternion.Euler(0,s*33,0);
            }
    }

    static void Runway(float x,float y,float z,float width,float length,Material signal)
    {
        for(int s=-1;s<=1;s+=2)
        {
            Part("Track",x+s*width,y+.01f,z,.098f,.016f,length,rubber);
            Part("Guidance",x+s*width,y+.022f,z,.043f,.009f,length,signal);
            for(int i=1;i<length;i+=2) Part("Scale",x+s*(width+.18f),y+.016f,z-length/2+i,.19f,.014f,.07f,signal);
        }
    }

    static void Bed(float x,float y,float z,bool ice,float length=3.9f)
    {
        Case("Specimen tank",x,y+.41f,z,1.53f,.82f,length,shell,true);
        Part("Seal",x,y+.82f,z,1.48f,.08f,length-.09f,rail);
        Case("Telemetry",x,y+.48f,z-length/2-.013f,1.21f,.29f,.038f,rubber);
        for(int i=0;i<5;i++) Part("Cell",x-.44f+i*.17f,y+.48f,z-length/2-.036f,.13f,.12f,.011f,ice?frost:leaf);
        Exhibit(ice?crystal:garden,ice?iceSet:greenery,x,y+.84f,z,.58f,ice?1.26f:.87f,length*.191f);
        for(int s=-1;s<=1;s+=2) Glaze(x+s*.746f,y+.83f,z,length-.06f,.64f);
        Wash(x,y+2.47f,z,4.65f,3,ice?Cold:new(.69f,1,.48f));
    }

    static void Vault(float x,float top,float z,float w,float d,Material m)
    {
        Part("Load block",x,top-.56f,z,w,1.12f,d,shell,true);
        Part("Pressure band",x,top-.33f,z,w+.012f,.29f,d+.012f,rail);
        Part("Grip",x,top+.003f,z,w-.15f,.006f,d-.15f,satin);
        for(int side=-1;side<=1;side+=2)
            Part("Edge",x,top-.29f,z+side*(d*.5f+.014f),w-.13f,.062f,.02f,m);
    }

    static void Rack(float x,float y,float z,Material m)
    {
        for(int s=-1;s<=1;s+=2)
        {
            float a=x+s*1.98f;
            Case("Equipment tower",a,y+.26f,z, .53f,3.04f,.57f,shell,true);
            Case("Index",a,y+.3f,z-.297f,.27f,2.31f,.04f,rubber);
            Part("Emitter",a,y+.4f,z-.321f,.055f,1.86f,.018f,m);
            for(int k=0;k<4;k++) Part("Vent",a,y-.94f+.07f*k,z-.292f,.21f,.032f,.04f,rail);
        }
        Wash(x,y+1.83f,z-.56f,6,7,m==amber?Warm:m==violet?new(.71f,.34f,1):Cold);
    }
    static void KeyLight(float x,float y,float z)
    {
        var light=new GameObject("Task lamp").AddComponent<Light>();
        light.transform.SetParent(room);
        light.transform.SetPositionAndRotation(new(x,y,z),Quaternion.Euler(79,31,0));
        light.type=LightType.Spot;
        light.spotAngle=112;
        light.innerSpotAngle=54;
        light.intensity=9;
        light.range=10;
        light.color=new(1,.94f,.84f);
        light.shadows=LightShadows.Soft;
        light.shadowStrength=.77f;
        light.shadowNormalBias=.19f;
    }

    static void DiagnosticRail(float x,float y,float z,float len,Material accent)
    {
        for(int s=-1;s<=1;s+=2)
        {
            Part("Luminaire tray",x+s*1.87f,y+3.28f,z,.33f,.15f,len,rubber);
            Part("Diffuser",x+s*1.87f,y+3.193f,z,.165f,.031f,len-.25f,lamp);
            Part("Channel",x+s*2.93f,y+1.14f,z,.071f,.12f,len,accent);
        }
        for(int i=0;i<len;i+=6)
        {
            var center=z-len/2+i+2.7f;
            Wash(x,y+2.94f,center,6.7f,4.3f,White);
            for(int side=-1;side<=1;side+=2)
            {
                var wall=x+side*2.925f;
                Part("Service reveal",wall,y+1.82f,center,.094f,2.93f,.42f,rail);
                Part("Warm diffuser",wall-side*.051f,y+1.96f,center,.028f,1.73f,.059f,lamp);
                for(int j=0;j<5;j++)
                    Part("Air return",wall-side*.051f,y+.54f+j*.081f,center,.028f,.044f,.29f,rubber);
                Part("Acoustic liner",x+side*2.334f,y+3.31f,center,1.13f,.07f,5.91f,ceramic);
                Part("Deck seal",wall,y+.115f,center,.104f,.22f,5.98f,rail);
            }
        }
    }

    static void Diagnostics()
    {
        // A matching empty socket immediately ahead and exit cues to the left.
        Case("Charging cabinet",10.41f,1.48f,2.61f,2.01f,2.96f,.61f,shell,true);
        Case("Gasket",10.41f,1.39f,2.27f,1.72f,2.51f,.14f,rubber);
        Case("Backplane",10.41f,1.39f,2.18f,1.25f,2.22f,.07f,rail);
        for(int s=-1;s<=1;s+=2)
        {
            Part("Charge rail",10.41f+s*.71f,1.4f,2.17f,.048f,2.21f,.03f,blue);
            for(int j=0;j<3;j++)
                Case("Released clamp",10.41f+s*.49f,.77f+j*.54f,2.1f,.31f,.16f,.19f,satin);
        }
        Sign("07",10.41f,1.58f,2.13f,4.2f,Color.white);
        Board("<   TRANSIT",7.85f,1.64f,2.79f,2.67f,blue,2.67f);
        KeyLight(9.1f,3.07f,1.2f);
        Wash(9.32f,2.37f,.98f,5,3.2f,White);
        Chevrons(8.31f,0,1.49f,blue,-90);
        DiagnosticRail(0,0,13,11,blue);
        Runway(0,0,12.8f,1.58f,11.48f,blue);
        Chevrons(0,0,16.88f,blue);
        Board("01    /    JUMP",0,3.17f,18.69f,4.5f,blue);
        Vault(-2.12f,-.38f,20.6f,1.6f,1.48f,blue);
        DiagnosticRail(0,0,39,30,blue);
        Board("02    /    SLIDE",0,3.16f,28.45f,4.42f,blue);
        Board("03    /    WALL RUN",0,3.19f,52.94f,5.18f,blue);
        // A shorter first wall contact for beginners. The full run stays open.
        Vault(2.01f,-.14f,58.84f,1.91f,3.96f,blue);
        for(int s=-1;s<=1;s+=2)
        {
            Part("Contact guide",s*2.946f,1.22f,65,.053f,.086f,17.8f,blue);
            Wash(s*1.43f,3.32f,64+s*4,9,9,White);
        }
        DiagnosticRail(0,0,85,19,blue);
        Rack(0,-30.44f,83.62f,blue);
        Board("TRANSFER    /    01",0,-28.1f,82.53f,5,blue);
        foreach(float x in new[]{-5.7f,5.7f}) Bed(x,-33.76f,88,false);
        Wash(0,-28.8f,92,12,21,White);
        Wash(24,-24.1f,66,11,14,White);
        Wash(24,-24.1f,46,11,14,White);
        Wash(10,-24.1f,39,9,11,White);
    }

    static void Cultivation()
    {
        // The exit is above the start. Keep all added architecture below the slab.
        Bed(-27.79f,.085f,12.91f,false,3.7f);
        Bed(-19.1f,.085f,18.84f,false,2.36f);
        Board("01    /    GROWTH     >",-25.49f,2.34f,18.79f,5.9f,leaf,3.7f);
        Chevrons(-25.24f,.083f,15.63f,leaf,90);
        Runway(-25.48f,.082f,11.56f,1.04f,6.83f,leaf);
        KeyLight(-25,3.54f,13);
        Wash(-25,2.67f,12,7,6.33f,White);
        Wash(-20,2.7f,16,8,6.29f,White);
        // A bank of oscillation-damped landing pads along the service basin.
        foreach(var c in Object.FindObjectsByType<Collider>())
        {
            if(!c.name.StartsWith("Floor2") || c.transform.position.z>-28) continue;
            var b=c.bounds;
            if(b.center.z< -49) continue;
            var point=b.center;
            c.gameObject.SetActive(false);
            PrefabUtility.RecordPrefabInstancePropertyModifications(c.gameObject);
        }
        for(int i=0;i<4;i++)
        {
            float z=-32.22f-i*4.94f;
            Vault(i%2==0?2.78f:.3f,-1.91f+(i%2)*.39f,z,2.94f,2.83f,leaf);
            Exhibit(garden,greenery,-4.19f,-3.39f,z,.98f,1.62f,.9f);
            Exhibit(garden,greenery,8.48f,-3.39f,z,1.26f,1.92f,.93f);
            Wash(1,2.6f,z,9,9,new(.81f,1,.77f));
        }
        for(int side=-1;side<=1;side+=2)
        {
            float x=side<0?-6.78f:10.61f;
            for(int j=0;j<6;j++)
            {
                float z=-29.7f-j*3;
                Bay(x,-2.38f,z,-side,leaf);
                Part("Service bridge",x-side*1.36f,2.07f,z,2.78f,.32f,2.99f,shell);
                Glaze(x-side*2.71f,2.23f,z,2.97f,1.13f);
                Part("Grow lamp",x-side*2.03f,1.89f,z,.33f,.077f,2.62f,lamp);
                if(j%2==0) Wash(x-side*2.05f,1.41f,z,7,7,new(.93f,1,.81f));
            }
        }
        KeyLight(1,4.74f,-36);
        KeyLight(1,4.74f,-43);
        // A narrower straight line, entered from the left lip.
        for(int j=0;j<3;j++) Vault(-1.87f,-1.69f,-33.67f-j*6.78f,1.39f,2.51f,blue);
        for(int j=0;j<4;j++) Wash(-3-j*6,1,-55.6f,9,10,White);
        Wash(-25,6,-25,13,18,White);
        Wash(-26,8.47f,-11.5f,9,14,White);
        Bed(-19.67f,-2.13f,-65.67f,false);
        Bed(-13.58f,-2.13f,-65.67f,false);
        for(int j=0;j<3;j++) Wash(-4+j*5,-.61f,14,7,6,White);
    }

    static void Refrigeration()
    {
        // Replace the crenellated stone barrier with two approach speeds.
        foreach(var c in Object.FindObjectsByType<Collider>())
        {
            var p=c.bounds.center;
            if(c.name.StartsWith("Handrail") && Mathf.Abs(p.z-18.9f)<.4f)
            {
                c.gameObject.SetActive(false);
                PrefabUtility.RecordPrefabInstancePropertyModifications(c.gameObject);
            }
        }
        for(int s=-1;s<=1;s+=2)
        {
            Bed(s*4.94f,0,12.98f,true,5.14f);
            for(int j=0;j<3;j++)
            {
                float z=9.2f+j*4.1f;
                for(int k=0;k<3;k++)
                    Part("Cooling panel",s*5.8f,1+k*2,z,.24f,1.99f,4.09f,ceramic);
                Part("Strip",s*5.62f,3.62f,z,.08f,.093f,3.75f,frost);
                Part("Return duct",s*3.53f,5.73f,z,.96f,.48f,4.07f,rail);
                Part("Strip",s*3.53f,5.45f,z,.34f,.06f,3.73f,lamp);
            }
            Wash(s*2.6f,4.36f,13.7f,9,12,White);
            Part("Thermal seam",s*1.71f,.023f,11.4f,.078f,.02f,8.76f,frost);
        }
        for(int j=0;j<4;j++) Vault(-2.74f,.5f+j*.5f,14.87f+j*1.24f,2.33f,1.28f,frost);
        Vault(1.96f,1,16.84f,2.38f,2.46f,blue);
        Board("02    /    CRYOGENICS",0,4.99f,18.21f,7.76f,frost,4.47f);
        KeyLight(-.42f,5.44f,12);
        KeyLight(26,5.66f,42);
        Wash(0,4.82f,25,7,9,White);
        for(int j=0;j<3;j++) Wash(5+j*6,4.8f,32,7,6,White);
        // Cold test: two recovery islands beside the original long jumps.
        Vault(24.18f,1.32f,38.12f,2.39f,2.53f,frost);
        Vault(27.46f,1.32f,49.85f,3.24f,3.16f,frost);
        for(int j=0;j<5;j++)
        {
            float z=31.38f+j*4.53f;
            Wash(27,5.21f,z,9,9.81f,White);
            for(int s=-1;s<=1;s+=2)
            {
                Exhibit(crystal,iceSet,27+s*5.24f,-.64f,z,.79f,1.24f,.96f);
                Exhibit(icicles,iceSet,27+s*4.53f,6.62f,z,.8f,-.63f,.98f);
                Part("Cryostat",27+s*5.68f,3.72f,z,.32f,2.53f,4.32f,ceramic);
                Glaze(27+s*4.84f,2.55f,z,4.51f,1.78f);
                Part("Frost line",27+s*5.48f,3.08f,z,.08f,.13f,4.1f,frost);
            }
        }
        Wash(27,5,60,13,14,Cold);
        Rack(27,-16.32f,105.73f,violet);
        Board("PSYLINK    /    02",27,-13.93f,105.15f,4.42f,violet);
        for(int i=0;i<5;i++) Wash(27,-14+i*3,114+i*2,9,10,Cold);
        Wash(44,0,107,10,14,White);
        Wash(59,0,107,10,14,White);
    }

    static void Lockdown()
    {
        // Preserve the original chase trigger at 13.5 and stop trigger at 96.
        DiagnosticRail(0,0,30,43,amber);
        Runway(0,0,28.4f,1.72f,40.3f,amber);
        Board("03    /    LOCKDOWN",0,2.94f,15.01f,5.17f,amber,3.25f);
        for(int i=0;i<3;i++)
        {
            float s=i==1?-1:1;
            float z=18.5f+i*12;
            // Vault the low side or carry speed around its end.
            Vault(s*1.23f,1.02f,z,3.49f,1.18f,amber);
            Chevrons(-s*1.35f,0,z-3,amber);
            for(int side=-1;side<=1;side+=2)
            {
                Case("Restraint",side*2.83f,1.5f,z,.32f,3,.54f,rail,true);
                Part("Fault",side*2.79f,1.74f,z-.289f,.17f,1.64f,.043f,amber);
            }
            Wash(-s*1.32f,2.22f,z-1.48f,5,3.61f,Warm);
        }
        KeyLight(.71f,3.03f,18.3f);
        // Recovery ledge offset from the moving bridge.
        Vault(6.65f,.45f,84.61f,3.12f,6.38f,amber);
        for(int j=0;j<6;j++) Wash(0,4,54+j*8,10,13,j%2==0?White:Warm);
        Rack(-27.13f,24.28f,104.4f,amber);
        for(int j=0;j<7;j++)
        {
            Wash(-24-j*10,26.39f,104,12,16,j%2==0?Warm:White);
            for(int s=-1;s<=1;s+=2)
            {
                float x=-24-j*10;
                Part("Thermal spine",x,28.52f,104+s*3.23f,9.92f,.4f,.46f,rail);
                Part("Emission",x,28.29f,104+s*3.23f,8.74f,.06f,.24f,amber);
            }
        }
    }
}
