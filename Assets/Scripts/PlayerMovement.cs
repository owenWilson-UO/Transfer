using System.Collections;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.UI;

public class PlayerMovement : MonoBehaviour
{
    [SerializeField] Transform orientation;
    [SerializeField] PlayerUpgradeData upgradeData;
    [SerializeField] UpgradeManagerUI upgradeManagerUI;

    [Header("Movement")]
    public float moveSpeed = 6f;
    public float moveMultiplier = 5f;
    public float airMultiplier = 0.4f;

    [Header("Sprinting")]
    [SerializeField] float crouchSpeed = 2f;
    [SerializeField] float walkSpeed = 4f;
    [SerializeField] float sprintSpeed = 8f;
    [SerializeField] float wallRunSpeed = 8f;
    [SerializeField] float acceleration = 12f;

    [Header("Crouching")]
    [SerializeField] float crouchTransitionSpeed = 3f;
    [SerializeField] float standingheight = 2f;
    [SerializeField] float crouchHeight = 1f;
    float currentHeight;
    internal float Compression=>Mathf.InverseLerp(standingheight,crouchHeight,currentHeight);
    readonly Collider[] clearance=new Collider[12];

    [Header("Sliding")]
    [SerializeField] private float slideForce = 8f;  
    [SerializeField] private float slideTime = 0.75f;
    [SerializeField] private float slideDrag = 1f;
    private float slideTimer;

    [Header("Jumping")]
    public float jumpForce = 12f;

    [Header("Keybinds")]
    [SerializeField] public InputActionReference jumpButton;
    [SerializeField] public InputActionReference sprintButton;
    [SerializeField] public InputActionReference crouchButton;
    [SerializeField] public InputActionReference slowMotionButton;

    [Header("Drag")]
    [SerializeField] float groundDrag = 6f;
    [SerializeField] float airDrag = 2f;

    //multiple properties here have private sets but public gets. This is because I need a reference to those properties in 
    //other scripts but I don't want those other scripts to able to modify those properties

    public float horizontalMovement {  get; private set; }
    public float verticalMovement { get; private set; }
    public float gravityMultiplier = 0f;

    [Header("Ground Detection")]
    [SerializeField] LayerMask groundMask;
    [SerializeField] Transform groundChekPosition;
    public bool isGrounded { get; private set; }
    public bool isCrouching { get; private set; }
    public bool isSprinting { get; private set; }
    public bool crouchButtonPressedIn { get; private set; }
    public bool isSliding { get; private set; }
    public float groundDistance = 0.01f;

    [Header("Slow Motion")]
    [SerializeField] float targetTimeScale = 0.2f;
    [SerializeField] float easeDuration = 0.25f;
    [SerializeField] Material slowMotionMaterial;
    [SerializeField] float vignettePowerStart;
    [SerializeField] float vignettePowerDuringSloMotion;
    [SerializeField, Range(0,1)] float timeEchoStrength = 1f;
    [SerializeField, Range(0,1)] float soundDissipation = 1f;
    SlowMotionFX slowEffects;
    [SerializeField] Image slowMoFillImage;
    public float SlowCharge => slowMoFillImage.fillAmount;
    [SerializeField] Image slowMoHighlightImage;
    public bool isInSlowMotion { get; private set; }
    public bool slowMotionCoolingDown { get; private set; }
    private float slowMotionDurationUsed;
    private Coroutine slowMoCoroutine;
    private Coroutine slowMoTimerCoroutine;
    private Coroutine slowMoCoolDownCoroutine;

    [Header("Fade In")]
    [SerializeField] private Image fadeImage;
    [SerializeField] private float fadeDuration;

    LabFoley foley;

    Vector3 moveDir;
    Rigidbody rb;
    WallRun wr;
    CapsuleCollider capsule;
    Vector3 standingCenter;
    bool standRequested,induction;
    public float EyeDrop => Mathf.Max(0,standingheight-currentHeight)*.72f;

