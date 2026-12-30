using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

public static partial class ControlRoom
{
    static Transform Group(string name,Vector3 position,float yaw=0,Transform parent=null)
    {
        var root=new GameObject(name).transform;
        root.SetParent(parent?parent:room,false);
        root.localPosition=position;
        root.localRotation=Quaternion.Euler(0,yaw,0);
        return root;
    }

    static void Chair()
    {
        var pivot=menu.worker.transform.position;
        var basePlate=Group("Five-star base",pivot);
        for(int i=0;i<5;i++)
        {
            var spoke=Group("Caster",Vector3.zero,72*i,basePlate);
            Case("Leg",new(0,.106f,.178f),new(.053f,.05f,.36f),steel,spoke)
                .localRotation=Quaternion.Euler(8,0,0);
            Case("Wheel",new(0,.044f,.327f),new(.087f,.088f,.102f),rubber,spoke);
        }
        Case("Lift",new(0,.243f,0),new(.115f,.325f,.115f),steel,basePlate);
        Case("Piston",new(0,.299f,0),new(.124f,.072f,.124f),Mat("Nickel"),basePlate);

        var seat=menu.worker.seat=Group("Operator chair",pivot,IdleBehaviorController.DeskAngle);
        Case("Shell",new(0,.376f,.04f),new(.592f,.086f,.559f),steel,seat);
        Case("Seat cushion",new(0,.438f,.046f),new(.561f,.095f,.539f),rubber,seat);
        var back=Group("Seat back",new(0,.464f,-.214f),0,seat);
        back.localRotation=Quaternion.Euler(-7,0,0);
        Case("Back shell",new(0,.349f,-.027f),new(.614f,.805f,.124f),steel,back);
        Case("Back pad",new(0,.358f,.037f),new(.576f,.74f,.117f),rubber,back);
        Case("Neck rest",new(0,.838f,.011f),new(.389f,.191f,.117f),rubber,back);
        for(int i=0;i<5;i++)
            Case("Lumbar rib",new(0,.14f+i*.106f,.097f),new(.455f,.097f,.054f),black,back);
        for(int s=-1;s<=1;s+=2)
        {
            Case("Bolster",new(.275f*s,.37f,.089f),new(.072f,.686f,.143f),steel,back);
            Case("Piping",new(.314f*s,.41f,.098f),new(.009f,.527f,.014f),Mat("Hardhat"),back);
            Case("Arm bracket",new(.31f*s,.521f,.026f),new(.052f,.298f,.081f),steel,seat);
            Case("Armrest",new(.31f*s,.667f,.061f),new(.094f,.061f,.34f),rubber,seat);
        }
    }

    static void SecurityCenter()
    {
        Chair();
        // Solid equipment occupies only the outer end of the desk. Leave room
        // for the worker's knees, boots and chair to turn under the controls.
        var desk=Group("Security desk",Vector3.zero);
        Case("Counter",new(.105f,.693f,.32f),new(1.14f,.071f,2.49f),steel,desk);
        Case("Inset",new(.109f,.73f,.32f),new(1.07f,.009f,2.38f),rubber,desk);
        Panel("Underlight",new(.649f,.655f,.30f),new(.02f,.009f,2.16f),blue,desk);
        Case("Server rack",new(-.079f,.339f,.284f),new(.675f,.672f,2.24f),black,desk);
        Case("Rear bench",new(1.502f,.697f,1.36f),new(1.636f,.08f,.52f),steel,desk);
        Case("Rear chassis",new(1.50f,.345f,1.45f),new(1.555f,.674f,.32f),black,desk);
        Panel("Edge light",new(1.502f,.667f,1.094f),new(1.52f,.009f,.01f),blue,desk);
        for(int i=0;i<10;i++)
        {
            float x=.832f+i*.148f;
            Case("Blade",new(x,.35f,1.27f),new(.136f,.509f,.072f),steel,desk);
            Panel("Handle",new(x,.309f,1.226f),new(.038f,.23f,.042f),black,desk);
            for(int j=0;j<3;j++)
                Panel("Link",new(x-.031f+j*.031f,.536f,1.227f),new(.021f,.014f,.018f),
                    i==8?amber:(i+j)%3==2?rubber:blue,desk);
        }
        for(int k=0;k<6;k++)
        {
            float y=.106f+.091f*k;
            Case("Drive bay",new(-.079f,y,-.844f),new(.604f,.084f,.048f),steel,desk);
            Panel("Tray",new(-.038f,y,-.871f),new(.37f,.045f,.01f),rubber,desk);
            for(int j=0;j<4;j++)
                Panel("Disk light",new(-.341f+.026f*j,y,-.871f),new(.015f,.013f,.008f),
                    k==3?amber:(j+k)%3==0?black:blue,desk);
        }
        Workstation(desk);

        // Leave a clear strip for the pointing device between the keyboard
        // and the interlock. Keep the readout facing the observation camera.
        var seq=menu.opening;
        Case("Switch housing",new(.49f,.774f,.43f),new(.216f,.088f,.174f),steel,desk);
        seq.pad=Case("Contact",new(.49f,.829f,.426f),new(.154f,.039f,.111f),amber,desk);
        seq.accepted=RelayBuilder.Surface("ReleaseAccepted","16FF52",0,0,4.5f);
        var glow=seq.confirmation=Group("Release light",new(.49f,.865f,.417f),0,desk).gameObject.AddComponent<Light>();
        glow.type=LightType.Point;
        glow.range=.255f;
        glow.color=new Color(.11f,1,.51f);
        glow.intensity=0;
        Case("Readout",new(.49f,.785f,.325f),new(.216f,.119f,.018f),black,desk)
            .localRotation=Quaternion.Euler(32,0,0);
        seq.status=Sign("MANUAL RELEASE",new(.49f,.793f,.312f),.115f,Cyan,desk);
        seq.status.transform.rotation=Quaternion.Euler(32,0,0);
        for(int k=0;k<5;k++)
            for(int row=0;row<3;row++)
                Case("Selector",new(.408f+row*.061f,.755f,.55f+k*.06f),new(.047f,.042f,.044f),
                    row==0?blue:row==1?steel:k%3==0?amber:ivory,desk);
        Displays(desk);
    }

