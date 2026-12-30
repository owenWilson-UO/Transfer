using System.Linq;
using UnityEditor;
using UnityEngine;

public static class LabEquipment
{
    const string Folder = "Assets/Lab/Resources";
    [MenuItem("Transfer/Refit test units")]
    public static void Refit()
    {
        Build();
        WristBuilder.Build();
        ControlRoom.Generate();
        AssetDatabase.SaveAssets();
    }

    public static void Check() { Refit(); OpeningChecks.Run(); }

    static void Coverall()
    {
        var cloth=RelayBuilder.Surface("Coverall","F56314",0,.23f);
        RelayBuilder.Surface("Piping","B13B10",0,.19f);
        RelayBuilder.Surface("Retroreflective","EBE9D9",.22f,.56f);
        RelayBuilder.Surface("Calibration","FFCA16",.05f,.43f);
        RelayBuilder.Surface("Optic","091820",.46f,.91f);
        const int size=256;
        const string path="Assets/Lab/Twill.asset";
        var tex=AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        if(!tex)
        {
            tex=new Texture2D(size,size,TextureFormat.RGB24,true){name="Twill",anisoLevel=4};
            AssetDatabase.CreateAsset(tex,path);
        }
        var pixels=new Color32[size*size];
        var rng=new System.Random(102);
        for(int i=0;i<pixels.Length;i++)
        {
            int x=i%size,y=i/size;
            bool over=((x/4-y/4)&3)<2;
            byte value=(byte)(225+rng.Next(11)+(((over?x:y)&3) is 1 or 2?18:-4));
            pixels[i]=new Color32(value,value,value,255);
        }
        tex.SetPixels32(pixels);
        tex.Apply();
        EditorUtility.SetDirty(tex);
        cloth.SetTexture("_BaseMap",tex);
    }

    public static void Build()
    {
        if (!AssetDatabase.IsValidFolder(Folder))
            AssetDatabase.CreateFolder("Assets/Lab", "Resources");
        Coverall();
        RelayBuilder.Surface("Porcelain","D6DFDE",.17f,.53f);
        RelayBuilder.Surface("Carbide","33414E",.57f,.52f);
        RelayBuilder.Surface("Seal","182532",.08f,.29f);
        RelayBuilder.Surface("Nickel","A5B4BE",.74f,.66f);
        RelayBuilder.Surface("Copper","CC7442",.71f,.63f);
        RelayBuilder.Surface("TransferBlue","00BBFF",.15f,.62f,1.8f);
        RelayBuilder.Surface("IgnitionAmber","FF550C",.17f,.53f,1.8f);
        RelayBuilder.Surface("LinkViolet","AD64FF",.12f,.6f,1.8f);
        foreach (var name in new[]{"Transfer","Ignition","Psylink","Unit07"})
        {
            var imported = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Lab/Models/{name}.fbx");
            var o = new GameObject(name);
            o.AddComponent<MeshFilter>().sharedMesh = imported.GetComponentInChildren<MeshFilter>().sharedMesh;
            var mats = imported.GetComponentInChildren<MeshRenderer>().sharedMaterials.Select(
                m => AssetDatabase.LoadAssetAtPath<Material>($"Assets/Lab/{m.name}.mat")).ToArray();
            if (mats.Any(m => !m)) throw new System.Exception("Unmapped material in " + name);
            o.AddComponent<MeshRenderer>().sharedMaterials = mats;
            PrefabUtility.SaveAsPrefabAsset(o,$"{Folder}/Lab{name}.prefab");
            Object.DestroyImmediate(o);
        }
        ManipulatorBuilder.Build();
    }

    public static GameObject Place(string name, Transform parent) =>
        (GameObject)PrefabUtility.InstantiatePrefab(
            AssetDatabase.LoadAssetAtPath<GameObject>($"{Folder}/Lab{name}.prefab"),parent);
}