    private Transform currentPlatform;
    private Vector3 lastPlatformPosition;


    private void OnEnable()
    {
        jumpButton.action.Enable();
        sprintButton.action.Enable();

        crouchButton.action.Enable();

        slowMotionButton.action.Enable();
    }

    private void OnDisable()
    {
        jumpButton.action.Disable();
        sprintButton.action.Disable();

        crouchButtonPressedIn = false;
        crouchButton.action.Disable();

        slowMotionButton.action.Disable();
        if (slowEffects) slowEffects.SetDepth(0,0,0);
    }

    private void Start()
    {
        foley=gameObject.AddComponent<LabFoley>();
        if (TryGetComponent<TransferThrowable>(out var transfer) && transfer.cam)
            slowEffects = transfer.cam.gameObject.AddComponent<SlowMotionFX>();
        rb = GetComponent<Rigidbody>();
        wr = GetComponent<WallRun>();
        capsule = rb.GetComponentInChildren<CapsuleCollider>();

        rb.freezeRotation = true;
        rb.useGravity = true;
        isCrouching = false;

        induction=gameObject.scene.name=="IntroSequence";
        standingCenter=capsule.center;
        currentHeight = standingheight;
        slideTimer = 0f;

        slowMotionDurationUsed = 0f;

        StartCoroutine(FadeFromBlack());
    }

    private void Update()
    {
        if (upgradeManagerUI.isPaused || upgradeManagerUI.isOpen || Time.deltaTime<=0) return;
        if(induction && rb.position.z>InductionRoute.Start && rb.position.z<InductionRoute.Exit &&
           rb.position.y< -1.15f && rb.position.y> -10)
        {
            // Retry this obstacle immediately. The course timer keeps running.
            TransferAudio.Current.SuitFailure();
            float z=rb.position.z;
            wr.LeaveWall();
            rb.linearVelocity=Vector3.zero;
            rb.position=InductionRoute.Retry(z);
            isSliding=isCrouching=standRequested=false;
            slideTimer=gravityMultiplier=0;
        }
        // Several legacy landing tiles use Default. Check a foot-sized patch,
        // ignoring trigger volumes and near-vertical contacts along its rim.
        isGrounded=Physics.SphereCast(groundChekPosition.position+Vector3.up*.46f,.34f,
            Vector3.down,out var support,.12f+groundDistance,groundMask | 1,QueryTriggerInteraction.Ignore)
            && support.rigidbody!=rb && support.normal.y>.58f && rb.linearVelocity.y<2;
        crouchButtonPressedIn=crouchButton.action.IsPressed();
        MoveInput();
        bool sprintInput=sprintButton.action.IsPressed() && verticalMovement>0;

        //Logic for slowing down time. Since we use unity's physics for everything,
        //we can simply change the global Time.timeScale to slow down time.
        //We do this here using a Coroutine to avoid a snappy change in and out of slow motion
        if (upgradeData.maxSlowMotionDuration > 0f && slowMotionButton.action.triggered && (!slowMotionCoolingDown || isInSlowMotion) && !upgradeManagerUI.isOpen)
        {
            SlowMotion();
        }

        bool slideAtInput=isSliding;
        slideTimer=Mathf.Max(0,slideTimer-Time.deltaTime);
        if(isSliding && slideTimer<=.5f)
        {
            if(isGrounded && !jumpButton.action.triggered)
                LabFoley.Emit(LabFoley.Cue.Settle,.66f);
            isSliding=false;
            standRequested=true;
        }
        if(isGrounded && jumpButton.action.triggered)
        {
            bool launch=!isCrouching || slideAtInput;
            isSliding=false;
            standRequested=isCrouching;
            if(launch && (!isCrouching || CanStand())) Jump();
        }
        else if(isGrounded && crouchButton.action.triggered && !isSliding)
        {
            if(isCrouching) standRequested=!standRequested;
            else if(sprintInput && slideTimer<=0 && Vector3.Dot(rb.linearVelocity,orientation.forward)>3f)
            {
                isSliding=isCrouching=true;
                slideTimer=slideTime+.5f;
                moveDir=orientation.forward;
                rb.AddForce(moveDir*slideForce-Vector3.up,ForceMode.Impulse);
                LabFoley.Emit(LabFoley.Cue.Slide,.83f);
            }
            else isCrouching=true;
        }
        if(isCrouching && !isSliding && sprintInput && sprintButton.action.WasPressedThisFrame())
            standRequested=true;
        ControlCrouch(Time.deltaTime);
        ControlSpeed();
        ControlDrag();

        foley.Stride(isGrounded,isSprinting,isSliding,isCrouching,
            Mathf.Abs(horizontalMovement)>.01f || Mathf.Abs(verticalMovement)>.01f,
            isGrounded?support.collider:wr?wr.ContactCollider:null);

    }

    
    //Controls basic player movement
#if UNITY_EDITOR
    // Only a batch review can substitute the legacy horizontal/vertical axes.
    public static System.Func<Vector2> ReviewAxes;
#endif
    void MoveInput()
    {
        horizontalMovement = Input.GetAxisRaw("Horizontal");
        verticalMovement = Input.GetAxisRaw("Vertical");

#if UNITY_EDITOR
        if(Application.isBatchMode && ReviewAxes!=null)
        {
            Vector2 input=ReviewAxes();
            horizontalMovement=input.x;
            verticalMovement=input.y;
        }
#endif
        if(!isSliding)
            moveDir=orientation.forward*verticalMovement+orientation.right*horizontalMovement;
    }