    static void Workstation(Transform desk)
    {
        var worker=menu.worker;
        var station=Group("Operator return",worker.transform.TransformPoint(0,.736f,.49f),
            IdleBehaviorController.DeskAngle,desk);
        // A full-depth angled return carries both input devices.
        Case("Worktop",new(.053f,-.037f,.022f),new(.89f,.074f,.47f),steel,station);
        Case("Desk mat",new(.077f,.002f,-.011f),new(.676f,.004f,.348f),rubber,station);
        var board=Group("Console keyboard",new(0,.004f,0),0,station);
        Case("Lower shell",new(.011f,.009f,.015f),new(.45f,.018f,.202f),black,board);
        Case("Switch plate",new(.011f,.015f,.015f),new(.439f,.008f,.192f),steel,board);
        Panel("Front trim",new(.011f,.011f,-.086f),new(.394f,.002f,.001f),blue,board);
        worker.keycaps=new Transform[9];
        const float pitch=.028f;
        void KeyRow(float z,string layout)
        {
            float u=0;
            foreach(var token in layout.Split(' '))
            {
                // Widths in quarter units. Underscores are gaps between banks.
                var parts=token.Split(':');
                string label=parts[0];
                float width=parts.Length==2?int.Parse(parts[1])*.25f:1;
                float x=.011f+(u+width*.5f-7.5f)*pitch;
                u+=width;
                if(label=="_") continue;
                int digit="FDSAJKL;".IndexOf(label,System.StringComparison.Ordinal);
                if(label=="Space") digit=8;
                var paint=label=="Esc"?Mat("Hardhat"):label=="Enter"?blue:
                    width>1 || z>.08f?steel:rubber;
                var scale=new Vector3(pitch*width-.003f,.02f,.025f);
                var cap=Case(label,new(x,.024f,z),scale,paint,board);
                if(digit>=0) worker.keycaps[digit]=cap;
                if(label=="Space") continue;
                var ink=Sign(label,new(0,.515f,0),label.Length>1?.073f:.119f,
                    label=="Enter" || label=="Esc"?Ink:Snow,cap).transform;
                ink.localRotation=Quaternion.Euler(90,0,0);
                ink.localScale=new(1/scale.x,1/scale.z,1/scale.y);
                if(label=="F" || label=="J")
                    Panel("Homing bar",new(0,.524f,-.35f),new(.34f,.048f,.05f),steel,cap);
            }
        }
        KeyRow(.091f,"Esc _:2 F1 F2 F3 F4 _:1 F5 F6 F7 F8 _:1 F9 F10 F11 F12 Del");
        KeyRow(.056f,"` 1 2 3 4 5 6 7 8 9 0 - = Back:8");
        KeyRow(.028f,"Tab:6 Q W E R T Y U I O P [ ] \\:6");
        KeyRow(0,"Caps:7 A S D F G H J K L ; ' Enter:9");
        KeyRow(-.028f,"Shift:9 Z X C V B N M , . / Shift:7 ^");
        KeyRow(-.056f,"Ctrl:5 Fn:5 Alt:5 Space:25 Alt Ctrl < v >");

        var pad=Group("Mouse pad",new(.323f,.004f,-.045f),0,station);
        Case("Pad",new(0,.002f,0),new(.169f,.004f,.242f),black,pad);
        var mouse=worker.mouse=Group("Optical mouse",new(0,.004f,0),0,pad);
        Case("Base",new(0,.009f,0),new(.09f,.018f,.139f),black,mouse);
        Case("Palm rest",new(0,.022f,-.024f),new(.09f,.036f,.089f),steel,mouse)
            .localRotation=Quaternion.Euler(-8,0,0);
        for(int side=-1;side<=1;side+=2)
        {
            var button=Case(side<0?"Primary":"Secondary",new(side*.023f,.025f,.039f),
                new(.041f,.02f,.057f),rubber,mouse);
            button.localRotation=Quaternion.Euler(8,0,0);
            if(side<0) worker.mouseButton=button;
            Panel("Light strip",new(side*.044f,.017f,-.014f),new(.002f,.002f,.072f),blue,mouse);
        }
        Case("Scroll wheel",new(0,.035f,.037f),new(.011f,.018f,.026f),Mat("Nickel"),mouse);
        Panel("Indicator",new(0,.0385f,-.041f),new(.016f,.002f,.004f),blue,mouse);
    }

