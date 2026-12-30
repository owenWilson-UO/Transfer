using UnityEditor;
using UnityEngine;
using System.Collections.Generic;
using System.Linq;
using B = UnityEngine.HumanBodyBones;

// Bind complete mechanical parts rigidly. Keep the original humanoid controller,
// root motion and trigger timings, with no bending across metal panels.
public static class WorkerRig
{
    public static IdleBehaviorController Create(Camera camera,Material paint)
    {
        var model = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Models/Ch32_nonPBR.fbx"));
        model.name="Maintenance   /   W-03";
        model.tag="Player";
        var rig=model.GetComponent<Animator>();
        rig.runtimeAnimatorController=AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(
            "Assets/Models/MainMenuAnimations/MainMenuCharacter.controller");
        rig.applyRootMotion=true;
        rig.cullingMode=AnimatorCullingMode.AlwaysAnimate;
        foreach(var r in model.GetComponentsInChildren<Renderer>()) Object.DestroyImmediate(r);
        var source=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Lab/Resources/LabUnit07.prefab");
        var mesh=Object.Instantiate(source.GetComponent<MeshFilter>().sharedMesh);
        mesh.name="Service chassis";
        var vertices=mesh.vertices;
        var bones=new List<Transform>();
        var bind=new List<Matrix4x4>();
        var weights=new BoneWeight[vertices.Length];
        // Coincident vertices along hard edges share a mechanical island.
        int[] root=Enumerable.Range(0,vertices.Length).ToArray();
        int Find(int n) => root[n]==n?n:root[n]=Find(root[n]);
        var seen = new Dictionary<Vector3Int,int>();
        for(int i=0;i<vertices.Length;i++)
        {
            var key=Vector3Int.RoundToInt(vertices[i]*100000);
            if(seen.TryGetValue(key,out var first)) root[i]=first;
            else seen.Add(key,i);
        }
        var triangles=mesh.triangles;
        for(int j=0;j<triangles.Length;j+=3)
        {
            int i=Find(triangles[j]);
            root[Find(triangles[j+1])]=i;
            root[Find(triangles[j+2])]=i;
        }
        void Bind(IEnumerable<int> island,B bone, Vector3 pivot,B next=B.LastBone)
        {
            var joint=rig.GetBoneTransform(bone);
            int n=bones.IndexOf(joint);
            if(n<0)
            {
                n=bones.Count;
                bones.Add(joint);
                var position=joint.position;
                var rotation=Quaternion.identity;
                float lengthScale=1;
                if(next!=B.LastBone)
                {
                    var delta=rig.GetBoneTransform(next).position-joint.position;
                    rotation=Quaternion.FromToRotation(Vector3.down,delta);
                    float restLength=bone switch {
                        B.LeftUpperArm or B.RightUpperArm=>.322f,
                        B.LeftLowerArm or B.RightLowerArm=>.300f,
                        B.LeftUpperLeg or B.RightUpperLeg=>.388f,
                        _=>.381f};
                    lengthScale=delta.magnitude/restLength;
                }
                if(bone==B.Head) position+=Vector3.up*.067f;
                if(bone==B.LeftHand || bone==B.RightHand)
                    rotation=Quaternion.FromToRotation(Vector3.down,joint.position-joint.parent.position);
                bind.Add(joint.worldToLocalMatrix * Matrix4x4.TRS(position,rotation,new Vector3(1,lengthScale,1)) *
                    Matrix4x4.Translate(-pivot));
                Debug.Log("Joint "+bone+" "+joint.position+" "+rotation.eulerAngles);
            }
            foreach(int i in island) weights[i]=new BoneWeight{boneIndex0=n,weight0=1};
        }
        foreach(var island in Enumerable.Range(0,vertices.Length).GroupBy(Find))
        {
            Bounds bounds=new(vertices[island.First()],Vector3.zero);
            foreach(int i in island) bounds.Encapsulate(vertices[i]);
            var center=bounds.center;
            float y=center.y;
            bool l=center.x<0;
            float x=l?-.286f:.286f;
            // Trouser pocket hardware projects beyond the hip. Keep its
            // fasteners with the thigh even when a hand moves past it.
            float armEdge=y<.89f?.233f:.2f;
            if(Mathf.Abs(center.x)>armEdge)
            {
                var upper=l?B.LeftUpperArm:B.RightUpperArm;
                var lower=l?B.LeftLowerArm:B.RightLowerArm;
                var hand=l?B.LeftHand:B.RightHand;
                if(y>1.15f) Bind(island,upper,new(x,1.436f,0),lower);
                else if(y>.85f) Bind(island,lower,new(x,1.114f,0),hand);
                else Bind(island,hand,new(x,.814f,0));
            }
            else if(y>=1.6f) Bind(island,B.Head,new(0,1.62f,0));
            else if(y>=1.2f) Bind(island,B.Chest,new(0,1.209f,0));
            else if(y>=.93f) Bind(island,B.Hips,new(0,.95f,0));
            else
            {
                x=l?-.107f:.107f;
                var lower=l?B.LeftLowerLeg:B.RightLowerLeg;
                var foot=l?B.LeftFoot:B.RightFoot;
                if(y>.55f) Bind(island,l?B.LeftUpperLeg:B.RightUpperLeg,new(x,.893f,0),lower);
                else if(y>.16f) Bind(island,lower,new(x,.505f,0),foot);
                else Bind(island,foot,new(x,.124f,0));
            }
        }
        mesh.boneWeights=weights;
        mesh.bindposes=bind.ToArray();
        const string path="Assets/Lab/Worker.asset";
        var saved=AssetDatabase.LoadAssetAtPath<Mesh>(path);
        // Rebuild the persisted buffers together. CopySerialized can leave the
        // old 16-bit vertex stream behind when an FBX moves to 32-bit indices.
        if(saved)
        {
            saved.Clear(false);
            saved.indexFormat=mesh.indexFormat;
            saved.vertices=vertices;
            saved.normals=mesh.normals;
            saved.tangents=mesh.tangents;
            saved.uv=mesh.uv;
            saved.subMeshCount=mesh.subMeshCount;
            for(int k=0;k<mesh.subMeshCount;k++) saved.SetTriangles(mesh.GetTriangles(k),k);
            saved.bindposes=bind.ToArray();
            saved.boneWeights=weights;
            saved.RecalculateBounds();
            EditorUtility.SetDirty(saved);
            Object.DestroyImmediate(mesh);
        }
        else {AssetDatabase.CreateAsset(mesh,path);saved=mesh;}
        var skin=model.AddComponent<SkinnedMeshRenderer>();
        skin.sharedMesh=saved;
        skin.sharedMaterials=source.GetComponent<MeshRenderer>().sharedMaterials
            .Select(m=>m.name=="TransferBlue"?paint:m).ToArray();
        skin.bones=bones.ToArray();
        skin.rootBone=model.transform;
        skin.localBounds=new Bounds(Vector3.up,Vector3.one*5);
        var box=model.AddComponent<BoxCollider>();
        box.center=Vector3.up*.91f;
        box.size=new Vector3(.77f,1.86f,.55f);
        var worker=model.AddComponent<IdleBehaviorController>();
        worker.interval=20;
        worker.mainCamera=camera;
        model.transform.SetPositionAndRotation(new Vector3(1.06f,.07f,.12f),Quaternion.Euler(0,198,0));
        return worker;
    }
}
