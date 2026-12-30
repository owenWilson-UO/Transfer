using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;

public static partial class RelayBuilder
{
    static Material leaf, frost, satin;
    static void Wash(float x,float y,float z,float range,float power,Color tint)
    {
        var l=new GameObject("Recessed light").AddComponent<Light>();
        l.transform.SetParent(room);
        l.transform.position=new(x,y,z);
        l.type=LightType.Point;
        l.color=tint;
        l.range=range;
        l.intensity=power;
    }
    static void Exhibit(Mesh mesh,Material[] set,float x,float y,float z,float w,float h,float depth)
    {
        var o=new GameObject(mesh.name,typeof(MeshFilter),typeof(MeshRenderer));
        o.transform.SetParent(room);
        o.transform.position=new(x,y,z);
        o.transform.localScale=new(w,h,depth);
        o.GetComponent<MeshFilter>().sharedMesh=mesh;
        o.GetComponent<MeshRenderer>().sharedMaterials=set;
    }

    static void Frame(float z,string name,Material accent)
    {
        Part("Portal / "+name,0,7.3f,z,24,3.4f,1.25f,shell,true);
        Part("Dark reveal",0,6.92f,z-.64f,17.4f,2,.08f,rubber);
        Part("Reflector",0,5.63f,z-.61f,20,.07f,.14f,accent);
        Sign(name,0,6.89f,z-.715f,10,Color.white);
        for(int s=-1;s<=1;s+=2)
        {
            Part("Spine",s*11.5f,2.8f,z,1,5.6f,1.23f,rail,true);
            Part("Ceramic flange",s*11.39f,2.78f,z-.635f,.69f,5.49f,.06f,shell);
            Part("Signal",s*11.03f,2.8f,z-.68f,.11f,5.5f,.05f,accent);
            for(int j=0;j<5;j++)
                Part("Index",s*(7.1f+j*.22f),6.92f,z-.699f,.12f,.83f,.03f,j<2?accent:rail)
                    .transform.rotation=Quaternion.Euler(0,0,-21);
        }
    }
    static void Chambers()
    {
        var plants=Specimens.Plant();
        var ice=Specimens.Ice();
        icicles=Specimens.Ice(true);
        leaf=Surface("Chlorophyll","87EC64",0,.3f,1.3f);
        frost=Surface("Cold strip","75F1FF",0,.3f,1.7f);
        satin=Surface("Alloy","95A4AE",.57f,.55f);
        Material[] bot={Surface("Myrtle","297051",.024f,.46f),Surface("Fern","58974D",.04f,.42f),
            Surface("Lime","94B55F",.015f,.44f),Surface("Veins","A5C185",0,.47f)};
        Material[] cryo={Surface("Ice dark","8BAEB4",.24f,.76f),Surface("Ice mid","B5D2D9",.19f,.87f),
            Surface("Ice pale","EBF8FF",.07f,.6f),Surface("Ice tips","FFFFFF",.1f,.59f)};
        Detail("Blade",bot);
        Detail("Rime",cryo);
        Frame(14.9f,"01     /     BOTANY",leaf);
        Frame(52,"02     /     CRYOGENICS",frost);
        Frame(86.5f,"03     /     THERMAL",amber);
        for(int s=-1;s<=1;s+=2)
        {
            // Side galleries are clear of the run surfaces below them.
            for(int i=0;i<18;i++)
            {
                float z=1+i*6;
                bool cold=z>51 && z<86;
                var accent=cold?frost:z>86?amber:leaf;
                Part("Frame rib",s*11.48f,6.3f,z+2.96f,1,5.36f,.19f,shell);
                Part("Ceiling spine",s*6,8.81f,z+2.96f,12,.33f,.24f,shell);
                Part("Inset ceiling",s*2.13f,8.93f,z,4.2f,.085f,5.67f,ceramic);
                Part("Soffit",s*8.38f,8.96f,z,4.11f,.06f,5.67f,satin);
                Part("Eave",s*10.78f,7.71f,z,2.31f,.33f,5.84f,shell);
                Part("Grow rail",s*10.19f,7.51f,z,.35f,.12f,5.43f,lamp);
                Part("Tray",s*10.9f,3.93f,z,2.18f,.49f,5.84f,shell);
                Part("Drip edge",s*9.79f,3.84f,z,.08f,.12f,5.84f,rail);
                Part("Indicator",s*9.78f,4.06f,z,.05f,.05f,5.48f,accent);
                Glaze(s*9.82f,4.15f,z,5.89f,1.67f);
                if(z<86)
                {
                    Exhibit(cold?ice:plants,cold?cryo:bot,s*10.81f,4.17f,z,.87f,1.17f+(i%3)*.23f,1.05f);
                    if(cold) Exhibit(icicles,cryo,s*10.7f,7.64f,z,1,-.49f,.89f);
                }
                else
                    for(int j=0;j<7;j++)
                        Part("Heat exchanger",s*11.03f,5.69f,z-2.35f+j*.77f,.76f,2.91f,.56f,j%3==1?amber:rail);
                if(i%2==0)
                    Wash(s*9.42f,6.36f,z,9,12,cold?new Color(.29f,.72f,1):z<86?new Color(.86f,1,.64f):new Color(1,.42f,.19f));
            }
            // Hydroponic islands flank the first approach without narrowing the lanes.
            foreach(float z in new[]{4.7f,11.45f,38.8f})
            {
                float x=s*(z<15?7.03f:8.94f);
                Part("Planter",x,.58f,z,2.54f,1.16f,4.85f,shell,true);
                Part("Drain",x,1.17f,z,2.39f,.07f,4.74f,rail);
                Part("Irrigation",x,1.02f,z-2.434f,2.32f,.056f,.044f,leaf);
                Exhibit(plants,bot,x,1.18f,z,.92f,1.12f,.89f);
            }
            for(int i=0;i<3;i++)
            {
                float z=19.6f+i*5.2f;
                Exhibit(plants,bot,s<0?-4.75f:2.71f,-3.97f,z,1.34f,2.28f,1);
                Exhibit(ice,cryo,s<0?-3.46f:4,-4.51f,z+44.1f,1.64f,1.16f,1.41f);
            }
            for(int j=0;j<2;j++)
            {
                float x=s*9.38f;
                float z=j==0?55.81f:81.78f;
                Part("Freezer",x,.33f,z,3,.66f,4.26f,shell,true);
                Part("Thermal break",x,.58f,z-2.14f,2.8f,.08f,.04f,frost);
                Exhibit(ice,cryo,x,.65f,z,1.13f,1.64f,.89f);
                Wash(x-s*1.97f,2.66f,z-1.4f,7,11,new(.25f,.68f,1));
            }
            for(int k=0;k<13;k++)
            {
                float z=k*8.32f;
                Part("Service base",s*11.93f,.27f,z,.13f,.54f,8.25f,rail);
                Part("Wall washer",s*11.85f,.49f,z,.046f,.056f,4.8f,lamp);
            }
        }

        // Three staggered jump targets between the wall-run lane and the detour.
        for(int i=0;i<3;i++)
        {
            float x=i==1?-1.4f:-3.12f, z=19.45f+i*5.59f;
            float top=i==1?1.1f:.52f;
            Part("Suspended step",x,top-1.2f,z,3.13f,2.4f,3.13f,shell,true);
            Part("Seam",x,top-.47f,z,3.15f,.32f,3.15f,rail);
            Part("Lip",x,top-.15f,z-1.574f,3.04f,.082f,.03f,blue);
            Part("Tread plate",x,top+.003f,z,2.87f,.006f,2.87f,floor);
        }
        foreach(float z in new[]{9.6f,39,80.2f})
        {
            var m=z<12?blue:z<50?violet:amber;
            for(int j=0;j<24;j++)
            {
                float a=2*PI*j/24;
                if(j%6==0) continue;
                Part("Induction track",Sin(a),.012f,z+Cos(a),.27f,.015f,.076f,m).transform.rotation=Quaternion.Euler(0,j*15,0);
            }
            Part("Induction mat",0,.008f,z,1.26f,.009f,1.26f,rail).transform.rotation=Quaternion.Euler(0,45,0);
        }
        foreach(float z in new[]{22f,30f,45f,63f,72f,91f})
            Wash(0,2.56f,z,9,8,z<50?new(.85f,1,.59f):z<85?new(.24f,.69f,1):new(1,.44f,.22f));
        for(int i=0;i<7;i++)
        {
            float x=-6+i*2;
            Part("Shutter cassette",x,3.43f,44.27f,1.94f,2.75f,.03f,shell);
            Part("Shutter stripe",x,1.87f,44.25f,1.95f,.21f,.04f,amber);
        }
        Part("Slide sign",0,2.87f,44.19f,6.1f,1.5f,.14f,rubber);
        Sign("SLIDE    /    1.50",0,2.89f,44.09f,5.2f,Color.white);
        for(int i=0;i<12;i++)
            Part("Shutter guide",-5.5f+i,1.86f,44.21f,.31f,.21f,.03f,rail).transform.rotation=Quaternion.Euler(0,0,-25);
    }

}
