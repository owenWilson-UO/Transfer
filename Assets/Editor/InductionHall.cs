using UnityEditor;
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
        void Carry(int s,float z0,float z1)
        {
            float mid=(z0+z1)*.5f,d=z1-z0;
            Part("Magnetic track",s*3.23f,1.5f,mid,.76f,7,d,rail,true);
            for(int j=0;j<2;j++)
                Part("Live rail",s*2.84f,.35f+3.46f*j,mid,.024f,.085f,d-.2f,blue);
            for(int k=0;k<7;k++)
            {
                float z=z0+(k+.5f)*d/7;
                Part("Wall pad",s*2.84f,2.08f,z,.015f,3.17f,d/7-.04f,rubber);
                for(int v=-1;v<=1;v+=2)
                    Part("Drive chevron",s*2.821f,2.03f+v*.395f,z,.019f,1.04f,.176f,blue)
                        .transform.rotation=Quaternion.Euler(-v*38,0,0);
            }
            Wash(s,3.6f,mid,9,6,Cold);
        }
        Deck(0,7,17,6,0);
        Chevrons(.8f,0,14.4f,blue);
        Deck(.94f,20,33,5.9f,.12f);
        Chevrons(.94f,.12f,25.75f,amber);
        // Deep shutter. A runner can slide under it or crouch through.
        Part("Pressure seal",.94f,4.71f,30,6.1f,6.42f,2.9f,rail,true);
        Part("Shutter",.94f,3.47f,28.52f,5.76f,3.68f,.08f,shell);
        Part("Hot lip",.94f,1.56f,28.49f,6,.12f,.08f,amber);
        for(int i=-4;i<=4;i++)
            Part("Hazard stripe",.94f+i*.6f,1.94f,28.46f,.23f,.48f,.02f,rubber)
                .transform.rotation=Quaternion.Euler(0,0,-28);
        Deck(-.22f,33,43,6,0);
        Chevrons(-1.92f,0,40.3f,blue);
        Carry(-1,42.94f,55.22f);
        Deck(0,55.22f,64.7f,5.85f,-.09f);
        Chevrons(-.69f,-.09f,57.66f,blue,37);
        Chevrons(1.94f,-.09f,62.13f,blue);
        Carry(1,64.7f,78.2f);
        Deck(0,78.2f,96,6,-.01f);
        Chevrons(0,-.01f,84,blue);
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
        // The observation bays break up the long sight line. Recessed
        // lighting marks the slide bay in amber and the contact bays in blue.
        for(int i=0;i<4;i++)
        {
            float z=new[]{19f,30f,55f,78f}[i];
            Material cue=i==1?amber:blue;
            for(int s=-1;s<=1;s+=2)
            {
                float x=6.85f*s;
                Case("Observation bay",x,1.83f,z,2.84f,6.26f,4.46f,rail,true);
                Case("Bay face",x,1.21f,z-2.22f,2.75f,4.96f,.21f,shell);
                Case("Equipment recess",x,1.16f,z-2.35f,2.42f,4.42f,.12f,rubber);
                Part("Bay light",x,2.97f,z-2.43f,1.94f,.072f,.03f,cue);
                Sign("0"+(i+1),x,1.55f,z-2.45f,10,Color.white);
                for(int j=0;j<4;j++)
                    Part("Return vent",x,.06f+j*.13f,z-2.44f,1.68f,.049f,.02f,satin);
                Part("Rail",s*5.41f,1.71f,z,.078f,.084f,4.25f,cue);
                Part("Truss",s*4.66f,5.85f,z,.46f,4.26f,.56f,rail)
                    .transform.rotation=Quaternion.Euler(0,0,s*26);
                Wash(s*4.16f,2.4f,z-3.66f,6,5,i==1?Warm:Cold);
            }
        }
        foreach(var item in new[]{("01    /    JUMP",16f),("02    /    SLIDE",28.2f),("03    /    WALL RUN",42f),("04    /    TRANSIT",91f)})
        {
            float x=item.Item2==28.2f?.94f:0;
            float h=x==0?4.86f:3.44f;
            Board(item.Item1,x,h,item.Item2,5.84f,x==0?blue:amber);
            if(x==0) for(int s=-1;s<=1;s+=2)
                Part("Hanger",s*2.55f,6.55f,item.Item2,.065f,2.6f,.07f,rail);
        }
        room=parent;
    }
}
