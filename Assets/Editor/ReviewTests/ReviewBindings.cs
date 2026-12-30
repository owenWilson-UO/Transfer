using System.Linq;
using UnityEngine;
using UnityEditor;
using NUnit.Framework;

public class ReviewBindings
{
    [Test]
    public void GestureMatchesRigAndReturnsToRest()
    {
        var source=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Models/FPS_ARMS.fbx");
        var names=source.GetComponentsInChildren<Transform>(true).Select(b=>b.name).ToArray();
        var baked=AssetDatabase.LoadMainAssetAtPath("Assets/Lab/Resources/BladeGrip.asset");
        using var data=new SerializedObject(baked);
        var joints=data.FindProperty("bones");
        var keys=data.FindProperty("keys");
        Assert.AreEqual(31,joints.arraySize);
        Assert.AreEqual(61*joints.arraySize,keys.arraySize);
        for(int j=0;j<joints.arraySize;j++)
        {
            string bone=joints.GetArrayElementAtIndex(j).stringValue;
            CollectionAssert.Contains(names,bone);
            Quaternion At(int f)=>keys.GetArrayElementAtIndex(j*61+f).quaternionValue;
            Assert.Less(Quaternion.Angle(At(0),At(60)),.1f,bone);
            if(j==0) Assert.Greater(Quaternion.Angle(At(0),At(9)),10f);
        }
    }

    [TestCase("EmberKnife","Kiln")]
    [TestCase("ArcKnife","")]
    public void NewBladeIsVisualOnly(string id,string core)
    {
        var source=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Lab/Resources/"+id+".prefab");
        Assert.IsEmpty(source.GetComponentsInChildren<Collider>(true));
        Assert.IsEmpty(source.GetComponentsInChildren<Rigidbody>(true));
        var materials=source.GetComponent<MeshRenderer>().sharedMaterials;
        Assert.IsTrue(materials.Length>0 && materials.All(m=>m && m.shader));
        if(core!="")
        {
            CollectionAssert.Contains(materials.Select(m=>m.name).ToArray(),core);
            var heat=materials.Single(m=>m.name=="WhiteHeat");
            Assert.AreEqual("Transfer/White Heat",heat.shader.name);
            var mesh=source.GetComponent<MeshFilter>().sharedMesh;
            Assert.AreEqual(mesh.subMeshCount,materials.Length);
            Assert.IsTrue(mesh.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.TexCoord0));
            Assert.AreEqual(.2566f,mesh.bounds.max.y,.001f,"Heated point");
            Assert.AreEqual(-.1595f,mesh.bounds.min.y,.001f,"Original pommel");
        }
    }

    [Test]
    public void ChannelPoseKeysMatchTheExistingFlip()
    {
        using var old=new SerializedObject(Resources.Load("BladeGrip"));
        using var next=new SerializedObject(Resources.Load("ChannelHands"));
        var joints=next.FindProperty("bones");
        Assert.AreEqual(31,joints.arraySize);
        var keys=next.FindProperty("keys");
        Assert.AreEqual(61*31,keys.arraySize);
        for(int j=0;j<31;j++)
        {
            Assert.AreEqual(old.FindProperty("bones").GetArrayElementAtIndex(j).stringValue,
                joints.GetArrayElementAtIndex(j).stringValue);
            for(int frame=0;frame<61;frame++)
            {
                var q=keys.GetArrayElementAtIndex(j*61+frame).quaternionValue;
                Assert.AreEqual(1,Quaternion.Dot(q,q),.001);
            }
        }
        var surface=Resources.Load<Material>("ChannelSurfaceMaterial");
        Assert.AreEqual("Transfer/Channel Surface",surface.shader.name);
        Assert.IsFalse(ShaderUtil.ShaderHasError(surface.shader));
        Assert.IsNotNull(Resources.Load("SummonSettings"));
        foreach(string name in new[]{"Converge","Condense","ArcHold","SparkTip","Kindle","Crucible","Fracture","Cinders",
            "FireCast","Char","FlareHit","Timber","Splinter","Buckle"})
            Assert.IsNotNull(Resources.Load<AudioClip>("ControlAudio/"+name),name);
    }

    [Test]
    public void BothHandsCanPlayIdle()
    {
        var clip=AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/Models/Animations/FP_Idle.anim");
        var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/PlayerAndCam.prefab");
        var rigs=prefab.GetComponentsInChildren<Animator>(true)
            .Where(a=>a.runtimeAnimatorController && a.runtimeAnimatorController.name=="FP_Dummy").ToArray();
        Assert.AreEqual(2,rigs.Length);
        foreach(var a in rigs)
        {
            CollectionAssert.Contains(a.runtimeAnimatorController.animationClips,clip);
            // The prefab strips the opposite arm from each copy of FPS_ARMS.
            var side=a.name.EndsWith("_RIGHT")?"Right":"Left";
            var bindings=AnimationUtility.GetCurveBindings(clip);
            foreach(string joint in new[]{"Arm","ForeArm","Hand","HandIndex1","HandThumb1"})
            {
                var path=bindings.First(b=>b.path.EndsWith(":"+side+joint)).path;
                Assert.IsNotNull(a.transform.Find(path),a.name+" / "+path);
            }
            Assert.IsFalse(a.applyRootMotion);
        }
    }

    [Test]
    public void PreviewOverrideIsTransient()
    {
        var controller=AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>("Assets/Models/FP_Dummy.controller");
        var original=controller.animationClips.First(c=>c.name=="FP_Idle");
        var duplicate=Object.Instantiate(original);
        var temporary=new AnimatorOverrideController(controller);
        try
        {
            temporary["FP_Idle"]=duplicate;
            Assert.AreEqual(duplicate,temporary["FP_Idle"]);
            Assert.AreEqual(original.length,duplicate.length);
            Assert.AreEqual(original.frameRate,duplicate.frameRate);
            Assert.AreEqual(original.events.Length,duplicate.events.Length);
            CollectionAssert.DoesNotContain(controller.animationClips,duplicate);
        }
        finally
        {
            Object.DestroyImmediate(temporary);
            Object.DestroyImmediate(duplicate);
        }
    }
}
