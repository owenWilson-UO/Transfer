using UnityEngine;
using System.Collections.Generic;
using UnityEngine.InputSystem;

public class AnimationStateController : MonoBehaviour
{
    private Animator animator;
    bool procedural;

    public void DriveArms()
    {
        procedural=true;
        var arms=GetComponent<Animator>();
        arms.cullingMode=AnimatorCullingMode.AlwaysAnimate;
        arms.SetBool("hasTransfer",true);
        arms.Play("FP_Idle",0,0);
    }
    [SerializeField] private PlayerMovement playerMovement;
    [SerializeField] private TransferThrowable tt;

    [Header("Knife Tilt")]
    [SerializeField] private Transform knifeTransform;
    [SerializeField] private Vector3 sprintTiltEuler = new Vector3(10f, 0f, 0f);
    [SerializeField] private float tiltSpeed = 8f;

    [Header("Sprint FOV")]
    [SerializeField] private Camera playerCamera;
    [SerializeField] private float baseFOV = 60f;
    [SerializeField] private float sprintFOV = 75f;
    [SerializeField] private float fovLerpSpeed = 6f;

    [Header("Slide‑Shrink Knife")]
    [SerializeField] private float scaleLerpSpeed = 8f;
    [SerializeField] private ParticleSystem lightning;   // assign your lightning VFX here
    private AudioSource lightningAudio;

    [Header("Throwing")]
    [Tooltip("Must match your Animator Trigger parameter")]
    [SerializeField] private string windupTrigger = "FP_Windup";
    [SerializeField] private string throwTrigger  = "FP_Throw";

    [Header("Throwing")]
    [Tooltip("Must match your Animator Trigger parameter")]
    [SerializeField] private string windupLeftTrigger = "FP_WindupLeft";
    [SerializeField] private string throwLeftTrigger  = "FP_ThrowLeft";
    [SerializeField] private string psylinkThrowTrigger = "FP_PsylinkThrow";
    [SerializeField] private string psylinkHoverBool = "isPsylinkHovering";

    [Header("Inspect")]
    [SerializeField] InputActionReference inspectButton;
    

    private Quaternion _knifeRestRot;
    private Vector3    _knifeRestScale;
    private float      _currentTargetFOV;

    // track previous slide state
    private bool _wasSliding;

    // Arms and the inspect rig share this driver but expose different parameters.
    readonly HashSet<int> flags = new();
    readonly HashSet<int> triggers = new();

    void SetFlag(string name, bool value)
    {
        int id = Animator.StringToHash(name);
        if (flags.Contains(id)) animator.SetBool(id, value);
    }

    void Trigger(string name, bool reset = false)
    {
        int id = Animator.StringToHash(name);
        if (!triggers.Contains(id)) return;
        if (reset) animator.ResetTrigger(id);
        else animator.SetTrigger(id);
    }

    private void OnEnable()
    {
        if (inspectButton != null)
        {
            inspectButton.action.Enable();
        }
    }

    private void OnDisable()
    {
        if (inspectButton != null)
        {
            inspectButton.action.Disable();
        }
    }

    void Start()
    {
        animator = GetComponent<Animator>();
        foreach (var p in animator.parameters)
        {
            if (p.type == AnimatorControllerParameterType.Bool) flags.Add(p.nameHash);
            if (p.type == AnimatorControllerParameterType.Trigger) triggers.Add(p.nameHash);
        }

        if (!procedural && knifeTransform != null)
        {
            _knifeRestRot   = knifeTransform.localRotation;
            _knifeRestScale = knifeTransform.localScale;
        }

        if (playerCamera != null)
        {
            baseFOV = playerCamera.fieldOfView;
            _currentTargetFOV = baseFOV;
        }

        _wasSliding = false;
        if (lightning != null){
            lightning.Stop();
        }
        if (lightning != null){
            lightningAudio = lightning.GetComponent<AudioSource>();
        }
    }

