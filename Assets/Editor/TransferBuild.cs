using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.Rendering;
using UnityEngine;
using UnityEngine.Rendering;

public static class TransferBuild
{
    internal static bool Preview { get; private set; }

    // DX11 playtest only. Normal editor builds retain the project's full API list.
    public static void Playtest()
    {
        const BuildTarget target = BuildTarget.StandaloneWindows64;
        var apis = PlayerSettings.GetGraphicsAPIs(target);
        bool automatic = PlayerSettings.GetUseDefaultGraphicsAPIs(target);
        try
        {
            Preview = true;
            PlayerSettings.SetUseDefaultGraphicsAPIs(target,false);
            PlayerSettings.SetGraphicsAPIs(target,new[]{GraphicsDeviceType.Direct3D11});
            Windows();
        }
        finally
        {
            Preview = false;
            PlayerSettings.SetGraphicsAPIs(target,apis);
            PlayerSettings.SetUseDefaultGraphicsAPIs(target,automatic);
        }
    }

    public static void Windows()
    {
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(),
            locationPathName = "Builds/Windows/Transfer.exe",
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.CompressWithLz4
        });
        if (report.summary.result != BuildResult.Succeeded)
            throw new System.Exception("Windows build failed. See the Unity log.");
    }
}

// The lab scenes do not use terrain, baked lighting or fog. Limit this optimization
// to the explicit playtest build, so future scenes can use those features normally.
public sealed class PlaytestVariants : IPreprocessShaders
{
    public int callbackOrder => 10000;
    static readonly HashSet<string> Optional = new()
    {
        "LIGHTMAP_ON","DYNAMICLIGHTMAP_ON","DIRLIGHTMAP_COMBINED","LIGHTMAP_SHADOW_MIXING",
        "SHADOWS_SHADOWMASK","_MIXED_LIGHTING_SUBTRACTIVE","_LIGHT_COOKIES",
        "_DBUFFER_MRT1","_DBUFFER_MRT2","_DBUFFER_MRT3","_SHADOWS_SOFT_LOW",
        "_SHADOWS_SOFT_MEDIUM","_REFLECTION_PROBE_BOX_PROJECTION","_REFLECTION_PROBE_BLENDING",
        "FOG_LINEAR","FOG_EXP","FOG_EXP2","DEBUG_DISPLAY","_ADDITIONAL_LIGHTS_VERTEX",
        "_MAIN_LIGHT_SHADOWS_SCREEN","_LIGHT_LAYERS","_CLUSTER_LIGHT_LOOP",
        "PROBE_VOLUMES_L1","PROBE_VOLUMES_L2"
    };
    public void OnProcessShader(Shader shader, ShaderSnippetData snippet, IList<ShaderCompilerData> variants)
    {
        if (!TransferBuild.Preview) return;
        if (shader.name.StartsWith("Hidden/TerrainEngine/"))
        {
            variants.Clear();
            return;
        }
        if (variants.Count < 32) return;
        // Some passes always require a keyword (for example light layers).
        // Preserve it when there is no alternative for that material/pass.
        var selected = new Dictionary<string, (int cost, ShaderCompilerData data)>();
        foreach (var variant in variants)
        {
            var names = variant.shaderKeywordSet.GetShaderKeywords().Select(k=>k.name).ToArray();
            string key = variant.graphicsTier + "/" + string.Join(" ", names.Where(n => !Optional.Contains(n)));
            int cost = names.Count(Optional.Contains);
            if (!selected.TryGetValue(key, out var existing) || cost < existing.cost)
                selected[key] = (cost,variant);
        }
        variants.Clear();
        foreach(var variant in selected.Values) variants.Add(variant.data);
    }
}
