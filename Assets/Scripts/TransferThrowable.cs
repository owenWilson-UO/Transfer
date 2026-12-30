using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;
using LensDistortion = UnityEngine.Rendering.Universal.LensDistortion;

public class TransferThrowable : MonoBehaviour
{
    [Header("References")]
    public Transform cam;
    public Transform attackPoint;
    public GameObject objectToThrow;
    public UpgradeManagerUI upgradeManagerUI;
    public ParticleSystem teleport;                   // your VFX
    public ParticleSystem lightning;

    [Tooltip("The knife model in the player's hand")]
    [SerializeField] private GameObject handKnife;

    [Header("Throwing")]
    public KeyCode throwKey = KeyCode.Mouse1;
    [SerializeField] InputActionReference throwButton;
    public float throwForce;
    public float throwUpwardForce;

    [Header("Player")]
    [SerializeField] private PlayerUpgradeData upgradeData;
    public int transferAmount { get; set; }

    [Header("Print-In Animation")]
    [Tooltip("How long the print-in takes")]
    [SerializeField] private float spawnDuration = 0.3f;

    [Header("Animation")]
    [SerializeField] private AnimationStateController rightAnimController;
    [SerializeField] private AnimationStateController transferAnimController;
    [SerializeField] private AnimationStateController leftAnimController;

    [SerializeField] private Animator transferAnimator;

    [Header("Teleport Lens Warp")]
    [SerializeField] private Volume volume;
    private LensDistortion warp;
    [SerializeField] private float warpDuration;
    [SerializeField, Range(0,1.2f)] float warpStrength=1;
    [SerializeField, Range(0,2)] float sparkGlow=1;

    [Header("Crosshair")]
    [SerializeField] private RawImage outerCrossHair;
    [SerializeField] private RawImage transferCrosshair;

    private bool readyToThrow;
    public bool isPreparingThrow { get; private set; }
    private Rigidbody rb;
    private PlayerMovement playerMovement;
    
    // cache the knife’s “ready” scale
    private Vector3 _knifeRestScale;
    private Coroutine _printCoroutine;
    TransferWarp wake;
    public bool Warping=>wake?.Active==true;
    public float WarpDistortion=>wake?.Distortion??0;

    private ThrowableDetection activeTransfer;
    private CapsuleCollider playerCapsule;
    public bool HasActiveTransfer => activeTransfer != null;

    public bool TransferLockout { get; private set; } = false;
    private void OnEnable()
    {
        throwButton.action.started += OnThrowStarted;
        throwButton.action.canceled += OnThrowEnded;
        throwButton.action.Enable();
    }

    private void OnDisable()
    {
        wake?.Clear();
        if(teleport) teleport.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
        isPreparingThrow=false;
        if(gripModel) gripModel.SetActive(false);
        throwButton.action.started -= OnThrowStarted;
        throwButton.action.canceled -= OnThrowEnded;
        throwButton.action.Disable();
    }

    void OnDestroy()=>wake?.Dispose();

    private void OnThrowStarted(InputAction.CallbackContext ctx)
    {

        if (TransferLockout || upgradeManagerUI.isOpen || upgradeManagerUI.isPaused) return;
        if (activeTransfer != null)
        {
            activeTransfer.ResolveFlight();
            TeleportToTransfer(activeTransfer, activeTransfer.targetHit);
            return;
        }

        if (readyToThrow && transferAmount > 0)
        {
            isPreparingThrow = true;
            rightAnimController.PlayWindup();
            if(!Motion)
            {
                transferAnimController.PlayWindup();
                leftAnimController.PlayWindup();
            }
        }
    }

    private void OnThrowEnded(InputAction.CallbackContext ctx)
    {
        if (TransferLockout || upgradeManagerUI.isPaused || upgradeManagerUI.isOpen)
        {
            isPreparingThrow=false;
            return;
        }

        if (isPreparingThrow)
        {
            isPreparingThrow = false;
            LaunchTransfer();
        }
    }