    void Update()
    {
        // — ANIMATOR STATES —  
        SetFlag("hasTransfer",    procedural || tt.transferAmount > 0);
        SetFlag("isWalking",      playerMovement.verticalMovement ==  1);
        SetFlag("isBackWalking",  playerMovement.verticalMovement == -1);
        SetFlag("isRightWalking", playerMovement.horizontalMovement ==  1);
        SetFlag("isLeftWalking",  playerMovement.horizontalMovement == -1);
        SetFlag("isSprinting",    !procedural && playerMovement.isSprinting);
        SetFlag("isCrouching",    playerMovement.isCrouching);

        // — SLIDE STATE & LIGHTNING VFX (only if knife is active) —
        bool hasKnife   = knifeTransform != null && knifeTransform.gameObject.activeSelf;
        bool vfxSliding = !tt.Motion && playerMovement.isSliding && hasKnife;

        // still drive the raw “isSliding” animator param
        SetFlag("isSliding", !procedural && playerMovement.isSliding);

        // play/stop lightning based on vfxSliding (not raw sliding)
        if (vfxSliding && !_wasSliding && !tt.isPreparingThrow)
        {
            lightning?.Play();
            if (lightningAudio != null){
                lightningAudio.pitch = Random.Range(0.9f, 1.1f);
                lightningAudio.Play();
            }
        }
        else if (!vfxSliding && _wasSliding)
            lightning?.Stop();

        // remember for next frame
        _wasSliding = vfxSliding;

        // — KNIFE TILT WHEN SPRINTING —
        if (!procedural && knifeTransform != null)
        {
            Quaternion targetRot = playerMovement.isSprinting
                ? _knifeRestRot * Quaternion.Euler(sprintTiltEuler)
                : _knifeRestRot;

            knifeTransform.localRotation = Quaternion.Slerp(
                knifeTransform.localRotation,
                targetRot,
                Time.deltaTime * tiltSpeed
            );
        }

        // — SLIDE‑SHRINK SCALE (unaffected) —
        if (!procedural && knifeTransform != null)
        {
            Vector3 targetScale = playerMovement.isSliding && !tt.isPreparingThrow
                ? Vector3.zero
                : _knifeRestScale;

            knifeTransform.localScale = Vector3.Lerp(
                knifeTransform.localScale,
                targetScale,
                Time.deltaTime * scaleLerpSpeed
            );
        }

        // — FOV BLEND ON SPRINT —
        if (playerCamera != null && !procedural)
        {
            _currentTargetFOV = playerMovement.isSprinting
                ? sprintFOV
                : baseFOV;

            playerCamera.fieldOfView = Mathf.Lerp(
                playerCamera.fieldOfView,
                _currentTargetFOV,
                Time.deltaTime * fovLerpSpeed
            );
        }

        if (inspectButton != null && inspectButton.action.triggered && tt.transferAmount > 0 && !tt.isPreparingThrow)
        {
            if (!tt.HasActiveTransfer)
            {
                if(tt.Motion) tt.Motion.CheckGlove();
                else Trigger("Inspect");
            }
        }
    }
    
    public void PlayThrowAnim()
    {
        Trigger(throwTrigger);
    }

    public void PlayPsylinkWindup(bool hovering)
    {
        SetFlag(psylinkHoverBool, hovering);
    }
    public void PlayPsylinkThrow()
    {
       Trigger(psylinkThrowTrigger);
    }

    public void PlayWindup() {
        if (procedural)
        {
            Trigger("Inspect",true);
            if (animator.GetCurrentAnimatorStateInfo(0).IsName("FP_Inspect"))
                animator.CrossFadeInFixedTime("FP_Idle",.09f);
            return;
        }
        Trigger("Inspect", true);
        Trigger(windupTrigger);
    }
    public void PlayLeftWindup() { if (!procedural) Trigger(windupLeftTrigger); }
    public void PlayThrow() 
    {
        Trigger("Inspect", true);
        Trigger(throwTrigger);
        Trigger(windupTrigger, true);
    }  
    public void PlayThrowLeft() 
    { 
        Trigger(throwLeftTrigger);
        Trigger(windupLeftTrigger, true);
    }  
}