    void Jump()
    {
        rb.linearVelocity = new Vector3 (rb.linearVelocity.x, 0, rb.linearVelocity.z);
        rb.AddForce(transform.up * jumpForce, ForceMode.Impulse);
        LabFoley.Emit(LabFoley.Cue.Takeoff,.81f);
    }

    public void SlowMotion()
    {
        LabFoley.Emit(isInSlowMotion?LabFoley.Cue.Release:LabFoley.Cue.Slow);
        if (!isInSlowMotion)
        {
            if (slowMoCoroutine != null) StopCoroutine(slowMoCoroutine);
            if (slowMoTimerCoroutine != null) StopCoroutine(slowMoTimerCoroutine);

            slowMoCoroutine = StartCoroutine(SmoothTimeScale(targetTimeScale));
            slowMoTimerCoroutine = StartCoroutine(SlowMoTimer());
            //This will automatically turn off the slow motion ability if the slowMotionButton is not pressed
            //before the players current maxDuration time has passsed.
            isInSlowMotion = true;
        }
        else
        {
            slowMotionCoolingDown = true;
            if (slowMoCoroutine != null) StopCoroutine(slowMoCoroutine);
            if (slowMoTimerCoroutine != null) StopCoroutine(slowMoTimerCoroutine);

            slowMoCoroutine = StartCoroutine(SmoothTimeScale(1f));
            isInSlowMotion = false;
        }
    }

    void ControlSpeed()
    {
        bool runningWall=wr && wr.ContactSide!=0;
        isSprinting=runningWall || (isGrounded && !isCrouching && sprintButton.action.IsPressed() && verticalMovement>0);
        float target=runningWall?wallRunSpeed:isSliding || isSprinting?sprintSpeed:isCrouching?crouchSpeed:walkSpeed;
        float response=isSprinting || isCrouching?acceleration*2.8f:acceleration;
        moveSpeed=Mathf.Lerp(moveSpeed,target,1-Mathf.Exp(-response*Time.deltaTime));
    }

    // drag is what one can think of as an ice feeling.
    // We dont want the player to abruptly stop when the player stops pressing a direction, that doesn't feel right.
    // We also don't want the player to have the same amount of drag when in the air either. The last case is when sliding,
    // we want the player to slide further than they normaly would especially since when we slide, it's a simple impulse force that is added to the player,
    // so if we want that to carry we need less drag.
    void ControlDrag()
    {
        if (isGrounded)
        {
            if (isSliding)
            {
                rb.linearDamping = slideDrag;
            }
            else
            {
                rb.linearDamping = groundDrag;
            }
        }
        else
        {
            rb.linearDamping = airDrag;
        }
    }

