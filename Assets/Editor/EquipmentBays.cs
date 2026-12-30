using System.Linq;
using UnityEditor;
using UnityEngine;
using Object=UnityEngine.Object;

public static partial class RelayBuilder
{
    static void InstallEquipment(string stage)
    {
        var architecture=room;
        room=new GameObject("Equipment bays").transform;
        room.SetParent(architecture,false);
        if(stage=="IntroSequence")
        {
            var pickup=Object.FindAnyObjectByType<AbilityPickup>();
            RetireDisplay(pickup);
            pickup.transform.position=new(1.22f,-30.81f,82.72f);
            PrefabUtility.RecordPrefabInstancePropertyModifications(pickup.transform);
            var reach=pickup.GetComponent<CapsuleCollider>();
            reach.radius=1.19f/Mathf.Abs(reach.transform.lossyScale.x);
            PrefabUtility.RecordPrefabInstancePropertyModifications(reach);
            // The original pedestal carried the player above the shaft floor.
            Part("Service landing",0,-32.99f,84,7,1.66f,7,floor,true);
            var incline=Part("Loading ramp",0,-33.075f,90.75f,5.9f,.2f,6.76f,floor,true);
            incline.transform.rotation=Quaternion.Euler(14.08f,0,0);
            for(int side=-1;side<=1;side+=2)
            {
                Part("Landing strip",side*2.75f,-32.155f,84,.1f,.012f,7,blue);
                Part("Ramp strip",side*2.75f,-32.974f,90.75f,.1f,.012f,6.68f,blue).transform.rotation=incline.transform.rotation;
                Case("Skirt",side*3.44f,-32.94f,84,.2f,1.48f,7,shell);
            }
            InstrumentRoom(pickup,new(1.79f,-32.16f,81.65f),180,AbilityFX.Effect.Transfer);
        }
        if(stage=="Level1")
        {
            var trigger=new GameObject("Thermal cutter").AddComponent<BoxCollider>();
            trigger.transform.SetParent(room,false);
            trigger.transform.position=new(-25.48f,1.38f,16.79f);
            trigger.size=new(2.9f,2.6f,.58f);
            trigger.isTrigger=true;
            var pickup=trigger.gameObject.AddComponent<IgnitionAbilityPickup>();
            var runner=new SerializedObject(Object.FindAnyObjectByType<TransferThrowable>());
            Set(pickup,"playerUpgradeData",runner.FindProperty("upgradeData").objectReferenceValue);
            Set(pickup,"it",Object.FindAnyObjectByType<IgnitionThrowable>());
            InstrumentRoom(pickup,new(-25.48f,.08f,18.37f),0,AbilityFX.Effect.Ignition);
            Bed(-27.79f,.085f,17.04f,false,2.96f);
            Bed(-23.13f,.085f,18.32f,false,1.5f);
            Roots();
        }
        if(stage=="Level2")
        {
            // The former atrium column stood in the centre of the new approach.
            var column=GameObject.Find("Environment/castle2/Pillar_A (4)");
            if(column)
            {
                column.transform.position=new(21.52f,column.transform.position.y,97);
                PrefabUtility.RecordPrefabInstancePropertyModifications(column.transform);
            }
            var pickup=Object.FindAnyObjectByType<PsylinkAbilityPickup>();
            RetireDisplay(pickup);
            pickup.transform.position=new(23.68f,-16.64f,105.55f);
            PrefabUtility.RecordPrefabInstancePropertyModifications(pickup.transform);
            InstrumentRoom(pickup,new(23.68f,-17.99f,106.65f),0,AbilityFX.Effect.Psylink);
        }
        if(stage=="Level3")
        {
            var old=Object.FindAnyObjectByType<IgnitionAbilityPickup>();
            if(old) Retire(old.transform.parent.gameObject);
        }
        room=architecture;
    }

