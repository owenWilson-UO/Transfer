using System.Linq;
using System.IO;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using Object=UnityEngine.Object;

public static class RoomSurvey
{
    public static void Run()
    {
        foreach(var e in EditorBuildSettings.scenes.Where(x=>x.enabled).Skip(1).Take(4))
        {
            var s=EditorSceneManager.OpenScene(e.path);
            Physics.SyncTransforms();
            using var log=new StreamWriter("Logs/"+s.name+".tsv");
            foreach(var c in Object.FindObjectsByType<Collider>())
            {
                var b=c.bounds;
                log.WriteLine($"{c.name}\t{c.transform.parent?.name}\t{(c.isTrigger?1:0)}\t{b.center.x:F2}\t{b.center.y:F2}\t{b.center.z:F2}\t{b.size.x:F2}\t{b.size.y:F2}\t{b.size.z:F2}\t{c.tag}\t{string.Join(",",c.GetComponents<MonoBehaviour>().Select(m=>m?.GetType().Name))}");
            }
            File.WriteAllLines("Logs/"+s.name+"-mats.txt",Object.FindObjectsByType<MeshRenderer>().Where(r=>r.sharedMaterial).GroupBy(r=>r.sharedMaterial).OrderByDescending(g=>g.Count()).Select(g=>$"{g.Count()} {g.Key.name} {g.First().name}"));
            var ui=Object.FindAnyObjectByType<UpgradeManagerUI>();
            foreach(var field in new[]{"pauseCG","playerCG"})
            {
                var group=(CanvasGroup)new SerializedObject(ui).FindProperty(field).objectReferenceValue;
                File.WriteAllLines("Logs/"+s.name+field+".txt",group.GetComponentsInChildren<RectTransform>(true).Select(r=>$"{r.name} ({r.parent.name}) {r.GetComponent<TMPro.TMP_Text>()?.text} {r.GetComponent<UnityEngine.UI.Button>()?.onClick.GetPersistentEventCount()}"));
            }
        }
    }
}
