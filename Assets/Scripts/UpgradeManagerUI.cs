using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.EventSystems;
using static UnityEngine.InputSystem.InputAction;
using UnityEngine.SceneManagement;

public class UpgradeManagerUI : MonoBehaviour
{
    [SerializeField] PlayerUpgradeData upgradeData;
    [SerializeField] PlayerMovement playerMovement;
    [SerializeField] EndScreen endScreen;

    [SerializeField] GameObject retryPause;
    [Header("Canvas Groups")]
    [SerializeField] CanvasGroup playerCG;
    [SerializeField] CanvasGroup pauseCG;

    [Header("Pause")]
    [SerializeField] private Volume volume;
    private DepthOfField dof;

    [Header("KeyBinds")]
    [SerializeField] InputActionReference upgradeMenuButton;
    [SerializeField] InputActionReference pauseButton;

    public bool isOpen { private set; get; }
    public bool isPaused { private set; get; }
    public bool canOpen = true;
    WristDisplay display;
    bool keyboard;
    public enum Ability { Slow, Transfer, Psylink, Ignition }

    private void OnEnable()
    {
        upgradeMenuButton.action.started += OnUpgradePress;
        upgradeMenuButton.action.Enable();

        pauseButton.action.started += OnPausePress;
        pauseButton.action.Enable();
    }

    private void OnDisable()
    {
        upgradeMenuButton.action.started -= OnUpgradePress;
        upgradeMenuButton.action.Disable();

        pauseButton.action.started -= OnPausePress;
        pauseButton.action.Disable();
    }

    bool CanShow => display && canOpen && (!endScreen || !endScreen.levelComplete)
                    && !playerMovement.isInSlowMotion;

    void OnUpgradePress(CallbackContext ctx)
    {
        if (isOpen) { CloseUpgrades(); return; }
        if (!CanShow || isPaused || (upgradeData.maxSlowMotionDuration <= 0 &&
            upgradeData.maxTransferAmount <= 0 && upgradeData.maxPsylinkAmount <= 0 &&
            upgradeData.maxIgnitionAmount <= 0)) return;
        isOpen = true;
        SetTerminal(true, ctx.control.device is Keyboard);
    }

    public void CloseUpgrades()
    {
        if (!isOpen) return;
        isOpen = false;
        SetTerminal(false, keyboard);
    }

    void OnPausePress(CallbackContext ctx) => TogglePause(ctx.control.device is Keyboard);
    public void Resume() { if (isPaused) TogglePause(true); }

    public void TogglePause(bool useKeyboard)
    {
        if (isOpen || (!isPaused && !CanShow)) return;
        isPaused = !isPaused;
        SetTerminal(isPaused, useKeyboard);
    }

    void SetTerminal(bool visible, bool useKeyboard)
    {
        EventSystem.current.SetSelectedGameObject(null);
        playerCG.alpha = visible ? 0 : 1;
        Time.timeScale = visible ? 0 : 1;
        pauseCG.blocksRaycasts = visible;
        pauseCG.interactable = visible;
        if (dof != null) dof.focalLength.value = 0f;
        display.SetOpen(visible, isOpen);
        InputMode(visible && useKeyboard);
    }

    void InputMode(bool useKeyboard)
    {
        keyboard = useKeyboard;
        Cursor.lockState = keyboard ? CursorLockMode.None : CursorLockMode.Locked;
        Cursor.visible = keyboard;
        if (!keyboard && (isPaused || isOpen))
            EventSystem.current.SetSelectedGameObject(
                (isOpen ? display.FirstUpgrade : display.ResumeKey).gameObject);
    }

    void Start()
    {
        // Retire the prefab's full-screen overlay. Both pages now live on the
        // wrist canvas, sharing its raycaster, projection and arm animation.
        GetComponent<Animator>().enabled = false;
        foreach (Transform child in transform) child.gameObject.SetActive(false);
        var legacy = GetComponent<CanvasGroup>();
        legacy.alpha = 0;
        legacy.blocksRaycasts = legacy.interactable = false;
        pauseCG.alpha = 0;
        pauseCG.interactable = pauseCG.blocksRaycasts = false;
        display = gameObject.AddComponent<WristDisplay>();
        display.Build(this, playerMovement, upgradeData, playerCG, pauseCG);
        if (volume != null && volume.profile.TryGet(out dof))
            dof.focalLength.overrideState = true;
    }