    public FirstPersonMotion Motion { get; private set; }
    GameObject gripModel;
    public Transform GripModel => gripModel?gripModel.transform:null;
    public bool VisibleBlade => gripModel && gripModel.activeInHierarchy;
    public bool Available => isActiveAndEnabled && upgradeData.maxTransferAmount>0 &&
        transferAmount>0 && readyToThrow && !TransferLockout && !activeTransfer;
    public void CancelPreparation()=>isPreparingThrow=false;
    void LateUpdate()
    {
        wake?.Tick();
        if (!gripModel) return;
        if(!Available || upgradeManagerUI.isOpen || upgradeManagerUI.isPaused) CancelPreparation();
        bool show=(isPreparingThrow || (Motion && Motion.Inspecting)) && Available;
        if(gripModel.activeSelf!=show) gripModel.SetActive(show);
    }

    void Start()
    {
        rb = GetComponent<Rigidbody>();
        LabTool.FitArms(transform.parent);

        playerCapsule = GetComponentInChildren<CapsuleCollider>();
        playerMovement = GetComponent<PlayerMovement>();
        readyToThrow = true;
        LabStation.Prepare(this,upgradeData);
        isPreparingThrow = false;
        transferAmount = upgradeData.maxTransferAmount;
        if (handKnife != null)
        {
            gripModel=LabTool.FitTransferGrip(handKnife);
            _knifeRestScale = handKnife.transform.localScale;
            handKnife.SetActive(transferAmount > 0);
            if(gripModel) gripModel.SetActive(false);
        }

        if (rightAnimController == null)
            rightAnimController = GetComponent<AnimationStateController>();
        if (leftAnimController == null)
            leftAnimController = GetComponent<AnimationStateController>();

        var motion=gameObject.AddComponent<FirstPersonMotion>();
        if(motion.Bind(this,rightAnimController,leftAnimController)) Motion=motion;
        else { motion.enabled=false; Destroy(motion); }

        if (volume != null && volume.profile.TryGet(out warp))
        {
            warp.intensity.overrideState = true;
            warp.center.overrideState = true;
            warp.scale.overrideState = true;
        }
        if(cam && cam.TryGetComponent<Camera>(out var lens)) wake=new TransferWarp(lens,warp);
    }

    void Update()
    {
        if (upgradeManagerUI.isOpen || upgradeManagerUI.isPaused)
            return;

        if(activeTransfer) activeTransfer.ResolveFlight();
        ChangeCrosshair();
        
        if (!readyToThrow && activeTransfer == null)
        {
            // Lost, expired or destroyed by a hazard. Return control to the player.
            ResetThrow();
        }
        else if (activeTransfer != null && activeTransfer.targetHit && !TransferLockout)
        {
            TeleportToTransfer(activeTransfer, true);
        }
    }

    private void LaunchTransfer()
    {
        if(transferAmount<=0 || upgradeData.maxTransferAmount<=0 || TransferLockout || activeTransfer) return;
        Ray centerRay = cam.GetComponent<Camera>().ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
        Vector3 forceDir = centerRay.direction;
        Vector3 spawnPos = centerRay.GetPoint(0.5f);
        if (!KnifePhysics.CanLaunch(rb, spawnPos, objectToThrow)) return;

        Vector3 impulse=forceDir * throwForce + transform.up * throwUpwardForce;
        if(Motion) Motion.Release(true,spawnPos,impulse/objectToThrow.GetComponent<Rigidbody>().mass);
        else
        {
            rightAnimController.PlayThrow();
            leftAnimController.PlayThrow();
        }
        readyToThrow = false;
        // The fitted mesh can live on the animation root outside handKnife.
        // Hide it in the same call that hands its pose to the projectile.
        if(gripModel) gripModel.SetActive(false);
        handKnife?.SetActive(false);
        Quaternion rot = Quaternion.LookRotation(forceDir, Vector3.up);

        // 5) Instantiate and launch
        var proj = Instantiate(objectToThrow, spawnPos, rot);
        activeTransfer = proj.GetComponent<ThrowableDetection>();
        if(Motion && gripModel) activeTransfer.LeaveHand(gripModel.transform,Motion,true);
        var projRb = KnifePhysics.Prepare(proj, rb);
        activeTransfer.TrackFlight(rb);
        Destroy(proj, 10f);
        projRb.AddForce(impulse, ForceMode.Impulse);
        LabFoley.Emit(LabFoley.Cue.Arc);
    }

