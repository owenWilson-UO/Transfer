using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

// Rigid plates weighted to the existing animation skeleton. Positions are
// measured in the bind pose, independent of the pose saved on the prefab.
public sealed class ManipulatorBuilder
{
    readonly List<Vector3> vertices = new();
    readonly List<BoneWeight> weights = new();
    readonly List<int>[] faces = { new(), new(), new(), new(),new(),new(),new() };
    readonly List<Vector2> uv=new();
    const int Seal=0, Shell=1, Metal=2, Signal=3, Cloth=4, Reflector=5;
    readonly List<(int first,int last)> seams=new();
    readonly Matrix4x4[] bind;
    readonly Transform[] bones;
    Vector3 Joint(int index) => bind[index].inverse.MultiplyPoint3x4(Vector3.zero);

    ManipulatorBuilder(SkinnedMeshRenderer rig)
    {
        bones = rig.bones;
        bind = rig.sharedMesh.bindposes;
    }

    // Bevelled rectangular sections running along the joint, with tapered ends.
    void Plate(int bone, Vector3 a, Vector3 b, float height, float width, int surface,
               float taper=1)
    {
        var dir = (b-a).normalized;
        var across = Vector3.Cross(dir, Vector3.up).normalized;
        var up = Vector3.Cross(across,dir);
        float bevel = Mathf.Min(.0035f,(b-a).magnitude*.18f);
        Vector3[] Ring(Vector3 center, float size)
        {
            var h = up * height * size * .5f;
            var w = across * width * size * .5f;
            return new[]{center+h+w*.67f,center+h*.67f+w,center-h*.67f+w,center-h+w*.67f,
                         center-h-w*.67f,center-h*.67f-w,center+h*.67f-w,center+h-w*.67f};
        }
        void Quad(Vector3 p,Vector3 q,Vector3 r,Vector3 s)
        {
            int start = vertices.Count;
            vertices.AddRange(new[]{p,q,r,s});
            uv.AddRange(new[]{Vector2.zero,Vector2.up,Vector2.one,Vector2.right});
            for(int i=0;i<4;i++) weights.Add(new BoneWeight {boneIndex0 = bone,weight0 = 1});
            faces[surface].AddRange(new[]{start,start+1,start+2,start,start+2,start+3});
        }
        var rings = new[]{Ring(a,.84f),Ring(a+dir*bevel,1),Ring(b-dir*bevel,taper),Ring(b,taper*.84f)};
        for(int i=0;i<8;i++)
        {
            int j=(i+1)%8;
            for(int k=0;k<3;k++)
                Quad(rings[k][i],rings[k][j],rings[k+1][j],rings[k+1][i]);
        }
        for(int i=1;i<7;i+=2)
        {
            Quad(rings[0][0],rings[0][i+2],rings[0][i+1],rings[0][i]);
            Quad(rings[3][0],rings[3][i],rings[3][i+1],rings[3][i+2]);
        }
    }

