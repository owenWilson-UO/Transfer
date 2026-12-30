using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.Linq;

// All additions are baked into the campaign. Keep the original trigger,
// pickup, timer and elevator hierarchies intact.
public static partial class RelayBuilder
{
    const string RunGroup="Traversal lanes";

    static void RunLines(string stage)
    {
        var parent=room;
        room=new GameObject(RunGroup).transform;
        room.SetParent(parent,false);
        // A continuous contact face with flush guides. One collider across
        // each run avoids catching the runner at decorative panel seams.
        void Wall(float x,float bottom,float z,float length,int side,Material signal)
        {
            Part("Stride wall",x,bottom+2,z,.36f,4,length,rail,true);
            for(int i=0;i<2;i++)
                Part("Contact line",x+side*.182f,bottom+1.45f+i*.25f,z,.008f,i==0?.106f:.025f,length-.08f,signal);
            for(int i=0;i<(int)length/2;i++)
            {
                float at=z-length*.5f+1+2*i;
                Part("Ceramic fin",x+side*.183f,bottom+2.99f,at,.008f,1.94f,1.94f,shell);
                Part("Grip rib",x+side*.183f,bottom+.65f,at,.008f,1.25f,1.94f,rubber);
            }
        }
        void Pad(float x,float top,float z,float w,float d,Material cue,int direction=0)
        {
            Vault(x,top,z,w,d,cue);
            Chevrons(x,top,z-(direction==180?-.6f:.6f),cue,direction);
            foreach(int edge in new[]{-1,1})
                Part("Landing line",x+edge*(w*.5f-.14f),top+.012f,z,.073f,.014f,d-.18f,cue);
        }
        void Support(float x,float top,float z,float w,float d)
        {
            var go=new GameObject("Panel backing",typeof(BoxCollider));
            go.layer=LayerMask.NameToLayer("Ground");
            go.transform.SetParent(room,false);
            go.transform.position=new Vector3(x,top-.08f,z);
            go.GetComponent<BoxCollider>().size=new Vector3(w,.16f,d);
        }
        switch(stage)
        {
            case "Level1":
                // Split the basin into a forgiving green dogleg and a direct
                // blue line. Both feed into the same receiving apron.
                Pad(2.35f,-1.55f,-32.75f,4.25f,4.44f,leaf,180);
                Pad(4.12f,-1.07f,-38.85f,3.6f,4.2f,leaf,180);
                Pad(2.22f,-1.56f,-45.45f,4.06f,4.84f,leaf,180);
                Pad(.52f,-1.89f,-49.76f,4.48f,3.47f,leaf,180);
                Pad(-1.08f,-1.48f,-31.57f,1.98f,4.48f,blue,180);
                Wall(-2.11f,-2.4f,-39.82f,13.3f,1,blue);
                Pad(-1.03f,-1.57f,-47.74f,1.92f,3.92f,blue,180);
                Support(1.43f,-2.064f,-55.22f,6,6.6f);
                Support(-4.59f,-2.064f,-55.22f,6,6.6f);
                Support(1.56f,-3.335f,5.71f,6,3.18f);
                break;
            case "Level2":
                // Enter the ice room on the original platform. The left
                // wall links the first and last decks above the coolant.
                Wall(24.21f,.7f,39.42f,10.45f,1,frost);
                Pad(25.41f,1.46f,38.58f,1.88f,2.86f,frost);
                Chevrons(25.65f,1.26f,32.64f,blue);
                Chevrons(29.48f,1.26f,39.81f,frost);
                Pad(27.46f,1.32f,49.85f,3.24f,3.16f,frost);
                Support(7.5f,2,27.5f,3,3);
                break;
            case "Level3":
                // Split the chase into a vault, a low shutter and a final
                // launch. Leave an upright route on the left of the shutter.
                Part("Piston",1.02f,2.69f,30.5f,3.96f,2.62f,3.45f,rail,true);
                Part("Slide stripe",1.02f,1.46f,28.76f,3.94f,.12f,.036f,amber);
                for(int i=0;i<6;i++)
                    Part("Vent",-.48f+i*.598f,2.65f,28.76f,.34f,1.46f,.028f,rubber);
                Chevrons(1.14f,0,25.72f,amber);
                Wall(-2.46f,-.39f,37,10.9f,1,blue);
                break;
        }
        room=parent;
    }
}