    static void Retire(GameObject obj)
    {
        obj.SetActive(false);
        PrefabUtility.RecordPrefabInstancePropertyModifications(obj);
    }
    static void RetireDisplay(MonoBehaviour pickup)
    {
        foreach(Transform t in pickup.transform.parent)
            if(t!=pickup.transform) Retire(t.gameObject);
        foreach(var c in pickup.GetComponentsInChildren<Light>())
        {
            c.enabled=false;
            PrefabUtility.RecordPrefabInstancePropertyModifications(c);
        }
        foreach(var r in pickup.GetComponentsInChildren<Renderer>())
        {
            r.enabled=false;
            PrefabUtility.RecordPrefabInstancePropertyModifications(r);
        }
    }

    // Author in metres facing the approach (-Z), then rotate into the floor.
    static Transform MountPoint(string name)
    {
        var node=new GameObject(name).transform;
        node.SetParent(room,false);
        return node;
    }

    static void InstrumentRoom(MonoBehaviour pickup, Vector3 origin,float yaw,AbilityFX.Effect kind)
    {
        var floorRoot=room;
        room=MountPoint(kind+"   /   Instrument room");
        var dock=room.gameObject.AddComponent<EquipmentDock>();
        dock.pickup=pickup;
        dock.carrier=MountPoint("Presentation pivot");
        if(kind==AbilityFX.Effect.Transfer) Accelerator(dock);
        else if(kind==AbilityFX.Effect.Ignition) PottingHouse(dock);
        else LinkLab(dock);
        ResearchRoom(dock,kind);
        room.SetPositionAndRotation(origin,Quaternion.Euler(0,yaw,0));
        room=floorRoot;
    }

    static void Readout(EquipmentDock dock,Vector3 p,Color tint)
    {
        Case("Telemetry",p.x,p.y,p.z,.64f,.14f,.045f,rubber);
        Sign("STANDBY",p.x,p.y,p.z-.026f,.78f,tint);
        dock.indicator=room.GetChild(room.childCount-1).GetComponent<TMPro.TMP_Text>();
        Wash(0,1.42f,-1.16f,1.61f,.35f,tint);
        dock.taskLight=room.GetChild(room.childCount-1).GetComponent<Light>();
    }

    static GameObject Drum(string name,Vector3 p,float diameter,float height,Material surface,bool face=false)
    {
        var go=GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        Object.DestroyImmediate(go.GetComponent<Collider>());
        go.name=name;
        go.transform.SetParent(room,false);
        go.transform.localScale=new(diameter,height*.5f,diameter);
        go.transform.localPosition=p;
        if(face) go.transform.localRotation=Quaternion.Euler(90,0,0);
        go.GetComponent<MeshRenderer>().sharedMaterial=surface;
        return go;
    }

