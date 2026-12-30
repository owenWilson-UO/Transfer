using UnityEditor;
using System.Linq;
using UnityEditor.SceneManagement;
using static InductionRoute;
using UnityEngine;

public static partial class RelayBuilder
{
    // Keep the original wake room, timing gate, lower lab and ability puzzle.
    static void InductionHall()
    {
        foreach(string path in new[]{"Environment/Mesh","Environment/Water","Environment/lights",
            "Environment/Colliders/start","Environment/Colliders/pit","Environment/Colliders/after jump",
            "Environment/Colliders/wallrun","Environment/Colliders/after wall run","SlideObstacle","Tutorial/colliders"})
        {
            var old=GameObject.Find(path);
            if(old) old.SetActive(false);
        }
        var parent=room;
        room=new GameObject("B1   /   Induction hall").transform;
        room.SetParent(parent,false);
        void Deck(float x,float z0,float z1,float width,float y)
        {
            float mid=(z0+z1)/2,d=z1-z0;
            Part("Test deck",x,y-.51f,mid,width,1.02f,d,shell,true);
            Part("Traction surface",x,y+.003f,mid,width-.15f,.006f,d-.08f,floor);
            for(int s=-1;s<=1;s+=2)
            {
                Part("Sill",x+s*(width*.5f-.14f),y+.012f,mid,.084f,.012f,d-.07f,blue);
                Part("Bezel",x,y-.42f,mid+s*(d/2+.01f),width,.71f,.016f,rail);
                Part("Arrival light",x,y-.18f,mid+s*(d/2+.02f),width-.26f,.092f,.012f,blue);
            }
            for(float z=z0+2;z<z1-.1f;z+=2)
                Part("Panel seam",x,y+.007f,z,width-.45f,.003f,.019f,rail);
        }
        // A single tread per incline. The upper face, including its end
        // points, follows the slope so the capsule never hits a stair lip.
        void Ramp(float x,float w,float a,float b,float bottom,float top)
        {
            Vector3 delta=new(0,top-bottom,b-a);
            var rot=Quaternion.LookRotation(delta,Vector3.up);
            var mid=new Vector3(x,(top+bottom)/2,(a+b)/2);
            void Strip(string name,float offset,float height,float width,float thickness,Material m,bool solid=false)
            {
                var p=mid+rot*new Vector3(offset,height,0);
                Part(name,p.x,p.y,p.z,width,thickness,delta.magnitude,m,solid).transform.rotation=rot;
            }
            Strip("Return incline",0,-.15f,w,.3f,floor,true);
            for(int s=-1;s<=1;s+=2) Strip("Guide edge",s*(w/2-.16f),.008f,.09f,.012f,blue);
        }

        // The lines connect each launch point to the next. All markings
        // and wall panels are flush, with no extra physics geometry.
        void Line(float x0,float z0,float x1,float z1,float y,Material ink)
        {
            var v=new Vector3(x1-x0,0,z1-z0);
            var turn=Quaternion.LookRotation(v);
            int n=Mathf.Max(1,Mathf.RoundToInt(v.magnitude/1.4f));
            for(int i=0;i<n;i++)
            {
                var p=new Vector3(x0,y+.014f,z0)+v*((i+.5f)/n);
                Part("Pace marker",p.x,p.y,p.z,.086f,.009f,.78f,ink).transform.rotation=turn;
            }
        }
        void Carry(int side,float face,float a,float b)
        {
            float z=(a+b)/2,d=b-a;
            Part("Magnetic track",face+side*.46f,1.15f,z,.92f,7.4f,d,rail,true);
            for(int j=0;j<2;j++)
                Part("Live rail",face-side*.012f,.43f+3.66f*j,z,.024f,.088f,d-.08f,blue);
            int n=Mathf.RoundToInt(d/2.25f);
            for(int k=0;k<n;k++)
            {
                float at=a+(k+.5f)*d/n;
                Part("Wall pad",face-side*.011f,2.26f,at,.016f,3.42f,d/n-.042f,rubber);
                Part("Crown",face-side*.011f,4.52f,at,.016f,.59f,d/n-.042f,shell);
                for(int v=-1;v<=1;v+=2)
                    Part("Drive chevron",face-side*.024f,2.11f+v*.36f,at,.012f,.983f,.152f,blue)
                        .transform.rotation=Quaternion.Euler(-v*38,0,0);
            }
            Wash(face-side*1.8f,3.67f,z,10,7,Cold);
        }

        void Press(float x,float z,float width,float depth,string title)
        {
            // 1.40 m under the full collision surface, including the leading lip.
            Part("Compression seal",x,4.66f,z+depth/2,width,6.52f,depth,rail,true);
            Case("Pressure plate",x,2.64f,z-.018f,width-.06f,2.39f,.06f,shell);
            Part("Hot lip",x,1.445f,z-.043f,width,.09f,.068f,amber);
            for(int i=-4;i<=4;i++)
                Part("Hazard stripe",x+i*width*.093f,1.84f,z-.066f,width*.037f,.42f,.02f,rubber)
                    .transform.rotation=Quaternion.Euler(0,0,-30);
            for(int side=-1;side<=1;side+=2)
            {
                float post=x+side*(width/2-.28f);
                Part("Clutch",post,5.65f,z-.06f,.47f,4.38f,.14f,rubber);
                Part("Actuator",post,5.67f,z-.15f,.096f,3.35f,.05f,amber);
                Case("Latch",post,3.62f,z-.16f,.53f,.57f,.32f,satin);
                Part("Clearance light",post,1.414f,z+depth/2,.13f,.045f,depth-.04f,lamp);
            }
            Board(title,x,2.89f,z-.137f,width-.93f,amber,3.12f);
            Wash(x,.79f,z+.7f,4,2.1f,Warm);
        }

        // Calibration runway. The first landing is level and wider than
        // the opening. No precision strafe is needed to make the jump.
        Deck(0,Start,Takeoff,7,0);
        Runway(0,0,12.48f,1.34f,9.12f,blue);
        Chevrons(0,0,9,blue);
        Chevrons(0,0,17.94f,blue);
        Part("Jump line",0,.016f,Takeoff-.17f,6.52f,.014f,.14f,blue);
        Deck(-.25f,Landing,Practice,7.5f,0);
        Line(0,Landing+.45f,-1.34f,31,0,amber);
        Chevrons(-1.48f,0,31.54f,amber);
        Press(-.25f,Shutter,7.5f,Clear-Shutter,"02     /     SLIDE");

        // First wall is a rehearsal. Miss the entry and the low lane
        // brings you back to the very same crossover without a restart.
        Line(-1.52f,Clear,-3.31f,44,0,blue);
        Chevrons(-3.25f,0,44.82f,blue);
        Carry(-1,LeftFace,Clear,Crossing);
        Deck(-.25f,Practice,51.1f,7.5f,-.78f);
        Ramp(-.25f,7.5f,51.1f,Crossing,-.78f,0);
        Chevrons(-.25f,-.78f,48.6f,blue);

        // A full landing for a walk-up start, with a faster diagonal
        // line for a push-off from the first wall.
        Deck(-.55f,Crossing,Launch,7.1f,0);
        Chevrons(-2.95f,0,56.85f,blue,42);
        Line(-2.1f,57.85f,2.13f,63.92f,0,blue);
        Chevrons(2.16f,0,65.65f,blue);
        Carry(1,RightFace,60.2f,Catch);
        Deck(.17f,Catch,82.5f,7.2f,-.37f);
        Ramp(.17f,7.2f,82.5f,85.8f,-.37f,0);
        Deck(.17f,85.8f,Exit,7.2f,0);

        // A choice on the way out. Carry the right wall's momentum
        // under a second press or peel left through the open arch.
        Press(1.88f,FastGate,3.78f,2.12f,"SLIDE");
        Chevrons(2,-.37f,80.3f,amber);
        Chevrons(-.9f,-.37f,80.27f,blue,-26);
        Chevrons(0,0,91.6f,blue);
        Board("EXIT", -1.65f,3.94f,FastGate,3.11f,blue);
        // Observation gallery and a shared service trench below the tests.
        Part("Service trench",0,-6.7f,51.5f,18,.4f,89,rail,true);
        foreach(int z in new[]{7,96})
        {
            Part("Airlock crown",0,5.76f,z,6,4.22f,.31f,rail,true);
            Part("Threshold",0,-3.82f,z,6,7.58f,.3f,rail,true);
            Part("Door header",0,3.77f,z==7?7.17f:95.83f,5.64f,.073f,.042f,blue);
        }
        Part("Roof",0,8.1f,51.5f,18,.36f,89,shell,true);
        for(int s=-1;s<=1;s+=2)
        {
            Part("Outer wall",s*9,1,51.5f,.52f,15,89,rail,true);
            Part("Start reveal",s*6,1,7.19f,6,15,.38f,shell,true);
            Part("Exit reveal",s*6,1,95.81f,6,15,.38f,shell,true);
            Part("Cable chase",s*6.8f,-4.8f,51.5f,1.4f,2.4f,89,rubber);
            Part("Depth strip",s*6.35f,-3.54f,51.5f,.19f,.08f,89,amber);
            for(int i=0;i<11;i++)
            {
                float z=11.5f+8*i;
                Part("Ceramic cladding",s*8.66f,.3f,z,.14f,6.65f,7.9f,shell);
                Part("Observation slit",s*8.56f,4.94f,z,.13f,2.35f,7.86f,rubber);
                Part("Window light",s*8.45f,5.94f,z,.07f,.071f,7.2f,lamp);
                Part("Mullion",s*8.41f,4.94f,z,.11f,2.34f,.12f,satin);
                Part("Service column",s*8.27f,.48f,z-3.94f,.62f,14.8f,.33f,rail);
                Part("Luminaire",s*3.8f,7.77f,z,.43f,.21f,6.6f,lamp);
                if(s>0) {
                    Part("Roof truss",0,7.54f,z-3.94f,17,.58f,.42f,rail);
                    if(i%2==0) Wash(0,5.5f,z,13,11,White);
                }
            }
        }

        // Sunken plant beds frame the launch. The second half opens
        // vertically onto two suspended test cells on alternating sides.
        for(int s=-1;s<=1;s+=2)
        {
            Part("Nursery tray",s*6.39f,-1.52f,17.6f,3.82f,1.72f,19,rail,true);
            Part("Nursery glass",s*4.62f,1.88f,17.6f,.05f,5.9f,19,window,true).tag="NoWallRun";
            Part("Nursery lamps",s*6.35f,4.85f,17.6f,2.72f,.144f,18,shell);
            for(int i=0;i<4;i++) Bed(s*5.53f,-.67f,10.9f+4.46f*i,false,4.2f);
            Part("Reflector",s*5.72f,4.76f,17.6f,.55f,.05f,17.43f,lamp);
            for(int i=0;i<5;i++)
                Part("Partition",s*4.66f,1.73f,8.68f+4.46f*i,.17f,6.12f,.25f,shell);
            Part("Sample rail",s*4.64f,1.3f,17.6f,.1f,.09f,18,satin);
            for(int i=0;i<3;i++)
            {
                float z=29+i*3.65f;
                Case("Pump cabinet",s*6.25f,1.22f,z,3.65f,6.49f,3.44f,shell,true);
                Part("Heat sink",s*4.41f,1.93f,z,.08f,3.9f,2.87f,rail);
                for(int k=0;k<5;k++)
                    Part("Exhaust",s*4.35f,1.88f,z-1+k*.49f,.08f,3.63f,.11f,k==0?amber:satin);
            }
            float at=s>0?48.4f:71.5f;
            for(int i=-1;i<=1;i++)
            {
                float x=s*6.3f,z=at+i*5.12f;
                Case("Suspended test cell",x,.2f,z,3.91f,11.7f,4.38f,shell,true);
                Case("Isolation chamber",x-s*1.92f,1.24f,z,.34f,6.6f,3.83f,rail);
                Part("Inspection glass",x-s*2.11f,1.5f,z,.04f,5.58f,3.28f,rubber);
                for(int j=-1;j<=1;j++)
                    Part("Scan column",x-s*2.14f,1.66f,z+j*.83f,.03f,4.68f-.72f*Mathf.Abs(j),.094f,j==0?lamp:blue);
                Part("Isolation seam",x-s*2.16f,-1.26f,z,.025f,.095f,3.26f,blue);
                if(i==-1)
                {
                    Case("Index backing",x,1.97f,z-2.21f,3.37f,4.12f,.15f,rail);
                    Sign(s>0?"03":"04",x,2.16f,z-2.31f,13,Color.white);
                    Part("Stage line",x,.88f,z-2.32f,2.56f,.083f,.036f,blue);
                }
            }
        }
        foreach(var sign in new[]{("01    /    JUMP",0f,18.9f),("03    /    LEFT WALL",-.54f,45.8f),
            ("04    /    RIGHT WALL",-.63f,66.9f)})
        {
            Board(sign.Item1,sign.Item2,4.42f,sign.Item3,6.14f,blue);
            for(int s=-1;s<=1;s+=2)
                Part("Hanger",sign.Item2+s*2.55f,6.31f,sign.Item3,.065f,3.07f,.07f,rail);
        }
        room=parent;
    }

