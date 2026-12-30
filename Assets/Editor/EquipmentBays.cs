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
            pickup.transform.position=new(1.22f,-30.81f,83.62f);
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
            Cabinet(pickup,"01","TRANSFER",new(1.85f,-32.16f,81.65f),180,blue,Cold);
        }
        if(stage=="Level1")
        {
            var trigger=new GameObject("Thermal cutter").AddComponent<BoxCollider>();
            trigger.transform.SetParent(room,false);
            trigger.transform.position=new(-25.48f,1.38f,16.32f);
            trigger.size=new(2.9f,2.6f,1.75f);
            trigger.isTrigger=true;
            var pickup=trigger.gameObject.AddComponent<IgnitionAbilityPickup>();
            var runner=new SerializedObject(Object.FindAnyObjectByType<TransferThrowable>());
            Set(pickup,"playerUpgradeData",runner.FindProperty("upgradeData").objectReferenceValue);
            Set(pickup,"it",Object.FindAnyObjectByType<IgnitionThrowable>());
            Cabinet(pickup,"02","IGNITION",new(-25.48f,.08f,18.37f),0,amber,Warm);
            Bed(-27.79f,.085f,17.04f,false,2.96f);
            Bed(-23.13f,.085f,18.32f,false,1.5f);
            Roots();
        }
        if(stage=="Level2")
        {
            var pickup=Object.FindAnyObjectByType<PsylinkAbilityPickup>();
            RetireDisplay(pickup);
            pickup.transform.position=new(24.4f,-16.64f,104.7f);
            PrefabUtility.RecordPrefabInstancePropertyModifications(pickup.transform);
            Cabinet(pickup,"03","PSYLINK",new(24.4f,-17.99f,106.65f),0,violet,new(.76f,.52f,1));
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

    static void Cabinet(MonoBehaviour trigger,string id,string title,Vector3 position,float yaw,Material color,Color tint)
    {
        var parent=room;
        Transform Node(string name)
        {
            var t=new GameObject(name).transform;
            t.SetParent(room,false);
            return t;
        }
        room=Node(title+"   /   Tool locker");
        var dock=room.gameObject.AddComponent<EquipmentDock>();
        dock.pickup=trigger;
        Case("Housing",0,1.16f,.08f,2.8f,2.32f,.62f,shell);
        Part("Locker collision",0,1.15f,-.1f,2.8f,2.3f,.95f,rail,true).GetComponent<Renderer>().enabled=false;
        room.Find("Locker collision").tag="NoWallRun";
        Case("Foot",0,.14f,-.11f,2.65f,.28f,.72f,rubber);
        Case("Recess",0,1.3f,-.237f,1.96f,1.23f,.085f,rail);
        Case("Backing",0,1.31f,-.287f,1.78f,1.04f,.035f,rubber);
        for(int i=-4;i<=4;i++)
            Part("Channels",0,1.31f+i*.108f,-.31f,1.73f,.012f,.015f,rail);
        Case("Header",0,2.07f,-.33f,2.64f,.364f,.43f,rubber);
        Sign(title,0,2.07f,-.552f,2.1f,White);
        Sign(id,-1.07f,2.07f,-.552f,1.9f,tint);
        for(int i=0;i<3;i++)
            Part("Code",.98f+.085f*i,2.07f,-.555f,.04f,.14f,.01f,color).transform.localRotation=Quaternion.Euler(0,0,-21);
        Part("Work light",0,1.875f,-.45f,1.55f,.025f,.12f,lamp);
        Case("Sill",0,.57f,-.346f,2.64f,.27f,.43f,rail);
        Sign("SEALED",0,.57f,-.566f,1.14f,tint);
        dock.indicator=room.GetChild(room.childCount-1).GetComponent<TMPro.TMP_Text>();
        dock.carrier=Node("Extraction tray");
        dock.clamps=new Transform[4];
        for(int s=-1;s<=1;s+=2)
        {
            Case("Rail",s*1.126f,1.3f,-.34f,.374f,1.23f,.43f,shell);
            Case("Index",s*1.13f,1.3f,-.558f,.112f,.87f,.032f,rail);
            Part("Bus",s*1.13f,1.3f,-.58f,.04f,.73f,.016f,color);
            Part("Latch",s*.78f,.57f,-.568f,.76f,.017f,.015f,color);
            for(int i=0;i<9;i++) Part("Exhaust",s*(.66f+.064f*i),.342f,-.235f,.034f,.109f,.02f,rail);
            var cover=Node("Shield");
            if(s<0) dock.leftCover=cover;else dock.rightCover=cover;
            Part("Glazing",s*.46f,1.3f,-.49f,.92f,1.16f,.016f,window).transform.SetParent(cover,false);
            Part("Lip",s*.016f,1.3f,-.505f,.029f,1.16f,.014f,satin).transform.SetParent(cover,false);
            for(int j=0;j<2;j++)
            {
                var jaw=Node("Retainer");
                jaw.SetParent(dock.carrier,false);
                jaw.localPosition=new((j-.5f)*(title=="PSYLINK"?.35f:.74f),s*.265f,.036f);
                dock.clamps[(s+1)+j]=jaw;
                Case("Jaw",0,-s*.061f,0,.082f,.17f,.15f,satin).transform.SetParent(jaw,false);
                Part("Sensor",0,-s*.061f,-.078f,.039f,.048f,.012f,color).transform.SetParent(jaw,false);
            }
        }
        dock.carrier.localPosition=new(0,1.31f,-.34f);
        Wash(0,1.23f,-.91f,1.58f,.65f,tint);
        dock.taskLight=room.GetChild(room.childCount-1).GetComponent<Light>();
        Wash(-1.65f,2.64f,-1.85f,5.2f,3.6f,White);
        room.SetPositionAndRotation(position,Quaternion.Euler(0,yaw,0));
        room=parent;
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
