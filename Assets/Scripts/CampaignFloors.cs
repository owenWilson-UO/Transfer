using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

// IntroSequence is B1. Only numbered campaign scenes participate in the
// battery budget and lift route. Practice and the menu never award cells.
public static class CampaignFloors
{
    public static int Number(string scene)
    {
        if(scene=="IntroSequence") return 0;
        return scene.StartsWith("Level") && int.TryParse(scene.Substring(5),out int n) && n>0?n:-1;
    }
    public static int Count
    {
        get
        {
            int floors=0;
            for(int i=0;i<SceneManager.sceneCountInBuildSettings;i++)
                if(Number(Path.GetFileNameWithoutExtension(SceneUtility.GetScenePathByBuildIndex(i)))>=0) floors++;
            return floors;
        }
    }
    public static int Price(int tier,int floors)
    {
        // Divide the three medals per floor over four branches. Later
        // floors leave some slack for players missing a few gold times.
        int budget=Mathf.Max(3,Mathf.FloorToInt(floors*.68f));
        int second=Mathf.RoundToInt(budget*.4f);
        return tier==2?second:tier==3?budget-second:0;
    }
    public static int Credit(PlayerUpgradeData data,int floor,int achieved)
    {
        if(floor<0) return 0;
        var key=(LevelName)floor;
        data.batteriesCollectedByLevel.TryGetValue(key,out int previous);
        int gained=Mathf.Max(0,Mathf.Clamp(achieved,0,3)-previous);
        data.batteriesCollectedByLevel[key]=previous+gained;
        data.batteries+=gained;
        return gained;
    }
}
