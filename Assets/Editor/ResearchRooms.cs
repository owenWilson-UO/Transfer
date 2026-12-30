using UnityEngine;
using static UnityEngine.Mathf;
using Effect=AbilityFX.Effect;

public static partial class RelayBuilder
{
    // All dimensions are local to the test rig. Keep the entry, sample
    // benches and exit physically separate from the grant trigger.
    static void ResearchRoom(EquipmentDock dock,Effect type)
    {
        bool arc=type==Effect.Transfer,fire=type==Effect.Ignition;
        float left=arc?-1.58f:fire?-3.03f:-2.15f;
        float right=arc?5.12f:fire?2.86f:5.35f;
        float width=right-left,mid=(right+left)*.5f;
        float depth=arc?5.59f:fire?7.75f:7.18f;
        float height=arc?3.32f:fire?3.03f:3.68f;
        float door=arc?.69f:0, half=arc?1.72f:1.44f;
        float ceiling=arc?2.57f:fire?2.39f:2.71f;
        var color=arc?blue:fire?amber:violet;
        var tint=arc?Cold:fire?Warm:new Color(.73f,.54f,1);
        var panel=Finish("Glazed enamel");
        var z=-depth;
        void Wall(string name,float x,float y,float d,float w,float h,float thickness,Material material)
        {
            Part(name,x,y,d,w,h,thickness,material,true).tag="NoWallRun";
        }
        // Full walls with observation windows flank the pressure doorway.
        Wall("Lab ceiling",mid,height+.075f,(z+.57f)*.5f,width+.19f,.15f,depth+.75f,panel);
        Wall("Bulkhead",mid,(height+ceiling)*.5f,z,width+.22f,height-ceiling,.28f,shell);
        for(int s=-1;s<=1;s+=2)
        {
            float edge=door+s*half;
            float side=s<0?left:right;
            float span=Abs(side-edge),x=(edge+side)*.5f;
            Wall("Kick plate",x,.463f,z,span,.93f,.28f,rail);
            Wall("Window",x,1.56f,z,span,1.28f,.075f,window);
            Wall("Window head",x,(ceiling+2.17f)/2,z,span,ceiling-2.17f,.27f,shell);
            Wall("Pressure jamb",edge,ceiling*.5f,z,.24f,ceiling,.55f,rail);
            Part("Inset lamp",edge,1.34f,z-.284f,.05f,1.72f,.018f,color);
            Case("Shoe",edge,.217f,z,.32f,.434f,.67f,shell);
            Part("Line",x,.79f,z-.155f,span,.045f,.028f,color);
            Part("Mullion",x,1.545f,z,.056f,1.35f,.13f,satin);
            Part("Frosting",x,1.18f,z-.048f,span,.044f,.013f,satin);
            Case("Sill",x,.91f,z,span,.095f,.385f,shell);
            Case("Upright",side,height*.5f,z,.23f,height,.45f,shell);
            for(int i=0;i<4;i++)
            {
                Part("Threshold hash",edge-s*(.26f+i*.123f),.027f,z,.067f,.012f,.288f,color)
                    .transform.rotation=Quaternion.Euler(0,s*32,0);
            }
        }
        Part("Pressure seal",door,.011f,z,2*half,.019f,.36f,rubber);
        Part("Entry guidance",door,.026f,z+.165f,2*half,.01f,.021f,lamp);
        Case("Department",door,ceiling+.246f,z-.135f,half*2+.35f,.5f,.38f,rail);
        Sign(arc?"01    /    PHASE RESEARCH":fire?"02    /    THERMAL BOTANY":"03    /    MAGNETICS",
            door,ceiling+.25f,z-.337f,1.59f,White);
        Part("Department line",door,ceiling+.024f,z-.334f,half*2,.025f,.014f,color);
        Wall("Services",left,height/2,(z+.54f)/2,.18f,height,depth+.54f,panel);
        float to=fire?-3.75f:.66f;
        Wall("Research wall",right,height*.5f,(z+to)/2,.2f,height,to-z,shell);
        Part("Inspection rail",right-.114f,.248f,(z+to)/2,.066f,.34f,to-z,rail);
        for(int j=0;j<3;j++)
        {
            float line=z+1.13f+j*1.39f;
            Part("Duct",mid,height-.043f,line,width-.2f,.086f,.48f,rail);
            Part("Diffuser",mid,height-.09f,line,width-.61f,.025f,.204f,lamp);
        }
        Wash(door,ceiling-.29f,z+.82f,5.1f,4.6f,White);
        Wash(mid,2.23f,z-1.33f,4.6f,3.1f,White);
        Wash(right-1.31f,2.36f,z+2.2f,4.46f,3.65f,tint);
        if(fire)
        {
            // Three cultivation trials under the same lamps, ranging from
            // healthy growth through carbonised stalks. Exit to the root drain.
            Case("Test island",2.13f,.453f,-5.67f,1.24f,.91f,3.47f,shell,true);
            Case("Refractory top",2.13f,.938f,-5.67f,1.285f,.092f,3.49f,rail);
            Case("Fume hood",2.13f,2.52f,-5.67f,1.32f,.206f,3.55f,satin);
            Glaze(1.535f,1,-5.67f,3.37f,1.44f);
            for(int i=0;i<3;i++)
            {
                float d=-6.76f+i*1.09f;
                Drum("Assay heater",new(2.12f,1.02f,d),.86f,.1f,rubber);
                Drum("Heater element",new(2.12f,1.078f,d),.76f,.035f,i==0?leaf:amber);
                Drum("Soil",new(2.12f,1.104f,d),.69f,.025f,rubber);
                Drum("Radiant lamp",new(2.12f,2.36f,d),.58f,.14f,rail);
                Drum("Emitter",new(2.12f,2.281f,d),.51f,.031f,i==0?lamp:amber);
                if(i<2) Exhibit(garden,greenery,2.12f,1.119f,d,.218f,i==0?.7f:.39f,.181f);
                else for(int j=0;j<9;j++)
                {
                    float h=.29f+.18f*Sin(j*7);
                    Case("Charred stalk",2.12f+.15f*Sin(j*2),1.105f+h/2,d+.19f*Cos(j*2),.037f,h,.046f,rubber)
                        .transform.rotation=Quaternion.Euler(j*3-14,0,24*Cos(j));
                }
                Case("Sensor",1.503f,.686f,d,.063f,.19f,.71f,rail);
                Part("Reading",1.466f,.688f,d,.014f,.04f,.136f+.165f*i,i==0?leaf:amber);
            }
            Wash(2,1.79f,-4.94f,2.48f,1.56f,Warm);
            for(int i=0;i<3;i++)
                Drum("Coolant",new(-2.74f+.18f*i,1.47f,-3.34f),.111f,2.91f,i==1?satin:Finish("Copper"));
            return;
        }

        // Solid side-mounted test rigs sit outside the player's through lane.
        float desk=right-.71f;
        Case("Instrument rack",desk,.468f,-3.08f,1.28f,.93f,4.61f,shell,true);
        Case("Bedplate",desk,.945f,-3.08f,1.34f,.126f,4.71f,rail);
        Case("Glazed screen",right-.153f,1.872f,-3.08f,.126f,1.61f,4.59f,rubber);
        for(int k=0;k<6;k++)
        {
            float d=-5+k*.76f;
            Part("Wave scale",right-.227f,1.857f,d,.025f,1.22f,.021f,satin);
            for(int j=0;j<3;j++)
                Part("Trace",right-.247f,1.59f+j*.26f+.12f*Sin(k*4+j),d,.023f,.022f,.64f,j==1?color:satin);
            Part("Drawer",desk-.651f,.476f,d,.063f,.638f,.693f,panel);
            Part("Latch",desk-.694f,.674f,d,.03f,.036f,.363f,rail);
        }
        // Bench readouts face the aisle.
        var table=MountPoint("Station data");
        Case("Monitor",0,1.61f,0,1.99f,1.01f,.096f,rail).transform.SetParent(table,false);
        Sign(arc?"TRANSIT TIME":"LOAD TEST",0,1.91f,-.062f,1.31f,White);
        room.GetChild(room.childCount-1).SetParent(table,false);
        Sign(arc?"0.018  ms":"480  kg",0,1.57f,-.062f,2.06f,tint);
        room.GetChild(room.childCount-1).SetParent(table,false);
        Part("Progress",0,1.281f,-.062f,1.6f,.022f,.015f,color).transform.SetParent(table,false);
        table.localPosition=new(right-.453f,.37f,-2.95f);
        table.localRotation=Quaternion.Euler(0,90,0);
        if(arc)
        {
            // Time a phase tracer across a bank of induction gates.
            for(int i=0;i<3;i++)
            {
                float d=-4.59f+i*1.54f;
                Case("Receiver",desk,1.19f,d,.865f,.32f,.264f,satin);
                Drum("Gate",new(desk,1.589f,d),.897f,.154f,rail,true);
                Drum("Phase marker",new(desk,1.589f,d-.085f),.742f,.026f,blue,true);
                Drum("Membrane",new(desk,1.589f,d-.105f),.647f,.017f,rubber,true);
                Drum("Exciter",new(desk,1.589f,d-.125f),.174f,.083f,lamp,true);
            }
            Case("Pulse rail",desk,1.192f,-3.05f,.19f,.183f,3.61f,blue);
            dock.sample=Drum("Phase tracer",new(desk,1.59f,-3),.169f,.182f,lamp,true).transform;
            dock.travel=new(0,0,1.51f);
            Chevrons(2.82f,0,-1.64f,blue,0);
            // Continue the chamber into the warp lane. The central sightline
            // to the shaft opening above the landing stays unobstructed.
            Wall("Return",4.61f,1.56f,.46f,1.02f,3.12f,.24f,shell);
            Case("Return light",4.16f,1.52f,.32f,.069f,2.71f,.038f,blue);
            Case("Alignment beam",2.844f,2.65f,.42f,2.55f,.265f,.24f,rail);
            Sign("WARP   /   TEST LANE",2.827f,2.651f,.283f,1.02f,White);
        }
        else
        {
            Case("Bridge",desk,2.843f,-3.12f,1.16f,.27f,4.64f,rail);
            for(int j=0;j<3;j++)
            {
                float d=-4.63f+1.5f*j;
                Drum("Lift socket",new(desk,2.629f,d),.82f,.212f,satin);
                Drum("Lift coil",new(desk,2.491f,d),.617f,.106f,violet);
                Drum("Balance",new(desk,1.05f,d),.94f,.122f,rail);
                Drum("Field",new(desk,1.135f,d),.758f,.061f,violet);
                var load=MountPoint("Load");
                Case("Test weight",0,0,0,.583f,.613f,.583f,satin).transform.SetParent(load,false);
                Case("Harness",0,0,0,.601f,.109f,.601f,violet).transform.SetParent(load,false);
                load.localPosition=new(desk,j==1?1.83f:1.47f,d);
                if(j==1) dock.sample=load;
            }
            dock.travel=new(0,.277f,0);
            Chevrons(3.25f,0,-2.2f,violet,0);
            Wall("Return",4.99f,1.732f,.55f,.71f,3.46f,.22f,shell);
            Case("Return light",4.71f,1.7f,.42f,.066f,3.12f,.034f,violet);
            Case("Link header",3.43f,3.112f,.554f,2.43f,.359f,.21f,rail);
            Sign("LINK   /   TEST LANE",3.43f,3.111f,.431f,1.08f,White);
        }
    }
}