    private void ChangeCrosshair()
    {
        if (isPreparingThrow)
        {
            outerCrossHair.color = new(outerCrossHair.color.r, outerCrossHair.color.g, outerCrossHair.color.b, 0f);

            transferCrosshair.color = new(transferCrosshair.color.r, transferCrosshair.color.g, transferCrosshair.color.b, 1f);
        }
        else
        {
            outerCrossHair.color = new(outerCrossHair.color.r, outerCrossHair.color.g, outerCrossHair.color.b, 1f);

            transferCrosshair.color = new(transferCrosshair.color.r, transferCrosshair.color.g, transferCrosshair.color.b, 0f);
        }
    }

    private void TeleportToTransfer(ThrowableDetection td, bool keepPlayerMomentum = false)
    {
        if (td == null)
        {
            return;
        }

        if (!KnifePhysics.TryGetLanding(playerCapsule, td, out Vector3 destination))
        {
            Destroy(td.gameObject);
            ResetThrow();
            return;
        }

        Vector3 playerLinearVelocity = rb.linearVelocity;
        Vector3 playerAngularVelocity = rb.angularVelocity;
        AbilityFX.Burst(AbilityFX.Effect.Arrival, rb.position, Vector3.up, .91f, .24f);
        rb.isKinematic = true;
        GetComponent<WallRun>()?.LeaveWall();
        rb.position = destination;
        AbilityFX.Burst(AbilityFX.Effect.Arrival, destination-Vector3.up*.37f, Vector3.up, 1.27f, .29f);

        // play VFX
        if(teleport)
        {
            teleport.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            teleport.Play();
        }
        wake?.Play(warpDuration,warpStrength,sparkGlow);

        LabFoley.Emit(LabFoley.Cue.Shift);

        // restore physics & momentum
        playerMovement.gravityMultiplier = 0f;
        rb.isKinematic = false;
        rb.linearVelocity = keepPlayerMomentum ? playerLinearVelocity : td.rb.linearVelocity * 1.25f;
        rb.angularVelocity = keepPlayerMomentum ? playerAngularVelocity : td.rb.angularVelocity * 1.25f;

        Destroy(td.gameObject);
        ResetThrow();
    }

    private void ResetThrow()
    {
        activeTransfer = null;
        transferAmount = Mathf.Max(0, transferAmount - 1);
        readyToThrow = true;

        if (transferAmount > 0)
            SpawnHandKnife();
    }

    public void SpawnHandKnife()
    {
        if (transferAmount<=0 || upgradeData.maxTransferAmount<=0 || handKnife == null || handKnife.activeSelf)
            return;

        handKnife.SetActive(true);
        if(Motion) return;

        if (_printCoroutine != null)
            StopCoroutine(_printCoroutine);

        var t = handKnife.transform;
        t.localScale = new Vector3(_knifeRestScale.x, 0f, _knifeRestScale.z);
        _printCoroutine = StartCoroutine(PrintCoroutine());
    }

    private IEnumerator PrintCoroutine()
    {
        transferAnimator.ResetTrigger("Inspect");
        transferAnimator.ResetTrigger("FP_Windup");

        float elapsed = 0f;
        Transform t = handKnife.transform;
        lightning.Play();

        while (elapsed < spawnDuration)
        {
            elapsed += Time.deltaTime;
            float p = Mathf.SmoothStep(0f, 1f, elapsed / spawnDuration);
            t.localScale = new Vector3(
                _knifeRestScale.x,
                Mathf.Lerp(0f, _knifeRestScale.y, p),
                _knifeRestScale.z
            );
            transferAnimator.ResetTrigger("Inspect");
            transferAnimator.ResetTrigger("FP_Windup");
            yield return null;
        }

        // ensure exact final scale
        t.localScale = _knifeRestScale;
        lightning.Stop();
        transferAnimator.ResetTrigger("Inspect");
        transferAnimator.ResetTrigger("FP_Windup");
        _printCoroutine = null;
    }

    public void SetTransfferLockout(bool b)
    {
        if (b)
        {
            if (!Motion && isPreparingThrow)
            {
                rightAnimController.PlayThrowAnim();
                leftAnimController.PlayThrowAnim();
            }
            isPreparingThrow = false;

            handKnife.SetActive(false);
        }
        TransferLockout = b;
    }
}
