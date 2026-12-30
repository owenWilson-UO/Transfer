using UnityEngine;
using UnityEngine.UI;

// Draw at canvas resolution. The four pooled captions are managed by WristDisplay.
[RequireComponent(typeof(CanvasRenderer))]
public sealed class TutorialGlyph : MaskableGraphic
{
    public enum Action { Move, Sprint, SprintJump, Slide, Jump, Right, Left }
    Action action;
    bool pad;
    static readonly Color Ink=new(.035f,.084f,.128f);
    static readonly Color Rim=new(.67f,.80f,.87f);
    static readonly Color Seat=new(.16f,.25f,.31f);

    public void Show(Action next,bool controller,Color accent)
    {
        action=next;
        pad=controller;
        color=accent;
        SetVerticesDirty();
    }

    static void Box(VertexHelper v,float x,float y,float w,float h,float r,Color c)
    {
        int first=v.currentVertCount;
        v.AddVert(new Vector3(x,y),c,Vector2.zero);
        int steps=r>=10?8:3;
        for(int corner=0;corner<4;corner++)
        {
            float cx=x+(corner==0 || corner==3?1:-1)*(w*.5f-r);
            float cy=y+(corner<2?1:-1)*(h*.5f-r);
            for(int i=0;i<=steps;i++)
            {
                float a=(corner+(float)i/steps)*Mathf.PI*.5f;
                v.AddVert(new Vector3(cx+r*Mathf.Cos(a),cy+r*Mathf.Sin(a)),c,Vector2.zero);
            }
        }
        for(int j=first+1;j<v.currentVertCount;j++)
            v.AddTriangle(first,j+1<v.currentVertCount?j+1:first+1,j);
    }

    void Key(VertexHelper v,float x,float y,float w,float h)
    {
        Box(v,x,y-3,w,h,6,Seat);
        Box(v,x,y,w,h,6,color);
        Box(v,x,y+1,w-3,h-4,5,Ink);
    }

    void Mouse(VertexHelper v)
    {
        Box(v,0,0,47,69,23,Rim);
        Box(v,0,0,42,64,21,Ink);
        // Upper lobes share the centre seam and separate scroll wheel.
        for(int side=-1;side<=1;side+=2)
        {
            Color fill=(side>0)==(action==Action.Right)?color:Seat;
            Box(v,side*10.8f,13,18.8f,23,4,fill);
            Box(v,side*9,21,15.2f,14,7,fill);
            Box(v,side*5.8f,25,8.8f,10,4,fill);
        }
        Box(v,0,16,10,20,5,Ink);
        Box(v,0,16,4,13,2,Rim);
        Box(v,0,-3,42,1,0,Seat);
    }

    void Pad(VertexHelper v)
    {
        bool combo=action==Action.SprintJump;
        if(action==Action.Left || action==Action.Right)
        {
            Box(v,0,0,52,48,13,Rim);
            Box(v,0,0,48,44,11,Ink);
            Box(v,0,17,33,5,2,color);
            return;
        }
        if(combo || action==Action.Move || action==Action.Sprint)
        {
            float x=combo?-38:0;
            Box(v,x,0,52,52,26,Seat);
            Box(v,x,0,44,44,22,Ink);
            Box(v,x,0,37,37,18,color);
            Box(v,x,0,33,33,16,Ink);
        }
        if(action==Action.Move || action==Action.Sprint) return;
        float cx=combo?38:0;
        Box(v,cx,0,42,42,21,color);
        Box(v,cx,0,37,37,18,Ink);
    }

    protected override void OnPopulateMesh(VertexHelper v)
    {
        v.Clear();
        if(pad) { Pad(v); return; }
        switch(action)
        {
            case Action.Move:
                Key(v,0,18,33,30);
                for(int i=-1;i<=1;i++) Key(v,37*i,-17,33,30);
                break;
            case Action.SprintJump:
                Key(v,-44,0,64,36);
                Key(v,46,0,70,36);
                break;
            case Action.Sprint: Key(v,0,0,84,36); break;
            case Action.Jump: Key(v,0,0,104,36); break;
            case Action.Slide: Key(v,0,0,40,36); break;
            default: Mouse(v); break;
        }
    }
}
