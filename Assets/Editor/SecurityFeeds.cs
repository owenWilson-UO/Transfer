using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;

// Capture existing level geometry once, without loading levels or rendering
// extra cameras in the running menu.
public static class SecurityFeeds
{
    const int Width=384, Height=216;
    public const string Path="Assets/Lab/SecurityFeeds.png";

    public static void Bake()
    {
        if(!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        var setup=EditorSceneManager.GetSceneManagerSetup();
        var previous=RenderTexture.active;
        var atlas=new Texture2D(Width*3,Height*3,TextureFormat.RGB24,false);
        atlas.hideFlags=HideFlags.HideAndDontSave;
        void Capture(int index,Vector3 position,Vector3 look)
        {
            var target=RenderTexture.GetTemporary(Width,Height,24);
            var camera=new GameObject("Security camera").AddComponent<Camera>();
            camera.enabled=false;
            camera.fieldOfView=58;
            camera.transform.position=position;
            camera.transform.LookAt(look);
            camera.targetTexture=target;
            camera.Render();
            RenderTexture.active=target;
            atlas.ReadPixels(new Rect(0,0,Width,Height),index%3*Width,(2-index/3)*Height);
            RenderTexture.active=previous;
            Object.DestroyImmediate(camera.gameObject);
            RenderTexture.ReleaseTemporary(target);
        }
        try
        {
            ShaderUtil.allowAsyncCompilation=false;
            EditorSceneManager.OpenScene("Assets/Lab/Relay07.unity");
            Capture(0,new(-4,5.8f,2),new(1,1,10));
            Capture(1,new(-2,4.5f,60),new(1,.2f,68));
            Capture(6,new(-6,6,16.4f),new(.9f,.6f,23.5f));
            Capture(8,new(2,3.8f,94),new(0,2,105));
            EditorSceneManager.OpenScene("Assets/Scenes/Owen/IntroSequence.unity");
            Capture(2,new(-1.1f,2.8f,9),new(0,1,17));
            EditorSceneManager.OpenScene("Assets/Scenes/Will/Level1.unity");
            Capture(3,new(3,2.8f,-29),new(-1,-1,-39));
            EditorSceneManager.OpenScene("Assets/Scenes/Owen/Level2.unity");
            Capture(4,new(27,4.8f,33),new(24,1,44));
            EditorSceneManager.OpenScene("Assets/Scenes/Anthony/Level3.unity");
            Capture(5,new(-1,3.4f,8),new(0,1,16));
            EditorSceneManager.OpenScene("Assets/Scenes/Owen/MainMenu.unity");
            Capture(7,new(-1,2.18f,6.8f),new(.1f,1.45f,9.4f));
            atlas.Apply();
            File.WriteAllBytes(Path,atlas.EncodeToPNG());
            AssetDatabase.ImportAsset(Path);
        }
        finally
        {
            Object.DestroyImmediate(atlas);
            RenderTexture.active=previous;
            if(setup.Length>0) EditorSceneManager.RestoreSceneManagerSetup(setup);
        }
    }
}
