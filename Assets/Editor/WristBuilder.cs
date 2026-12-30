using System;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object=UnityEngine.Object;

// Reuse the left manipulator in its bind pose. The display can be raised
// while gameplay and the character's current animation are both frozen.
public static class WristBuilder
{
    public static void Build()
    {
        var rig=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/PlayerAndCam.prefab");
        var skin=Array.Find(rig.GetComponentsInChildren<SkinnedMeshRenderer>(true),
            s=>s.transform.parent.name=="FPS_ARMS_LEFT");
        var source=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Lab/Resources/ManipulatorLeft.prefab")
            .GetComponent<SkinnedMeshRenderer>();
        var mesh=source.sharedMesh;
        Vector3 Joint(string ending) => mesh.bindposes[Array.FindIndex(skin.bones,
            b=>b && b.name.EndsWith(":Left"+ending))].inverse.MultiplyPoint3x4(Vector3.zero);
        var elbow=Joint("ForeArm");
        var wrist=Joint("Hand");
        var axis=(wrist-elbow).normalized;
        var holder=new GameObject("WristConsole");
        var arm=new GameObject("Manipulator",typeof(MeshFilter),typeof(MeshRenderer));
        arm.transform.SetParent(holder.transform,false);
        arm.transform.localRotation=Quaternion.FromToRotation(axis,Vector3.right);
        arm.transform.localPosition=-(arm.transform.localRotation*Vector3.Lerp(elbow,wrist,.65f));
        arm.GetComponent<MeshFilter>().sharedMesh=mesh;
        arm.GetComponent<MeshRenderer>().sharedMaterials=source.sharedMaterials;
        var casting=AssetDatabase.LoadAssetAtPath<Mesh>("Assets/Lab/Panel.asset");
        void Panel(string mat,float x,float y,float z,float w,float h,float d)
        {
            var o=new GameObject(mat,typeof(MeshFilter),typeof(MeshRenderer));
            o.transform.SetParent(holder.transform,false);
            o.transform.localPosition=new(x,y,z);
            o.transform.localScale=new(w,h,d);
            o.GetComponent<MeshFilter>().sharedMesh=casting;
            o.GetComponent<MeshRenderer>().sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>("Assets/Lab/"+mat+".mat");
        }
        Panel("Seal",0,0,0,.107f,.112f,.114f);
        Panel("Alloy",0,.032f,-.005f,.145f,.073f,.124f);
        Panel("Carbide",0,.036f,-.012f,.137f,.069f,.124f);
        Panel("Glass",0,.036f,-.075f,.112f,.049f,.004f);
        Panel("TransferBlue",0,.072f,-.003f,.102f,.006f,.064f);
        Panel("Light",0,.077f,-.004f,.072f,.004f,.014f);
        for(int s=-1;s<=1;s+=2)
        {
            Panel("Porcelain",s*.068f,.039f,-.013f,.018f,.071f,.123f);
            Panel("Alloy",s*.057f,0,0,.006f,.11f,.112f);
        }
        for(int i=-4;i<=4;i++)
            Panel(i<3?"TransferBlue":"Carbide",.01f*i,.036f,-.078f,.006f,.021f,.003f);
        foreach(var renderer in holder.GetComponentsInChildren<Renderer>())
            renderer.shadowCastingMode=ShadowCastingMode.Off;
        PrefabUtility.SaveAsPrefabAsset(holder,"Assets/Lab/Resources/WristConsole.prefab");
        Object.DestroyImmediate(holder);
    }
}
