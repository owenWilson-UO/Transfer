using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

// Keep the pod model untouched. Bake its mechanical pieces into two skins.
// Only the visible body needs the suit UVs, hard normals and material slots.
public static class PrototypeBodyBuilder
{
    static int[] Classify(Mesh source)
    {
        // Reconnect split normals at machined edges before assigning whole
        // parts. In particular the knee plates and thigh pockets must stay rigid.
        var v=source.vertices;
        int[] root=Enumerable.Range(0,v.Length).ToArray();
        int Find(int i)
        {
            while(i!=root[i]) {root[i]=root[root[i]]; i=root[i];}
            return i;
        }
        var match=new Dictionary<Vector3Int,int>();
        for(int i=0;i<v.Length;i++)
        {
            var point=Vector3Int.RoundToInt(v[i]*100000);
            if(match.TryGetValue(point,out int j)) root[i]=j;
            else match[point]=i;
        }
        var triangles=source.triangles;
        for(int j=0;j<triangles.Length;j+=3)
        {
            int first=Find(triangles[j]);
            root[Find(triangles[j+1])]=first;
            root[Find(triangles[j+2])]=first;
        }
        var joint=new int[v.Length];
        foreach(var part in Enumerable.Range(0,v.Length).GroupBy(Find))
        {
            var bounds=new Bounds(v[part.First()],Vector3.zero);
            foreach(int i in part) bounds.Encapsulate(v[i]);
            var c=bounds.center;
            int side=c.x<0?0:1;
            int bone;
            if(Mathf.Abs(c.x)>(c.y<.9f?.234f:.21f))
                bone=c.y>1.09f?9+side:-1; // replace both gauntlets with the live manipulators
            else if(c.y>1.582f) bone=8;
            else if(c.y>=1.155f) bone=1;
            else if(c.y>.929f) bone=0;
            else bone=2+side*3+(c.y>.55f?0:c.y>.158f?1:2);
            foreach(int i in part) joint[i]=bone;
        }
        return joint;
    }

    static void Save(Mesh m,string id)
    {
        m.name=id;
        m.RecalculateBounds();
        var path="Assets/Lab/Resources/"+id+".asset";
        var existing=AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if(!existing) AssetDatabase.CreateAsset(m,path);
        else
        {
            EditorUtility.CopySerialized(m,existing);
            EditorUtility.SetDirty(existing);
            Object.DestroyImmediate(m);
        }
    }

    [MenuItem("Tools/Transfer/Rebuild Unit 07 body")]
    public static void Build()
    {
        var source=Resources.Load<GameObject>("LabUnit07").GetComponent<MeshFilter>().sharedMesh;
        var joint=Classify(source);
        var vertices=source.vertices;
        var view=new Mesh();
        var bind=PrototypeBody.Pivots.Select(p=>Matrix4x4.Translate(-p)).ToList();
        var keep=Enumerable.Range(0,vertices.Length).Where(i=>joint[i]>=0 && joint[i]<8).ToArray();
        if(keep.Length>65535) view.indexFormat=IndexFormat.UInt32;
        var map=new int[vertices.Length];
        for(int i=0;i<keep.Length;i++) map[keep[i]]=i;
        var normals=source.normals;
        var uv=source.uv;
        var tangents=source.tangents;
        view.vertices=keep.Select(i=>vertices[i]).ToArray();
        view.normals=keep.Select(i=>normals[i]).ToArray();
        if(uv.Length>0) view.uv=keep.Select(i=>uv[i]).ToArray();
        if(tangents.Length>0) view.tangents=keep.Select(i=>tangents[i]).ToArray();
        view.bindposes=bind.Take(8).ToArray();
        view.boneWeights=keep.Select(i=>new BoneWeight{boneIndex0=joint[i],weight0=1}).ToArray();
        view.subMeshCount=source.subMeshCount;
        for(int s=0;s<source.subMeshCount;s++)
            view.SetTriangles(source.GetTriangles(s).Where(i=>joint[i]>=0 && joint[i]<8).Select(i=>map[i]).ToArray(),s);
        Save(view,"Unit07View");

        // One shadow pass. Weld vertices only within the same rigid joint.
        var positions=new List<Vector3>();
        var skin=new List<BoneWeight>();
        var faces=new List<int>();
        var lookup=new Dictionary<(int,Vector3Int),int>();
        void Add(Mesh mesh,int[] joints,float grid)
        {
            var points=mesh.vertices;
            var ids=new int[points.Length];
            for(int i=0;i<points.Length;i++)
            {
                if(joints[i]<0) continue;
                var key=(joints[i],Vector3Int.RoundToInt(points[i]*grid));
                if(!lookup.TryGetValue(key,out int index))
                {
                    lookup[key]=index=positions.Count;
                    positions.Add(points[i]);
                    skin.Add(new BoneWeight{boneIndex0=joints[i],weight0=1});
                }
                ids[i]=index;
            }
            var indices=mesh.triangles;
            for(int i=0;i<indices.Length;i+=3)
            {
                if(joints[indices[i]]<0) continue;
                int a=ids[indices[i]],b=ids[indices[i+1]],c=ids[indices[i+2]];
                if(a==b || a==c || b==c) continue;
                faces.Add(a); faces.Add(b); faces.Add(c);
            }
        }
        Add(source,joint,300);
        var rig=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/PlayerAndCam.prefab");
        foreach(var side in new[]{"Left","Right"})
        {
            var arm=Resources.Load<GameObject>("Manipulator"+side).GetComponent<SkinnedMeshRenderer>().sharedMesh;
            var bones=rig.GetComponentsInChildren<SkinnedMeshRenderer>(true)
                .Single(r=>r.transform.parent.name=="FPS_ARMS_"+side.ToUpperInvariant()).bones;
            int shoulder=System.Array.FindIndex(bones,b=>b && b.name.EndsWith(":"+side+"Arm"));
            if(shoulder<0 || bones.Length!=arm.bindposes.Length) throw new System.Exception("Unmapped arm "+side);
            Add(arm,arm.boneWeights.Select(b=>b.boneIndex0==shoulder?-1:b.boneIndex0+bind.Count).ToArray(),10000);
            bind.AddRange(arm.bindposes);
        }
        var caster=new Mesh();
        if(positions.Count>65535) caster.indexFormat=IndexFormat.UInt32;
        caster.SetVertices(positions);
        caster.bindposes=bind.ToArray();
        caster.boneWeights=skin.ToArray();
        caster.SetTriangles(faces,0);
        caster.RecalculateNormals();
        Save(caster,"Unit07Caster");
        AssetDatabase.SaveAssets();
        Debug.Log($"UNIT07 view {keep.Length}, caster {positions.Count}, bones {bind.Count}");
    }
}