    // Two gathered cloth sections share the elbow pivot. Rounded, nested
    // ends keep the outside of a bent elbow closed even with one-bone skinning.
    void Sleeve(int bone,Vector3 a,Vector3 b,bool upper)
    {
        var dir=(b-a).normalized;
        var x=Vector3.Cross(dir,Vector3.up).normalized;
        var y=Vector3.Cross(dir,x);
        float length=Vector3.Distance(a,b);
        float start=upper?.078f:.066f, end=upper?.064f:.051f;
        const int rows=36, sides=28, capRows=6;
        var weight=new BoneWeight{boneIndex0=bone,weight0=1};
        int previous=-1;

        void Ring(float distance,float radius,float gather,int material=Cloth)
        {
            int row=vertices.Count;
            float v=distance/.21f;
            for(int i=0;i<=sides;i++)
            {
                float u=(float)i/sides, angle=u*2*Mathf.PI;
                float fold=Mathf.Sin(6*angle+2*v)*.002f+
                    Mathf.Sin(35*v+2*Mathf.Sin(3*angle+5*v))*.0042f+
                    Mathf.Sin(84*v+3*Mathf.Sin(2*angle))*.001f;
                var radial=x*Mathf.Cos(angle)+y*Mathf.Sin(angle);
                vertices.Add(a+dir*distance+radial*(radius+fold*gather));
                weights.Add(weight);
                uv.Add(new(u*2,v));
                if(previous<0 || i==0) continue;
                int p=previous+i, k=row+i;
                faces[material].AddRange(new[]{p-1,p,k,p-1,k,k-1});
            }
            seams.Add((row,row+sides));
            previous=row;
        }

        void Pole(float distance,bool reverse)
        {
            int k=vertices.Count;
            vertices.Add(a+dir*distance);
            weights.Add(weight);
            uv.Add(new(1,distance/.21f));
            for(int i=previous;i<previous+sides;i++)
                faces[Cloth].AddRange(reverse?new[]{k,i+1,i}:new[]{k,i,i+1});
        }

        for(int j=capRows-1;j>0;j--)
        {
            float angle=j*Mathf.PI/(2*capRows);
            Ring(-start*Mathf.Sin(angle),start*Mathf.Cos(angle),0);
            if(j==capRows-1) Pole(-start,true);
        }
        for(int j=0;j<=rows;j++)
        {
            float t=(float)j/rows;
            float gather=Mathf.Sin(Mathf.PI*t);
            float radius=Mathf.Lerp(start,end,t)+(upper?.006f:0)*gather;
            // Sew the reflective band into the fabric so its corners cannot
            // float outside the sleeve when seen along a fully extended arm.
            bool stripe=!upper && j>=30 && j<=31;
            Ring(t*length,radius,gather,stripe?Reflector:Cloth);
        }
        if(!upper) return; // The cuff ends inside the wrist receiver.
        for(int j=1;j<capRows;j++)
        {
            float angle=j*Mathf.PI/(2*capRows);
            Ring(length+end*Mathf.Sin(angle),end*Mathf.Cos(angle),0);
        }
        Pole(length+end,false);
    }

    // Turn the end of the sleeve into a continuous load-bearing collar.
    // Distances in mm from the wrist pivot, negative toward the elbow.
    void Receiver(int fore,Vector3 wrist,Vector3 axis)
    {
        var x=Vector3.Cross(axis,Vector3.up).normalized;
        var z=Vector3.Cross(axis,x);
        var section=new (float y,float radius,int surface)[]{
            (-53,32,Seal),(-53,51,6),(-50,54,6),(-45,54,Seal),
            (-43,52,Metal),(-41,52,Signal),(-36,52,Seal),
            (-35,50,Metal),(-32.5f,46,Seal),(-32.5f,41.5f,Seal),
            (-5.5f,41.5f,Seal),(-5.5f,45,Metal),(-3,45,Seal),
            (0,41,Seal),(2,36,Seal),(2,30,Seal)
        };
        const int sides=48;
        Vector3 Point(int row,int index)
        {
            float a=index*(2*Mathf.PI/sides);
            var radial=x*Mathf.Cos(a)+z*Mathf.Sin(a);
            return wrist+.001f*(axis*section[row].y+radial*section[row].radius);
        }
        for(int row=0;row<section.Length-1;row++)
        for(int i=0;i<sides;i++)
        {
            int k=vertices.Count;
            vertices.Add(Point(row,i));
            vertices.Add(Point(row,i+1));
            vertices.Add(Point(row+1,i+1));
            vertices.Add(Point(row+1,i));
            uv.AddRange(new[]{Vector2.zero,Vector2.right,Vector2.one,Vector2.up});
            for(int j=0;j<4;j++) weights.Add(new BoneWeight{boneIndex0=fore,weight0=1});
            faces[section[row].surface].AddRange(new[]{k,k+1,k+2,k,k+2,k+3});
        }
    }

