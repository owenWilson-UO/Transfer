using UnityEngine;
using UnityEngine.SceneManagement;

public class SceneLoader : MonoBehaviour
{
    [SerializeField] PlayerUpgradeData playerUpgradeData;
    private void LoadSceneByName(string sceneName)
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(sceneName, LoadSceneMode.Single);
    }

    public void LoadMainMenu()
    {
        LoadSceneByName("MainMenu");
    }

    public void LoadRelay() => LoadSceneByName("Relay07");

    public void LoadTutorial()
    {
        Time.timeScale = 1f;
        if (playerUpgradeData.maxSlowMotionDuration < 0f)
        {
            playerUpgradeData.maxSlowMotionDuration = 1f;
        }
        LoadSceneByName("IntroSequence");
    }

    // Loading a level never grants equipment. A direct visit to a later
    // stage provides the missing prerequisite at the lift.
    public void LoadLevel1() => LoadSceneByName("Level1");
    public void LoadLevel2() => LoadSceneByName("Level2");
    public void LoadLevel3() => LoadSceneByName("Level3");
}
