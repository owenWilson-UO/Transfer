using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// One transparent draw per emitter. All strips, sparks and flames reuse the
// same vertex buffers. Geometry is specified in metres even on scaled rigs.
internal sealed class SignalMesh
{
    readonly List<Vector3> points = new(640);
    readonly List<Vector4> uv = new(640);
    readonly List<Color> colors = new(640);
    readonly List<int> indices = new(960);
    readonly Mesh mesh = new Mesh { name = "Ability light" };
    readonly Transform anchor;
    Matrix4x4 local;
    Vector3 right, up, forward;
    static Material material;
    static int users;

    public SignalMesh(Transform parent)
    {
        users++;
        if (!material)
            material = new Material(Resources.Load<Shader>("AbilityLight")) { hideFlags = HideFlags.HideAndDontSave };
        var child = new GameObject("Light ribbons");
        anchor = child.transform;
        anchor.SetParent(parent, false);
        mesh.MarkDynamic();
        child.AddComponent<MeshFilter>().sharedMesh = mesh;
        var renderer = child.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        renderer.lightProbeUsage = LightProbeUsage.Off;
        renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
        renderer.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
    }

    public void Dispose()
    {
        if (mesh) Object.Destroy(mesh);
        if (--users==0) { Object.Destroy(material); material=null; }
    }

    public void Begin(Transform view)
    {
        local = anchor.worldToLocalMatrix;
        right = view.right;
        up = view.up;
        forward = view.forward;
        points.Clear();
        uv.Clear();
        colors.Clear();
        indices.Clear();
    }

    public void End()
    {
        mesh.Clear();
        if (points.Count == 0) return;
        mesh.SetVertices(points);
        mesh.SetUVs(0, uv);
        mesh.SetColors(colors);
        mesh.SetTriangles(indices, 0);
    }

    void Pair(Vector3 p, Vector3 halfWidth, Color color, float h, int mode, float seed, bool connect)
    {
        int i = points.Count;
        points.Add(local.MultiplyPoint3x4(p-halfWidth));
        points.Add(local.MultiplyPoint3x4(p+halfWidth));
        uv.Add(new Vector4(-1,h,mode,seed));
        uv.Add(new Vector4(1,h,mode,seed));
        colors.Add(color);
        colors.Add(color);
        if (!connect) return;
        indices.Add(i-2); indices.Add(i); indices.Add(i-1);
        indices.Add(i-1); indices.Add(i); indices.Add(i+1);
    }

    public void Glow(Vector3 p, float radius, Color color)
    {
        Pair(p-up*radius, right*radius, color,-1,1,0,false);
        Pair(p+up*radius, right*radius, color, 1,1,0,true);
    }

    public void Puncture(Vector3 p,Vector3 across,Vector3 along,float age)
    {
        var tint=new Color(1,1,1,1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.72f,1,age)));
        Pair(p-along,across,tint,-1,6,age,false);
        Pair(p+along,across,tint,1,6,age,true);
    }

    public void Ash(Vector3 p,float radius,float opacity,float seed)
    {
        var tint=new Color(.048f,.036f,.034f,opacity);
        Pair(p-up*radius,right*radius,tint,-1,5,seed,false);
        Pair(p+up*radius,right*radius,tint,1,5,seed,true);
    }

    public void Flame(Vector3 p, Vector3 plume, float width, float strength, float seed)
    {
        Color tint = new Color(1,1,1,strength);
        var side = Vector3.Cross(plume,forward).normalized;
        if (side.sqrMagnitude < .5f) side = right;
        Pair(p-plume*.09f,side*width,tint,0,2,seed,false);
        Pair(p+plume,side*width,tint,1,2,seed,true);
    }

    public void Stroke(Vector3 p, Vector3 tangent, float width, Color color, bool start)
    {
        Pair(p,Vector3.Cross(forward,tangent).normalized*width,color,0,0,0,!start);
    }

    public void Chip(Vector3 p,float size,float angle,Color c)
    {
        var axis=right*Mathf.Cos(angle)+up*Mathf.Sin(angle);
        var across=Vector3.Cross(axis,forward);
        Pair(p-axis*size,across*.12f*size,c,0,3,0,false);
        Pair(p,across*.72f*size,c,0,3,0,true);
        Pair(p+axis*size*.67f,across*.3f*size,c,0,3,0,true);
    }

    // Pad the quad beyond the spark head so the halo can wrap the tip.
    public void Streak(Vector3 p,Vector3 tail,float width,float gain)
    {
        var d=tail.normalized;
        var side=Vector3.Cross(forward,d)*width;
        var tint=new Color(.014f,.56f,2.6f,gain);
        Pair(p-tail,side,tint,0,4,0,false);
        Pair(p,side,tint,1,4,0,true);
        Pair(p+d*width,side,tint,2,4,0,true);
    }

    public void Spark(Vector3 p,Vector3 length,float width,Color color)
    {
        Stroke(p,length,width,color,true);
        color.a = 0;
        Stroke(p-length,length,width*.3f,color,false);
    }

    public void Arc(Vector3 center, Vector3 a, Vector3 b, float radius, float width,
                    float phase, float angle, Color tint, int segments)
    {
        for (int i=0;i<=segments;i++)
        {
            float theta = phase + angle*i/segments;
            Vector3 x = a*Mathf.Cos(theta), y = b*Mathf.Sin(theta);
            Stroke(center+(x+y)*radius, b*Mathf.Cos(theta)-a*Mathf.Sin(theta),width,tint,i==0);
        }
    }
}