    void Generate(string side)
    {
        int Index(string name) => System.Array.FindIndex(bones,b=>b && b.name.EndsWith(":"+side+name));
        int arm=Index("Arm"), fore=Index("ForeArm"), hand=Index("Hand");
        var elbow=Joint(fore);
        var wrist=Joint(hand);
        var palm=(Joint(Index("HandIndex1"))+Joint(Index("HandPinky1")))*.5f;
        Vector3 Palm(float t) => Vector3.LerpUnclamped(wrist,palm,t);
        var axis=(wrist-elbow).normalized;
        Sleeve(arm,Joint(arm),elbow,true);
        Sleeve(fore,elbow,wrist-axis*.051f,false);
        Plate(fore,wrist-axis*.049f,wrist+axis*.015f,.056f,.056f,Seal,.97f);
        Receiver(fore,wrist,axis);
        Plate(hand,Palm(-.04f),Palm(1.03f),.052f,.077f,Seal,1.13f);
        Plate(hand,Palm(.09f)+Vector3.up*.012f,Palm(.83f)+Vector3.up*.012f,.041f,.078f,Shell,1.06f);
        Plate(hand,Palm(.24f)+Vector3.up*.033f,Palm(.66f)+Vector3.up*.033f,.005f,.015f,Metal);
        Plate(hand,Palm(.29f)+Vector3.up*.036f,Palm(.61f)+Vector3.up*.036f,.002f,.006f,Signal);
        foreach(var digit in new[]{"Thumb","Index","Middle","Ring","Pinky"})
        {
            int first=Index("Hand"+digit+"1");
            float size=digit=="Thumb"?.025f:digit=="Pinky"?.017f:.021f;
            for (int k=0;k<3;k++)
            {
                int bone=first+k;
                var a=Joint(bone);
                var b=k<2?Joint(bone+1):a+(a-Joint(bone-1)).normalized*.022f;
                var gap=(b-a).normalized*.004f;
                Plate(bone,a-gap*1.6f,b+gap*.6f,size*.9f,size*.9f,Seal);
                Plate(bone,a+gap*.6f,b-gap*.55f,size,size,k==1?Metal:Shell,.93f);
            }
        }
        string path = "Assets/Lab/Resources/Manipulator"+side+".asset";
        var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if(!mesh)
        {
            mesh=new Mesh {name="Manipulator"+side};
            AssetDatabase.CreateAsset(mesh,path);
        }
        mesh.Clear();
        mesh.SetVertices(vertices);
        mesh.SetUVs(0,uv);
        mesh.bindposes=bind;
        mesh.boneWeights=weights.ToArray();
        mesh.subMeshCount=faces.Length;
        for(int i=0;i<faces.Length;i++) mesh.SetTriangles(faces[i],i);
        mesh.RecalculateNormals();
        var normals=mesh.normals;
        foreach(var (first,last) in seams)
            normals[first]=normals[last]=(normals[first]+normals[last]).normalized;
        mesh.normals=normals;
        mesh.RecalculateBounds();
        EditorUtility.SetDirty(mesh);
        var template = new GameObject("Manipulator"+side);
        var skin = template.AddComponent<SkinnedMeshRenderer>();
        skin.sharedMesh = mesh;
        skin.sharedMaterials = new[]{"Seal","Porcelain","Nickel",
            side=="Left"?"IgnitionAmber":"TransferBlue","Coverall","Retroreflective","Piping"}.Select(n=>
                AssetDatabase.LoadAssetAtPath<Material>("Assets/Lab/"+n+".mat")).ToArray();
        PrefabUtility.SaveAsPrefabAsset(template,"Assets/Lab/Resources/Manipulator"+side+".prefab");
        Object.DestroyImmediate(template);
    }

    public static void Build()
    {
        var rig=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/PlayerAndCam.prefab");
        foreach(var side in new[]{"Left","Right"})
        {
            var skin=rig.GetComponentsInChildren<SkinnedMeshRenderer>(true).Single(r=>
                r.transform.parent.name=="FPS_ARMS_"+side.ToUpperInvariant());
            new ManipulatorBuilder(skin).Generate(side);
        }
        AssetDatabase.SaveAssets();
    }
}
