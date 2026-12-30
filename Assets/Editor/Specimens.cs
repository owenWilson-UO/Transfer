using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using static UnityEngine.Mathf;

// Generate a reusable bank of vegetation or frozen runoff, never per frame.
public sealed class Specimens
{
    readonly List<Vector3> vertices = new();
    readonly List<Vector2> uv = new();
    readonly List<int>[] faces = {new(),new(),new(),new()};
    readonly System.Random random = new(231);
    float R(float lo,float hi) => Lerp(lo,hi,(float)random.NextDouble());
    static Vector3 Direction(float angle) => new(Sin(angle),0,Cos(angle));
    int Vertex(Vector3 p,float x,float y)
    {
        vertices.Add(p);
        uv.Add(new(x,y));
        return vertices.Count-1;
    }
    void Quad(int a,int b,int c,int d,int mat)
    {
        faces[mat].AddRange(new[]{a,b,c,a,c,d});
    }

    void Rosette(Vector3 root,float radius,int count,bool fern)
    {
        var up=Vector3.up;
        for(int i=0;i<count;i++)
        {
            float q=(i+.5f)/count;
            var dir=Direction(i*2.4f+R(-.4f,.4f));
            var side=Vector3.Cross(up,dir);
            float len=radius*R(.76f,1.21f);
            float span=len*R(.07f,.148f);
            float tilt=R(-.34f,.34f);
            float twist=R(-.7f,.7f);
            int shade= q>.85f?2:random.Next(0,2);
            int start=vertices.Count;
            for(int j=0;j<=13;j++)
            {
                float t=j/13f;
                float width=span*(.016f+Pow(Max(0,Sin(PI*t)),.72f)*(.64f+t*.6f));
                var mid=root+dir*(len*t*t*(1-q*.7f))+up*(t*len*(1.48f-(1.29f-q*.87f)*t))+
                    side*(tilt*len*t*t);
                var axis=side+up*(twist*t+Sin(i+t*4)*.21f);
                for(int k=0;k<=4;k++)
                {
                    float v=.5f*k-1;
                    float arch=Abs(v)*(.37f-.17f*Abs(v)+.09f*Sin(22*t+v*2));
                    var p=mid+axis*(v*width*(fern?.052f:1))+up*(arch*width);
                    int a=Vertex(p,.25f*k,t);
                    if(j>0 && k>0) Quad(a-6,a-1,a,a-5,fern?3:shade);
                }
            }
            if(!fern) continue;
            // Paired tapered pinnae follow the curved midrib.
            for(int j=3;j<=12;j++)
            for(int sign=-1;sign<=1;sign+=2)
            {
                var basePt=vertices[start+j*5+2];
                var step=vertices[start+j*5+7]-basePt;
                float spread=span*(1.25f-j*.045f)*R(.82f,1.38f);
                for(int k=0;k<=4;k++)
                {
                    float t=k*.25f;
                    var mid=basePt+side*(t*sign*spread)+step*t*1.53f+up*(spread*t*(.7f-t*.86f));
                    var offset=step*(sign*(.025f+.47f*Sin(PI*t)));
                    int a=Vertex(mid-offset,0,t);
                    Vertex(mid+offset,1,t);
                    if(k>0) Quad(a-2,a-1,a+1,a,shade);
                }
            }
        }
    }

    // Layers of meltwater build up a pitted ledge. Ring vertices are shared
    // across layers to round the silhouette while leaving steep vertical flutes.
    void Rime(Vector3 root,float height,float radius,bool drip)
    {
        int sides=drip?9:34;
        int rows=drip?9:19;
        float seed=R(0,100),lean=R(-.14f,.14f);
        var drift=Direction(seed)*lean;
        int start=vertices.Count;
        for(int j=0;j<=rows;j++)
        {
            float t=(float)j/rows;
            float profile=drip?Pow(1-t,.64f):Pow(1-Pow(t,3.6f),.46f)*(1-.26f*t);
            for(int k=0;k<=sides;k++)
            {
                float u=(float)k/sides;
                var dir=Direction(u*2*PI);
                float ridge=PerlinNoise(seed+dir.x*3.4f+t*.56f,dir.z*3.4f+seed);
                float noise=PerlinNoise(seed+dir.x*5.2f,dir.z*5.2f+t*5);
                float r=radius*profile*(.61f+.58f*ridge+.18f*noise);
                float rise=height*t*(1+profile*(.21f*(ridge-.5f)+dir.x*.1f));
                var p=root+drift*t*height+dir*r+Vector3.up*rise;
                int a=Vertex(p,u*radius*5,rise*.9f);
                if(j>0 && k>0)
                    Quad(a-sides-2,a-sides-1,a,a-1,drip?2:t>.91f?3:height>1?1:0);
            }
        }
        seams.Add((start,rows,sides));
    }
    readonly List<(int start,int rows,int sides)> seams=new();
    Mesh Save(string name)
    {
        var mesh=new Mesh{name=name,indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};
        mesh.SetVertices(vertices);
        mesh.SetUVs(0,uv);
        mesh.subMeshCount=4;
        for(int i=0;i<4;i++) mesh.SetTriangles(faces[i],i);
        mesh.RecalculateNormals();
        var normals=mesh.normals;
        foreach(var (start,rows,sides) in seams)
        for(int j=0;j<=rows;j++)
        {
            int a=start+(sides+1)*j;
            normals[a]=normals[a+sides]=j==rows?Vector3.up:(normals[a]+normals[a+sides]).normalized;
        }
        mesh.normals=normals;
        mesh.RecalculateTangents();
        mesh.RecalculateBounds();
        string path="Assets/Lab/"+name+".asset";
        var old=AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if(!old) {AssetDatabase.CreateAsset(mesh,path);return mesh;}
        EditorUtility.CopySerialized(mesh,old);
        EditorUtility.SetDirty(old);
        Object.DestroyImmediate(mesh);
        return old;
    }
    public static Mesh Plant()
    {
        var s=new Specimens();
        for(int i=-2;i<=2;i++) s.Rosette(new(s.R(-.25f,.25f),0,i*.79f),s.R(1,1.81f),15,false);
        for(int i=0;i<12;i++) s.Rosette(new((i%2==0?-.46f:.46f),0,s.R(-2,2)),s.R(.51f,.94f),9,i%3!=1);
        return s.Save("Hydroponics");
    }
    public static Mesh Ice(bool hanging=false)
    {
        var s=new Specimens();
        for(int i=0;i<10;i++)
            s.Rime(new(s.R(-.16f,.16f),-.07f,i*.43f-1.94f),hanging?s.R(.22f,.67f):s.R(.86f,2.21f),s.R(.46f,.72f),false);
        for(int i=0;i<35;i++)
        {
            float x=s.R(-.68f,.68f);
            s.Rime(new(x,-.08f,s.R(-2.08f,2.08f)),hanging?s.R(.52f,1.84f):s.R(.27f,1.34f)*(1-.48f*Abs(x)),hanging?s.R(.055f,.17f):s.R(.18f,.43f),hanging);
        }
        return s.Save(hanging?"Icicles":"Ice core");
    }
}