    // The screens share one mesh and material. UV.z identifies the display.
    static void Displays(Transform desk)
    {
        var points=new List<Vector3>();
        var uv=new List<Vector3>();
        var triangles=new List<int>();
        string[] labels={"CAM 01   DOCK","CAM 02   RELAY","CAM 03   TRAINING","CAM 04   BASIN",
            "CAM 05   CRYO",IdleBehaviorController.FeedLabels[0],"VITALS    /    07","POWER    /    BUS","PERIMETER"};
        Transform Screen(int id,Vector3 p,float yaw,float width,float tilt=0)
        {
            var frame=Group(labels[id],p,yaw,desk);
            frame.localRotation=Quaternion.Euler(tilt,yaw,0);
            float height=width*9/16;
            Case("Display casing",Vector3.zero,new(width+.051f,height+.058f,.054f),black,frame);
            Case("Lip",new(0,0,-.024f),new(width+.022f,height+.03f,.015f),steel,frame);
            Panel("Power",new(width*.4f,-height*.5f-.018f,-.029f),new(.024f,.006f,.006f),blue,frame);
            var label=Sign(labels[id],new(-width*.184f,height*.405f,-.037f),width*.347f,Snow,frame);
            if(id==5)
            {
                menu.worker.feedLabel=label;
                var seq=menu.opening;
                var overlay=Group("Camera playback",new(0,-.076f,-.036f),0,frame);
                Panel("Background",Vector3.zero,new(.46f,.078f,.002f),black,overlay);
                Panel("Timeline",new(0,-.026f,-.002f),new(.43f,.005f,.001f),steel,overlay);
                seq.progress=Panel("Buffer",Vector3.zero,Vector3.one,blue,overlay);
                seq.feedStatus=Sign("BUFFERING     /     POD 07",new(0,.006f,-.003f),.237f,Cyan,overlay);
                overlay.gameObject.SetActive(false);
            }
            int start=points.Count;
            for(int i=0;i<4;i++)
            {
                int x=i/2, y=i==1||i==2?1:0;
                points.Add(frame.TransformPoint((x-.5f)*width,(y-.5f)*height,-.033f));
                uv.Add(new Vector3(x,y,id));
            }
            triangles.AddRange(new[]{start,start+1,start+2,start,start+2,start+3});
            return frame;
        }

        // Three double displays curve around the operator's left, with
        // another four above the return counter.
        menu.worker.monitors=new Transform[6];
        for(int i=0;i<3;i++)
        {
            var mount=new Vector3(.012f+.17f*i,0,-.511f+i*.612f);
            Case("Monitor stand",mount+new Vector3(-.064f,1.096f,.041f),new(.067f,.72f,.08f),steel,desk);
            menu.worker.monitors[2*i]=Screen(new[]{6,3,2}[i],mount+Vector3.up*.982f,-79+17*i,.575f,7);
            menu.worker.monitors[2*i+1]=Screen(new[]{0,5,7}[i],mount+Vector3.up*1.382f,-79+17*i,.575f,-4);
        }
        for(int i=0;i<2;i++)
        {
            var mount=new Vector3(1.57f+.574f*i,0,1.42f-i*.265f);
            Case("Monitor stand",mount+new Vector3(.041f,1.12f,.066f),new(.076f,.77f,.081f),steel,desk);
            Screen(i==0?8:6,mount+Vector3.up*1.001f,12+i*28,.563f,7);
            Screen(i==0?4:1,mount+Vector3.up*1.401f,12+i*28,.563f,-3);
        }

        const string path="Assets/Lab/MonitorArray.asset";
        var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if(!mesh) { mesh=new Mesh(); AssetDatabase.CreateAsset(mesh,path); }
        mesh.Clear();
        mesh.SetVertices(points);
        mesh.SetUVs(0,uv);
        mesh.SetTriangles(triangles,0);
        EditorUtility.SetDirty(mesh);
        var mat=Mat("Security monitor");
        if(!mat)
        {
            mat=new Material(Shader.Find("Transfer/Security monitor"));
            AssetDatabase.CreateAsset(mat,"Assets/Lab/Security monitor.mat");
        }
        mat.mainTexture=AssetDatabase.LoadAssetAtPath<Texture2D>(SecurityFeeds.Path);
        EditorUtility.SetDirty(mat);
        var screens=Group("Monitor array",Vector3.zero,0,desk).gameObject;
        screens.AddComponent<MeshFilter>().sharedMesh=mesh;
        var display=menu.worker.displays=screens.AddComponent<MeshRenderer>();
        display.sharedMaterial=mat;
        display.shadowCastingMode=ShadowCastingMode.Off;
    }
}