    static void Accelerator(EquipmentDock dock)
    {
        // Open on the exit side to keep the sightline to the first warp.
        Case("Field chamber",0,1.64f,.51f,3.1f,3.3f,.3f,shell,true).tag="NoWallRun";
        Case("Flux return",0,1.5f,.3f,2.77f,2.69f,.17f,rail);
        Case("Ceiling",0,3.15f,-1.36f,3.35f,.23f,4.08f,shell,true);
        for(int k=0;k<4;k++)
        {
            float z=-.12f-k*.93f;
            Case("Rib",-1.46f,1.49f,z,.16f,3,.27f,rail);
            Part("Calibration bar",-1.37f,1.62f,z,.015f,2.24f,.051f,blue);
            Case("Rib",0,2.99f,z,3.15f,.13f,.27f,rail);
            Part("Strip",0,2.915f,z,2.7f,.018f,.056f,lamp);
        }
        Sign("TRANSFER",0,2.657f,.184f,2.28f,White);
        // The interrupted ceiling frames the opening onto the warp lane.
        Case("Exit lintel",1.49f,2.787f,-1.35f,.22f,.41f,3.91f,rail);
        Part("Lane lamp",1.37f,2.702f,-1.35f,.028f,.043f,3.63f,blue);
        Case("Exit jamb",1.456f,1.425f,.064f,.169f,2.86f,.34f,shell,true);
        Part("Seam",1.457f,1.44f,-.114f,.036f,2.56f,.017f,blue);
        Drum("Field well",new(0,1.51f,.17f),2.0f,.12f,rubber,true);
        Drum("Collector",new(0,1.51f,.098f),1.49f,.042f,blue,true);
        Drum("Aperture",new(0,1.51f,.067f),1.44f,.045f,rail,true);
        Drum("Insulator",new(0,1.51f,.037f),1.07f,.026f,rubber,true);
        dock.actuators=new Transform[2];
        for(int side=0;side<2;side++)
        {
            var rotor=MountPoint("Split rotor");
            rotor.localPosition=new(0,1.51f,0);
            dock.actuators[side]=rotor;
            for(int j=-3;j<=3;j++)
            {
                float angle=180*side+j*21;
                var q=Quaternion.Euler(0,0,angle);
                var p=rotor.position+q*Vector3.right*.87f;
                var tile=Case("Coil",p.x,p.y,.028f,.228f,.269f,.27f,j==0?satin:shell).transform;
                tile.rotation=q;
                tile.SetParent(rotor,true);
                var tick=Part("Tick",p.x,p.y,-.114f,.126f,j==0?.068f:.017f,.014f,j==0?blue:rail).transform;
                tick.rotation=q;
                tick.SetParent(rotor,true);
            }
        }
        for(int i=-1;i<=1;i+=2)
        {
            Part("Alignment",i*.78f,.012f,-1.8f,.033f,.015f,3.75f,blue);
            Case("Sink",i*1.22f,1.52f,.07f,.14f,1.74f,.35f,rubber);
            for(int j=0;j<6;j++) Part("Bus",i*1.22f,1.06f+j*.18f,-.11f,.094f,.077f,.016f,blue);
        }
        Readout(dock,new(0,.354f,.123f),Cold);
        Wash(-.95f,2.53f,-1.65f,5,3.45f,White);
    }

    static void PottingHouse(EquipmentDock dock)
    {
        // A waist-high induction furnace fed from a copper manifold.
        var copper=Finish("Copper");
        var hot=Finish("Kiln");
        Case("Hearth base",0,.453f,-.25f,2.81f,.91f,1.03f,shell,true).tag="NoWallRun";
        Case("Counter",0,.91f,-.27f,2.97f,.124f,1.15f,rail);
        Case("Heat shield",0,1.62f,.193f,2.88f,1.55f,.127f,rail,true);
        Case("Extraction hood",0,2.535f,-.21f,3.04f,.35f,1.14f,rubber);
        Part("Hood strip",0,2.348f,-.731f,2.69f,.019f,.052f,lamp);
        Sign("IGNITION",0,2.536f,-.792f,2.24f,new(1,.8f,.51f));
        Case("Extractor",0,2.79f,-.17f,1.5f,.36f,.65f,satin);
        for(int j=-4;j<=4;j++)
            Part("Baffle",j*.14f,2.778f,-.503f,.054f,.157f,.02f,rail);
        for(int j=0;j<5;j++)
        {
            float z=-.35f-.82f*j;
            Case("Glasshouse rib",0,2.94f,z,5.42f,.11f,.106f,shell);
            for(int s=-1;s<=1;s+=2)
                Part("Grow strip",s*1.65f,2.872f,z,1.26f,.027f,.079f,lamp);
        }
        Drum("Burner",new(0,.977f,-.48f),.839f,.084f,copper);
        Drum("Molten channel",new(0,1.022f,-.48f),.701f,.03f,hot);
        dock.actuators=new Transform[2];
        for(int s=-1;s<=1;s+=2)
        {
            Case("Lower cabinet",s*.927f,.492f,-.785f,.7f,.58f,.05f,satin);
            for(int j=0;j<5;j++) Part("Exhaust",s*.927f,.344f+j*.068f,-.817f,.51f,.033f,.02f,rubber);
            Case("Copper jamb",s*1.42f,1.64f,-.155f,.14f,1.49f,.56f,copper);
            for(int i=0;i<3;i++)
            {
                float x=s*(.81f+i*.19f);
                Drum("Heat exchanger",new(x,1.665f,-.015f),.108f,1.375f,copper);
                for(int k=0;k<2;k++)
                {
                    Drum("Coupling",new(x,1.114f+k*1.088f,-.015f),.15f,.15f,satin);
                    Drum("Temperature",new(x,1.114f+k*1.088f,-.015f),.156f,.037f,amber);
                }
            }
            var jaw=MountPoint("Split die");
            dock.actuators[s<0?0:1]=jaw;
            Case("Ceramic block",s*.237f,1.08f,-.48f,.23f,.174f,.533f,rubber).transform.SetParent(jaw,false);
            Part("Induction coil",s*.237f,1.08f,-.752f,.198f,.041f,.016f,hot).transform.SetParent(jaw,false);
        }
        for(int j=0;j<6;j++) Part("Thermocouple",0,1.959f+j*.055f,.108f,1.02f,.021f,.025f,j==0?amber:rubber);
        Readout(dock,new(0,.658f,-.799f),Warm);
        Wash(.37f,1.06f,-.91f,2.43f,1.38f,Warm);
    }