    void Update()
    {
        if (!isPaused && !isOpen) return;
        var mouse = Mouse.current;
        bool mouseOrKeys = Keyboard.current?.anyKey.wasPressedThisFrame == true ||
            (mouse != null && (mouse.leftButton.wasPressedThisFrame ||
              mouse.rightButton.wasPressedThisFrame || mouse.middleButton.wasPressedThisFrame ||
              mouse.delta.ReadValue() != Vector2.zero));
        if (!keyboard && mouseOrKeys) InputMode(true);
        else if (keyboard && !mouseOrKeys && Gamepad.current is Gamepad pad &&
            (pad.leftStick.ReadValue().sqrMagnitude > .25f || pad.dpad.ReadValue().sqrMagnitude > .25f ||
             pad.buttonSouth.wasPressedThisFrame || pad.buttonEast.wasPressedThisFrame))
            InputMode(false);
    }

    public int Tier(Ability ability) => ability switch
    {
        Ability.Slow => Mathf.RoundToInt(upgradeData.maxSlowMotionDuration),
        Ability.Transfer => upgradeData.maxTransferAmount,
        Ability.Psylink => upgradeData.maxPsylinkAmount,
        Ability.Ignition => upgradeData.maxIgnitionAmount,
        _ => 0
    };

    static int floorCount;
    public static int Cost(int tier)
    {
        if(floorCount==0) floorCount=CampaignFloors.Count;
        return CampaignFloors.Price(tier,floorCount);
    }

    public bool Install(Ability ability, int tier)
    {
        if (!isOpen || tier < 2 || tier > 3 || Tier(ability) != tier - 1 ||
            upgradeData.batteries < Cost(tier)) return false;
        switch (ability)
        {
            case Ability.Slow: upgradeData.maxSlowMotionDuration = tier; break;
            case Ability.Transfer: upgradeData.maxTransferAmount = tier; break;
            case Ability.Psylink: upgradeData.maxPsylinkAmount = tier; break;
            case Ability.Ignition: upgradeData.maxIgnitionAmount = tier; break;
            default: return false;
        }
        upgradeData.batteries -= Cost(tier);
        display.RefreshUpgrades();
        return true;
    }

    // Preserve the original prefab's serialized UnityEvent entry points.
    public void OnSlowMotionTier2Press() => Install(Ability.Slow, 2);
    public void OnSlowMotionTier3Press() => Install(Ability.Slow, 3);
    public void OnTransferTier2Press() => Install(Ability.Transfer, 2);
    public void OnTransferTier3Press() => Install(Ability.Transfer, 3);
    public void OnPsylinkTier2Press() => Install(Ability.Psylink, 2);
    public void OnPsylinkTier3Press() => Install(Ability.Psylink, 3);
    public void OnIgnitionTier2Press() => Install(Ability.Ignition, 2);
    public void OnIgnitionTier3Press() => Install(Ability.Ignition, 3);

    public IEnumerator FadeUI(bool opening)
    {
        float t = 0f;
        float duration = 0.1f;

        float startAlphaPlayer = playerCG.alpha;
        float targetAlphaPlayer = opening ? 0f : 1f;

        while (t < duration)
        {
            t += Time.unscaledDeltaTime;
            float lerp = Mathf.Clamp01(t / duration);

            playerCG.alpha = Mathf.Lerp(startAlphaPlayer, targetAlphaPlayer, lerp);

            yield return null;
        }

        playerCG.alpha = targetAlphaPlayer;
        if (!opening) Time.timeScale = 1f;
    }

    public void GoToMainMenu()
    {
        Time.timeScale = 1;
        SceneManager.LoadScene("MainMenu", LoadSceneMode.Single);
    }
}