    // Replace only the hall, preserving the wake room, lab and scene references.
    public static void BakeInduction()
    {
        if(!Application.isBatchMode) throw new System.InvalidOperationException("Batch only");
        var scene=EditorSceneManager.OpenScene("Assets/Scenes/Owen/IntroSequence.unity");
        room=scene.GetRootGameObjects().Single(g=>g.name==Group).transform;
        var old=room.Cast<Transform>().Single(t=>t.name=="B1   /   Induction hall");
        Object.DestroyImmediate(old.gameObject);
        bevel=AssetDatabase.LoadAssetAtPath<Mesh>("Assets/Lab/Panel.asset");
        shell=Finish("Lab white");rail=Finish("Carbide");rubber=Finish("Seal");satin=Finish("Alloy");
        blue=Finish("TransferBlue");amber=Finish("IgnitionAmber");lamp=Finish("Light");floor=Finish("Deck");
        window=Finish("Safety glass");glass=Finish("Glass");leaf=Finish("Chlorophyll");
        garden=AssetDatabase.LoadAssetAtPath<Mesh>("Assets/Lab/Hydroponics.asset");
        greenery=new[]{Finish("Myrtle"),Finish("Fern"),Finish("Lime"),Finish("Veins")};
        InductionHall();
        foreach(var r in room.GetChild(room.childCount-1).GetComponentsInChildren<MeshRenderer>())
            if(!r.GetComponent<TMPro.TMP_Text>())
                GameObjectUtility.SetStaticEditorFlags(r.gameObject,StaticEditorFlags.BatchingStatic);
        if(!EditorSceneManager.SaveScene(scene)) throw new System.Exception("Unable to save induction hall");
    }
}