    static void LinkLab(EquipmentDock dock)
    {
        // Three moving poles address the three jaws on the palm-sized coupler.
        var lavender=new Color(.78f,.58f,1);
        Case("Test cell",0,1.79f,.62f,4.5f,3.6f,.18f,shell,true);
        Case("Canopy",0,3.44f,-1.42f,4.5f,.29f,4.24f,rail,true);
        Case("Dark glass",0,1.7f,.437f,3.69f,2.99f,.204f,rubber);
        for(int j=-3;j<=3;j++)
            Part("Test grid",j*.403f,1.512f,.33f,.014f,2.37f,.015f,rail);
        for(int j=0;j<7;j++)
            Part("Test grid",0,.309f+j*.393f,.325f,2.81f,.014f,.015f,rail);
        Sign("PSYLINK",0,2.932f,.3f,2.34f,White);
        // One glazed partition faces the link puzzle. Leave the entrance
        // open to circle straight back out along the central run.
        Case("Safety divider",1.91f,.382f,-.57f,.21f,.78f,1.66f,shell,true);
        Glaze(1.91f,.77f,-.57f,1.64f,2.43f);
        Part("Reference beam",1.91f,1.33f,-.57f,.042f,.023f,1.64f,violet);
        for(int j=0;j<3;j++)
        {
            float z=-.46f-j*1.18f;
            Case("Relay cabinet",-1.979f,1.62f,z,.247f,2.96f,1.09f,rail);
            Part("Panel",-1.85f,1.62f,z,.046f,2.76f,.97f,satin);
            Part("Power",-1.816f,1.37f,z,.035f,.044f,.948f,violet);
            for(int k=0;k<4;k++)
                Part("Louvre",-1.815f,.434f+.084f*k,z,.04f,.043f,.64f,rubber);
        }
        for(int s=-1;s<=1;s+=2)
        {
            Case("Service rail",s*1.68f,1.65f,.168f,.276f,3.34f,.41f,satin);
            Part("Bus",s*1.68f,1.676f,-.047f,.065f,2.91f,.027f,violet);
            Case("Light baffle",s*1.33f,3.27f,-1.38f,.47f,.14f,3.61f,shell);
            Part("Light bank",s*1.33f,3.192f,-1.38f,.26f,.03f,3.4f,lamp);
            Part("Pad",s*1.21f,.016f,-1.77f,.05f,.019f,3.65f,violet);
        }
        dock.actuators=new Transform[3];
        for(int i=0;i<3;i++)
        {
            var q=Quaternion.Euler(0,0,120*i+30);
            var hub=new Vector3(0,1.5f,0);
            var basePoint=hub+q*Vector3.up*.964f;
            var elbow=hub+q*new Vector3(.17f,.655f,0);
            var pole=hub+q*Vector3.up*.364f;
            var pull=MountPoint("Magnetic slide");
            dock.actuators[i]=pull;
            Drum("Pole",pole-Vector3.forward*.542f,.081f,.031f,violet,true).transform.SetParent(pull,false);
            Drum("Collet",pole-Vector3.forward*.464f,.153f,.135f,rail,true).transform.SetParent(pull,false);
            Drum("Solenoid",pole-Vector3.forward*.164f,.116f,.702f,satin,true);
            Drum("Shoulder",basePoint,.354f,.68f,shell,true);
            Drum("Pin",basePoint-Vector3.forward*.358f,.17f,.057f,rail,true);
            Drum("Elbow",elbow-Vector3.forward*.175f,.262f,.223f,rail,true);
            Drum("Bearing",elbow-Vector3.forward*.298f,.144f,.035f,violet,true);
            void Link(Vector3 a,Vector3 b)
            {
                var c=(a+b)*.5f;
                var length=Vector3.Distance(a,b);
                var rot=Quaternion.FromToRotation(Vector3.up,b-a);
                Case("Manipulator",c.x,c.y,-.133f,.153f,length,.18f,shell).transform.rotation=rot;
                Part("Inlay",c.x,c.y,-.23f,.044f,length*.57f,.015f,rail).transform.rotation=rot;
            }
            Link(basePoint,elbow);
            Link(elbow,pole);
        }
        Readout(dock,new(0,.334f,.248f),lavender);
        Wash(-.5f,2.91f,-1.92f,5,4.76f,White);
    }

