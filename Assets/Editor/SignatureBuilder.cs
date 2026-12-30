using System;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object=UnityEngine.Object;

public static class SignatureBuilder
{
    [MenuItem("Tools/Transfer/Bake signature knives")]
    public static void Build()
    {
        RelayBuilder.Surface("Forged","293242",.62f,.43f);
        RelayBuilder.Surface("Honed","59677A",.66f,.62f);
        RelayBuilder.Surface("Kiln","FF6A0B",.06f,.36f,2.32f);
        BakeKnife("ArcKnife");
        BakeIgnition();
        BakeHand();
    }

    [MenuItem("Tools/Transfer/Bake Ignition blade")]
    public static void BakeIgnition()
    {
        const string path="Assets/Lab/WhiteHeat.mat";
        var shader=AssetDatabase.LoadAssetAtPath<Shader>("Assets/Lab/WhiteHeat.shader");
        if(!shader || ShaderUtil.ShaderHasError(shader)) throw new Exception("Invalid White Heat shader");
        if(!AssetDatabase.LoadAssetAtPath<Material>(path))
            AssetDatabase.CreateAsset(new Material(shader),path);
        BakeKnife("EmberKnife");
    }

    static void BakeKnife(string id)
    {
        var src=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Lab/Models/"+id+".fbx");
        var go=new GameObject(id);
        try
        {
            var mesh=src.GetComponentInChildren<MeshFilter>().sharedMesh;
            go.AddComponent<MeshFilter>().sharedMesh=mesh;
            var materials=src.GetComponentInChildren<MeshRenderer>().sharedMaterials.Select(m=>{
                var name=m.name.Split('.')[0];
                var mat=AssetDatabase.LoadAssetAtPath<Material>("Assets/Lab/"+name+".mat");
                if(!mat) throw new Exception("Unmapped "+name);
                return mat;
            }).ToArray();
            go.AddComponent<MeshRenderer>().sharedMaterials=materials;
            Debug.Log(id+" bounds "+mesh.bounds+" materials "+string.Join(",",materials.Select(m=>m.name)));
            PrefabUtility.SaveAsPrefabAsset(go,"Assets/Lab/Resources/"+id+".prefab");
        }
        finally {Object.DestroyImmediate(go);}
    }

    public static void BakeHand()=>BakeHand("SignatureHand","BladeGrip");

    [MenuItem("Tools/Transfer/Bake channeling hands")]
    public static void BakeChannel()
    {
        BakeHand("ChannelHands","ChannelHands");
        const string folder="Assets/Lab/Resources/";
        if(!Resources.Load<SummonSettings>("SummonSettings"))
            AssetDatabase.CreateAsset(ScriptableObject.CreateInstance<SummonSettings>(),folder+"SummonSettings.asset");
        if(!Resources.Load<Material>("ChannelSurfaceMaterial"))
            AssetDatabase.CreateAsset(new Material(Resources.Load<Shader>("ChannelSurface")),folder+"ChannelSurfaceMaterial.mat");
        AssetDatabase.SaveAssets();
    }
    static void BakeHand(string model,string name)
    {
        string path="Assets/Editor/TransferProbe/"+model+".fbx";
        var importer=(ModelImporter)AssetImporter.GetAtPath(path);
        importer.animationType=ModelImporterAnimationType.Generic;
        importer.avatarSetup=ModelImporterAvatarSetup.NoAvatar;
        importer.animationCompression=ModelImporterAnimationCompression.Off;
        importer.resampleCurves=false;
        importer.SaveAndReimport();
        var clip=AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().First(c=>!c.name.StartsWith("__preview__"));
        if(Mathf.Abs(clip.length-1)>.001f || Mathf.Abs(clip.frameRate-60)>.01f)
            throw new Exception("Gesture needs one second at 60 fps. Read "+clip.length+" / "+clip.frameRate);
        var rig=Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(path));
        try
        {
            var joints=rig.GetComponentsInChildren<Transform>().Where(t=>(t.name.Contains(":RightHand") || t.name.Contains(":LeftHand") && !t.name.EndsWith(":LeftHand")) &&
                !t.name.EndsWith("_end")).OrderBy(t=>t.name.EndsWith(":RightHand")?0:1).ToArray();
            if(joints.Length!=31 || !joints[0].name.EndsWith(":RightHand")) throw new Exception("Check finger skeleton");
            string asset="Assets/Lab/Resources/"+name+".asset";
            var keys=AssetDatabase.LoadAssetAtPath<GripKeys>(asset);
            if(!keys){keys=ScriptableObject.CreateInstance<GripKeys>();AssetDatabase.CreateAsset(keys,asset);}
            keys.bones=joints.Select(t=>t.name).ToArray();
            keys.keys=new Quaternion[61*joints.Length];
            for(int i=0;i<=60;i++)
            {
                clip.SampleAnimation(rig,i/60f);
                for(int j=0;j<joints.Length;j++) keys.keys[j*61+i]=joints[j].localRotation;
            }
            Debug.Log("Grip keys "+keys.bones.Length+" channels, wrist excursion "+Quaternion.Angle(keys.keys[0],keys.keys[9]));
            EditorUtility.SetDirty(keys);
            AssetDatabase.SaveAssetIfDirty(keys);
        }
        finally { Object.DestroyImmediate(rig); }
    }
}
