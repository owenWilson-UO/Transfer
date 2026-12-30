using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class DeathHandler : MonoBehaviour
{
    private Image fadeImage;
    [SerializeField] private float fadeDuration = 1f;
    [SerializeField] LevelName levelName;
    [SerializeField] private AbilityPickup transferPickup;
    [SerializeField] private PsylinkAbilityPickup psylinkPickup;
    [SerializeField] PlayerUpgradeData playerUpgradeData;

    [Header("Respawn Checkpoint")]
    [SerializeField] private bool checkpointReached;
    [SerializeField] private Transform respawnPoint;

    private UpgradeManagerUI upgradeManagerUI;
    private EndScreen endScreen;

    private void Start()
    {
        fadeImage = GameObject.Find("playerFade").GetComponent<Image>();
        upgradeManagerUI = FindAnyObjectByType<UpgradeManagerUI>();
        endScreen = FindAnyObjectByType<EndScreen>();
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player") || other.CompareTag("Transfer"))
        {
            if (!checkpointReached)
            {
                ResetAbilities();
            }
            StartCoroutine(FadeToBlack(fadeDuration));
        }
    }

    public IEnumerator FadeToBlack(float fadeDuration)
    {
        var hands=FindAnyObjectByType<FirstPersonMotion>();
        if(hands) hands.CancelHands();
        Color color = fadeImage.color;
        float time = 0f;

        while (time < fadeDuration)
        {
            time += Time.unscaledDeltaTime;
            color.a = Mathf.Clamp01(time / fadeDuration);
            fadeImage.color = color;
            yield return null;
        }

        color.a = 1f;
        fadeImage.color = color;
        Time.timeScale = 1f;

        if (checkpointReached)
        {
            PlayerMovement p = FindAnyObjectByType<PlayerMovement>();
            Rigidbody rb = p.GetComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.position = respawnPoint.position;
            rb.isKinematic = false;

            time = 0f;

            while (time < fadeDuration)
            {
                time += Time.unscaledDeltaTime;
                color.a = 1f - Mathf.Clamp01(time / fadeDuration);
                fadeImage.color = color;
                yield return null;
            }

            color.a = 0f;
            fadeImage.color = color;
            Time.timeScale = 1f;

        }
        else
        {
            SceneManager.LoadScene(SceneManager.GetActiveScene().name, LoadSceneMode.Single);
        }
    }

    public void Reload()
    {
        if (!endScreen.levelComplete)
        {
            ResetAbilities();
        }
        StartCoroutine(FadeToBlack(0f));
    } 

    private void ResetAbilities()
    {
        if (levelName == LevelName.Tutorial && transferPickup && transferPickup.firstTimeGrabbed && playerUpgradeData.maxTransferAmount == 1)
        {
            playerUpgradeData.maxTransferAmount = 0;
        }

        if (levelName == LevelName.Level2 && psylinkPickup && psylinkPickup.firstTimeGrabbed && playerUpgradeData.maxPsylinkAmount == 1)
        {
            playerUpgradeData.maxPsylinkAmount = 0;
        }
        upgradeManagerUI.canOpen = false;
    }
}
