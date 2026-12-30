using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using Object=UnityEngine.Object;

// Run on disposable imports only. Do not change importers on source assets.
public static class TransferRigAudit
{
    public const string Folder="Assets/Editor/TransferProbe";
    const string Source="Assets/Models/FPS_ARMS.fbx";
    const string Hand="Arms_Rig/root/mixamorig8:RightArm/mixamorig8:RightForeArm/mixamorig8:RightHand";

    public static string Import(string name)
    {
        if(name!="Unchanged" && name!="Pulse") throw new ArgumentException(name);
        string path=Folder+"/"+name+".fbx";
        if(!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets/Editor","TransferProbe");
        File.Copy("Logs/AnimationLab/"+name+".fbx",path,false);
        AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
        var m=(ModelImporter)AssetImporter.GetAtPath(path);
        m.animationType=ModelImporterAnimationType.Generic;
        m.avatarSetup=ModelImporterAvatarSetup.NoAvatar;
        m.animationCompression=ModelImporterAnimationCompression.Off;
        m.resampleCurves=false;
        var settings=m.defaultClipAnimations;
        foreach(var item in settings) item.loopTime=true;
        m.clipAnimations=settings;
        m.SaveAndReimport();
        return path;
    }

    static AnimationClip Take(string path)=>AssetDatabase.LoadAllAssetsAtPath(path)
        .OfType<AnimationClip>().First(c=>!c.name.StartsWith("__preview__"));

    static Transform[] Skeleton(GameObject g)=>g.GetComponentsInChildren<Transform>(true)
        .Where(t=>t.name.Contains("mixamorig8:") || t.name=="root" || t.name=="Arms_Rig").ToArray();

    public static string Compare(string name)
    {
        string test=Folder+"/"+name+".fbx";
        var src=Take(Source);
        var dst=Take(test);
        var a=Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Source));
        var b=Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(test));
        var ma=new Mesh(); var mb=new Mesh();
        try
        {
            var bones=Skeleton(a);
            var paths=bones.Select(t=>AnimationUtility.CalculateTransformPath(t,a.transform)).ToArray();
            var mapped=paths.Select(p=>b.transform.Find(p)).ToArray();
            var sa=a.GetComponentInChildren<SkinnedMeshRenderer>();
            var sb=b.GetComponentInChildren<SkinnedMeshRenderer>();
            string report=$"{name}: paths {mapped.Count(t=>t)}/{bones.Length}, imported {Skeleton(b).Length}, "+
                $"fps {src.frameRate}/{dst.frameRate}, seconds {src.length}/{dst.length}, events {src.events.Length}/{dst.events.Length}, "+
                $"vertices {sa.sharedMesh.vertexCount}/{sb.sharedMesh.vertexCount}, root {src.hasRootCurves}/{dst.hasRootCurves}, "+
                $"avatars {AssetDatabase.LoadAssetAtPath<Avatar>(Source)!=null}/{AssetDatabase.LoadAssetAtPath<Avatar>(test)!=null}\n";
            if(mapped.All(t=>t))
            {
                for(int frame=-1;frame<=60;frame+=frame<0?1:5)
                {
                    if(frame>=0)
                    {
                        src.SampleAnimation(a,Mathf.Min(frame/src.frameRate,src.length-.00001f));
                        dst.SampleAnimation(b,Mathf.Min(frame/dst.frameRate,dst.length-.00001f));
                    }
                    float pos=0,angle=0,scale=0,other=0;
                    for(int i=0;i<bones.Length;i++)
                    {
                        var l=bones[i]; var r=mapped[i];
                        pos=Mathf.Max(pos,Vector3.Distance(l.position,r.position));
                        float turn=Quaternion.Angle(l.rotation,r.rotation);
                        angle=Mathf.Max(angle,turn);
                        if(!paths[i].Contains(":RightHand")) other=Mathf.Max(other,turn);
                        scale=Mathf.Max(scale,Vector3.Distance(l.lossyScale,r.lossyScale));
                    }
                    sa.BakeMesh(ma); sb.BakeMesh(mb);
                    var v=ma.vertices; var w=mb.vertices;
                    float change=0;
                    if(v.Length==w.Length)
                        for(int k=0;k<v.Length;k++) change=Mathf.Max(change,
                            Vector3.Distance(sa.transform.TransformPoint(v[k]),sb.transform.TransformPoint(w[k])));
                    else change=float.NaN;
                    report+=$"{frame}: mm {pos*1000:F4}, deg {angle:F4}, unaffected deg {other:F4}, scale {scale:G5}, vertex mm {change*1000:F4}\n";
                }
            }
            File.WriteAllText("Logs/AnimationLab/"+name+".txt",report);
            return report;
        }
        finally
        {
            Object.DestroyImmediate(a); Object.DestroyImmediate(b);
            Object.DestroyImmediate(ma); Object.DestroyImmediate(mb);
        }
    }

    public static string DuplicateIdle()
    {
        const string target=Folder+"/WristPulse.anim";
        if(!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets/Editor","TransferProbe");
        if(File.Exists(target) || !AssetDatabase.CopyAsset(TransferReview.Idle,target))
            throw new IOException("Refusing to replace "+target);
        var idle=AssetDatabase.LoadAssetAtPath<AnimationClip>(TransferReview.Idle);
        var test=AssetDatabase.LoadAssetAtPath<AnimationClip>(target);
        var bindings="xyzw".Select(axis=>EditorCurveBinding.FloatCurve(Hand,typeof(Transform),"m_LocalRotation."+axis)).ToArray();
        var src=bindings.Select(b=>AnimationUtility.GetEditorCurve(idle,b)).ToArray();
        var dst=bindings.Select(b=>new AnimationCurve()).ToArray();
        for(int f=0;f<=Mathf.RoundToInt(idle.length*idle.frameRate);f++)
        {
            float t=f/idle.frameRate;
            var q=new Quaternion(src[0].Evaluate(t),src[1].Evaluate(t),src[2].Evaluate(t),src[3].Evaluate(t)).normalized;
            float u=Mathf.InverseLerp(.44f,2.84f,t);
            q*=Quaternion.AngleAxis(9*Mathf.Pow(Mathf.Sin(Mathf.PI*u),2),Vector3.up);
            for(int i=0;i<4;i++) dst[i].AddKey(t,q[i]);
        }
        AnimationUtility.SetEditorCurves(test,bindings,dst);
        AssetDatabase.SaveAssetIfDirty(test);
        if(!Mathf.Approximately(idle.length,test.length) || idle.frameRate!=test.frameRate ||
           idle.events.Length!=test.events.Length || idle.hasRootCurves!=test.hasRootCurves)
            throw new Exception("Clip settings changed.");
        return target;
    }
}
