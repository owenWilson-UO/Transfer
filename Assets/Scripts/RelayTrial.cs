using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

// Practice uses a scene-local copy of the upgrade data and never grants batteries.
[DefaultExecutionOrder(-100)]
public sealed class RelayTrial : MonoBehaviour
{
    public PlayerUpgradeData loadout;
    public Rigidbody runner;
    public TextMeshProUGUI readout;
    public TextMeshProUGUI prompt;
    public Timer timer;
    public TransferThrowable transfer;
    const string BestKey = "RelayTrial.02.Best";
    const float StartZ = 5f, FinishZ = 101f;
    float best, split;
    bool started, finished, restarting;

    void Start()
    {
        Time.timeScale = 1;
        Time.fixedDeltaTime = .02f;
        loadout.maxTransferAmount = 0;
        loadout.maxIgnitionAmount = 0;
        loadout.maxPsylinkAmount = 0;
        best = PlayerPrefs.GetFloat(BestKey, 0);
    }

    public void Retry()
    {
        if (restarting) return;
        restarting = true;
        Time.timeScale = 1;
        Time.fixedDeltaTime = .02f;
        SceneManager.LoadScene(gameObject.scene.name);
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.M))
        {
            Time.timeScale = 1;
            Time.fixedDeltaTime = .02f;
            SceneManager.LoadScene("MainMenu");
            return;
        }
        Vector3 pos = runner.position;
        bool lost=pos.y < -3 || Mathf.Abs(pos.x) > 12 || pos.y > 10 || pos.z < -5 || pos.z > 110;
        if (Input.GetKeyDown(KeyCode.R) || lost)
        {
            if(lost && !restarting) TransferAudio.Current.SuitFailure();
            Retry();
            return;
        }
        if (!started && (pos.z >= StartZ || transfer.HasActiveTransfer))
        {
            started = true;
            timer.StartTimer();
        }
        if (started && pos.z >= 52 && split == 0) split = timer.currentTime;
        if (started && !finished && pos.z >= FinishZ)
        {
            finished = true;
            timer.StopTimer();
            bool record = best == 0 || timer.currentTime < best;
            if (record)
            {
                best = timer.currentTime;
                PlayerPrefs.SetFloat(BestKey, best);
                PlayerPrefs.Save();
            }
            prompt.text = (record ? "NEW BEST" : "RUN COMPLETE") + "     /     R  RETRY      ·      M  MENU";
        }
        if (!started)
            prompt.text = "RELAY   07     /     FIND TRANSFER    /    CROSS BLUE      ·      R  RETRY      ·      M  MENU";
        else if (!finished)
            prompt.text = split == 0 ? "01    /    BOTANY" : $"02    /    CRYOGENICS      ·      SPLIT  {split:0.00}";
        readout.text = best > 0 ? $"BEST    {best:0.00}" : "BEST    —";
    }
}