    static void Roots()
    {
        var knot=new GameObject("Root tangle").AddComponent<BoxCollider>();
        knot.transform.SetParent(room,false);
        knot.gameObject.tag="IgnitionInteractable";
        knot.size=new(.51f,2.07f,2.56f);
        knot.center=new(0,1.035f,0);
        var bark=Finish("Copper");
        var dark=Finish("Myrtle");
        var fern=Finish("Fern");
        // Growth escaping through a split floor grille.
        Part("Drain", -20.8f,.082f,16.1f,.8f,.017f,2.92f,rail);
        for(int i=0;i<17;i++)
            Part("Grating",-20.8f,.095f,14.8f+i*.16f,.71f,.02f,.07f,rubber);
        for(int i=0;i<12;i++)
        {
            var basePoint=new Vector3(.125f*Mathf.Sin(i),0,(i%6-2.5f)*.412f);
            for(int j=1;j<=4;j++)
            {
                float r=j*.25f;
                var p=new Vector3(.13f*Mathf.Sin(i+j),r*(1.9f+.28f*Mathf.Cos(i)),
                    (i%6-2.5f)*.412f*(1-.6f*r)+.48f*Mathf.Sin(i+j*1.3f));
                var dir=p-basePoint;
                float w=.159f-r*.117f;
                var stem=Case("Runner",0,0,0,w,dir.magnitude+.09f,w,i%3==1?dark:bark).transform;
                stem.SetParent(knot.transform,false);
                stem.localPosition=(p+basePoint)*.5f;
                stem.localRotation=Quaternion.FromToRotation(Vector3.up,dir);
                if(j>=2)
                {
                    var bud=Case("Shoot",0,0,0,.062f,.13f,.48f,j==4?fern:dark).transform;
                    bud.SetParent(knot.transform,false);
                    bud.localPosition=p+new Vector3(-.07f,.04f,0);
                    bud.localRotation=Quaternion.Euler(46*Mathf.Sin(i*j),27*Mathf.Cos(i+j),11);
                }
                basePoint=p;
            }
        }
        for(int j=0;j<3;j++)
        {
            Exhibit(garden,greenery,0,j*.55f,(j-1)*.64f,.27f,.68f,.32f);
            room.GetChild(room.childCount-1).SetParent(knot.transform,false);
        }
        knot.transform.position=new(-20.8f,.08f,16.1f);
    }
}
