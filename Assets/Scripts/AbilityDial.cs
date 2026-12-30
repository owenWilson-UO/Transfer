using UnityEngine;
using UnityEngine.UI;

// A flat-top hex with a live perimeter. Each half-edge at 12 o'clock
// counts for half a side, keeping recharge speed constant around corners.
[RequireComponent(typeof(CanvasRenderer))]
public sealed class AbilityDial : MaskableGraphic
{
    static readonly Vector2[] path = {
        new(0,1), new(.5f,1), new(1,0), new(.5f,-1),
        new(-.5f,-1), new(-1,0), new(-.5f,1), new(0,1)
    };
    static readonly Color Shadow = new(.012f,.041f,.065f,.96f);
    float charge = 1;
    public bool HasCountTab { get; set; }

    public void SetCharge(float fraction)
    {
        fraction=Mathf.Clamp01(fraction);
        if(Mathf.Approximately(charge,fraction)) return;
        charge=fraction;
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        Vector2 radius=rectTransform.rect.size*.5f;
        Color rim=Color.Lerp(Shadow,color,.24f);
        Color center=Color.Lerp(Shadow,color,.09f);
        float width=radius.x>60 ? .072f : .092f;
        float remaining=charge*6;
        // Feather the diagonal boundaries by about one screen pixel.
        float pixel=Mathf.Min(.04f,1/Mathf.Max(1,radius.y*transform.lossyScale.y));
        Color clear=new(Shadow.r,Shadow.g,Shadow.b,0);
        if(HasCountTab)
        {
            // Cut corners to echo the silhouette of the badge.
            float y=radius.y-1;
            Band(mesh,y,y+27,22,28,Shadow,Shadow);
            Band(mesh,y+27,y+35,28,21,Shadow,Shadow);
            Band(mesh,y+35,y+38,21,18,color,color);
        }
        for(int i=0;i<path.Length-1;i++)
        {
            Vector2 a=path[i]*radius, b=path[i+1]*radius;
            int n=mesh.currentVertCount;
            mesh.AddVert(Vector3.zero,center,new Vector2(.5f,.5f));
            mesh.AddVert(a*.84f,rim,Vector2.zero);
            mesh.AddVert(b*.84f,rim,Vector2.zero);
            mesh.AddTriangle(n,n+1,n+2);
            Strip(mesh,a,b,.84f,1-pixel,Shadow,Shadow);
            Strip(mesh,a,b,1-pixel,1,Shadow,clear);
            Strip(mesh,a,b,.96f-width,.96f,rim,rim);
            float length=i==0||i==6 ? .5f : 1;
            if(remaining>0)
            {
                Vector2 tip=Vector2.Lerp(a,b,remaining/length);
                float inner=.96f-width;
                Strip(mesh,a,tip,inner,inner+pixel,rim,color);
                Strip(mesh,a,tip,inner+pixel,.96f-pixel,color,color);
                Strip(mesh,a,tip,.96f-pixel,.96f,color,Shadow);
            }
            remaining-=length;
        }
    }

    static void Band(VertexHelper mesh,float y,float top,float lower,float upper,Color bottom,Color cap)
        => Quad(mesh,new(-lower,y),new(-upper,top),new(upper,top),new(lower,y),bottom,cap);

    static void Strip(VertexHelper mesh,Vector2 a,Vector2 b,float inner,float outer,Color from,Color to)
        => Quad(mesh,a*inner,a*outer,b*outer,b*inner,from,to);

    static void Quad(VertexHelper mesh,Vector2 a,Vector2 b,Vector2 c,Vector2 d,Color from,Color to)
    {
        int n=mesh.currentVertCount;
        mesh.AddVert(a,from,Vector2.zero);
        mesh.AddVert(b,to,Vector2.zero);
        mesh.AddVert(c,to,Vector2.zero);
        mesh.AddVert(d,from,Vector2.zero);
        mesh.AddTriangle(n,n+1,n+2);
        mesh.AddTriangle(n,n+2,n+3);
    }
}