    bool CanStand()
    {
        // Check the entire volume the upper cap occupies on the way up.
        // Unlike a sweep this also catches a shutter already touching the cap.
        float radius=capsule.radius;
        var top=capsule.transform.TransformPoint(capsule.center+Vector3.up*(currentHeight*.5f-radius));
        var end=top+Vector3.up*(standingheight-currentHeight+.012f);
        int count=Physics.OverlapCapsuleNonAlloc(top,end,radius-.012f,clearance,
            Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
        for(int i=0;i<count;i++)
            if(clearance[i].attachedRigidbody!=rb) return false;
        return count<clearance.Length;
    }

    void ControlCrouch(float dt)
    {
        if(standRequested || (!isCrouching && currentHeight<standingheight))
            isCrouching=standRequested=!CanStand();
        float target=isCrouching?crouchHeight:standingheight;
        float rate=crouchTransitionSpeed*(isSliding?4.8f:3.1f);
        currentHeight=Mathf.Lerp(currentHeight,target,1-Mathf.Exp(-rate*dt));
        if(Mathf.Abs(currentHeight-target)<.002f) currentHeight=target;
        capsule.height=currentHeight;
        capsule.center=standingCenter+Vector3.up*((currentHeight-standingheight)*.5f);
    }

    private void FixedUpdate()
    {
        MovePlayer();

        //move player with psylink platform if moving
        if (currentPlatform != null)
        {
            Vector3 platformMovement = currentPlatform.position - lastPlatformPosition;
            transform.position += platformMovement;
            lastPlatformPosition = currentPlatform.position;
        }
    }

    void MovePlayer()
    {
        if(rb.isKinematic) return;
        if(wr && wr.ContactSide!=0)
        {
            Vector3 tangent=Vector3.Cross(wr.wallNormal,Vector3.up).normalized;
            if(Vector3.Dot(tangent,orientation.forward)<0) tangent=-tangent;
            rb.AddForce(tangent*moveSpeed*moveMultiplier*airMultiplier,ForceMode.Acceleration);
            gravityMultiplier=0;
        }
        else if(isGrounded)
        {
            var dir=moveDir;
            if(Physics.Raycast(transform.position,Vector3.down,out var hit,1.5f,groundMask | 1,QueryTriggerInteraction.Ignore))
                dir=Vector3.ProjectOnPlane(dir,hit.normal);
            rb.AddForce(dir.normalized*moveSpeed*moveMultiplier,ForceMode.Acceleration);
            gravityMultiplier=0;
        }
        else if(rb.useGravity)
        {
            rb.AddForce(moveDir.normalized*moveSpeed*moveMultiplier*airMultiplier,ForceMode.Acceleration);
            // Preserve the original 50 Hz jump arc at every physics tick rate.
            rb.linearVelocity+=Physics.gravity*((1+50*gravityMultiplier)*Time.fixedDeltaTime);
            gravityMultiplier+=.025f*Time.fixedDeltaTime;
        }
    }

    // Unity's unscaled clock can track real render time during offline captures.
    // In the editor use the recording step for real-time ability timers.
    static float SlowStep
    {
        get
        {
#if UNITY_EDITOR
            if (Time.captureDeltaTime > 0f) return Time.captureDeltaTime;
#endif
            return Time.unscaledDeltaTime;
        }
    }

    void ApplySlowScale(float scale)
    {
        // Menus can open during the exit ramp. Leave their pause in control.
        if (!upgradeManagerUI.isPaused && !upgradeManagerUI.isOpen) Time.timeScale = scale;
        Time.fixedDeltaTime = 0.02f * scale;
        float depth = Mathf.InverseLerp(1f, targetTimeScale, scale);
        if (slowEffects) slowEffects.SetDepth(depth, timeEchoStrength, soundDissipation);
        else if (slowMotionMaterial)
            slowMotionMaterial.SetFloat("_VignettePower", Mathf.Lerp(vignettePowerStart, vignettePowerDuringSloMotion, depth));
    }

    IEnumerator SmoothTimeScale(float target)
    {
        float start = Time.timeScale;
        float elapsed = 0f;

        while (elapsed < easeDuration)
        {
            elapsed += SlowStep;
            float t = elapsed / easeDuration;

            ApplySlowScale(Mathf.Lerp(start, target, t));

            yield return null;
        }

        ApplySlowScale(target);
        if (target == 1f) // Going out of slow motion
        {
            //start slow motion cooldown timer
            if (slowMoCoolDownCoroutine != null) StopCoroutine(slowMoCoolDownCoroutine);
            slowMoCoolDownCoroutine = StartCoroutine(SlowMoCoolDown(Mathf.Clamp01(slowMotionDurationUsed/upgradeData.maxSlowMotionDuration) * 5f));
        }
    }

    IEnumerator SlowMoTimer()
    {
        float duration = upgradeData.maxSlowMotionDuration;
        slowMotionDurationUsed = 0f;

        //show progresss left on slow motion ability
        while (slowMotionDurationUsed < duration)
        {
            slowMotionDurationUsed += SlowStep;
            slowMoFillImage.fillAmount = 1f - Mathf.Clamp01(slowMotionDurationUsed / duration);
            slowMoHighlightImage.fillAmount = 1f - Mathf.Clamp01(slowMotionDurationUsed / duration);

            yield return null;
        }

        slowMotionCoolingDown = true;
        if (slowMoCoroutine != null) StopCoroutine(slowMoCoroutine);
        slowMoCoroutine = StartCoroutine(SmoothTimeScale(1f));
        LabFoley.Emit(LabFoley.Cue.Release);
        isInSlowMotion = false;
        slowMoFillImage.fillAmount = 0f;
        slowMoHighlightImage.fillAmount = 0f;
    }

    IEnumerator SlowMoCoolDown(float elapsedCalc)
    {
        float duration = 5f; //5 second cooldown (maybe add upgrade later to decrease cooldown)
        float elapsed = duration - elapsedCalc; //this calculates the starting point at which the users cooldown should begin from
        //depending on if they exited slow motion before the maxSlowMotionDuration passed

        //visual for slow motion cooldown using in game time
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            slowMoFillImage.fillAmount = 0f + Mathf.Clamp01(elapsed / duration);
            slowMoHighlightImage.fillAmount = 0f + Mathf.Clamp01(elapsed / duration);

            yield return null;
        }

        slowMoFillImage.fillAmount = 1f;
        slowMoHighlightImage.fillAmount = 1f;
        slowMotionCoolingDown = false;

        slowMotionDurationUsed = 0f;
    }

    public IEnumerator FadeFromBlack()
    {
        Color color = fadeImage.color;
        float time = 0f;

        while (time < fadeDuration)
        {
            time += Time.deltaTime;
            color.a = 1f - Mathf.Clamp01(time / fadeDuration);
            fadeImage.color = color;
            yield return null;
        }

        color.a = 0f;
        fadeImage.color = color;
    }

    private void OnCollisionStay(Collision collision)
    {
        if ((isGrounded || !rb.useGravity) && collision.gameObject.CompareTag("PsylinkInteractable"))
        {
            currentPlatform = collision.transform;
            lastPlatformPosition = currentPlatform.position;

        }
    }

    private void OnCollisionExit(Collision collision)
    {
        if (collision.gameObject.CompareTag("PsylinkInteractable") && collision.transform == currentPlatform)
        {
            currentPlatform = null;
        }
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Physics.CheckSphere(groundChekPosition.position, groundDistance, groundMask)
            ? Color.green
            : Color.red;

        Gizmos.DrawWireSphere(groundChekPosition.position, groundDistance);
    } 

}
