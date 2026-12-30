using System.Collections;
using UnityEngine;

public class IgnitionThrowable : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Camera playerCamera;
    [SerializeField] private Transform knife;                 
    [SerializeField] private GameObject objectToThrow;
    [SerializeField] private AnimationStateController rightAnimController;
    [SerializeField] private AnimationStateController leftAnimController;

    [Header("Throw Settings")]
    [SerializeField] private KeyCode throwKey = KeyCode.Mouse0;
    [SerializeField] private float throwForce = 15f;
    [SerializeField] private float throwUpwardForce = 2f;
    [SerializeField] private float knifeMaxLifetime = 10f;

    [Header("Cooldown")]
    [SerializeField, Tooltip("Seconds between successive throws")]
    private float cooldown = 1f;

    [Header("Player Data")]
    [SerializeField] private PlayerUpgradeData playerUpgradeData;

    [Header("Hand‐Knife Model")]
    [SerializeField, Tooltip("The knife GameObject that shows in the player's hand when ready")]
    private GameObject handKnife;                            // ← this is the in‑hand knife model

    [Header("Spawn Animation")]                             // ← NEW
    [SerializeField, Tooltip("Time (seconds) it takes to grow the knife into place")]
    private float spawnDuration = 0.3f;                      // ← NEW

    // === PUBLIC FIELDS exposed to HUDManager ===
    [HideInInspector] public int ignitionAmount;             
    public bool IgnitionLockout { get; private set; } = false;  

    // === Internal State ===
    private Vector3 _knifeRestScale;                         // ← NEW: store the knife’s intended final scale
    Transform grip;
    public Transform GripModel => grip;
    FirstPersonMotion Motion => transfer.Motion;
    TransferThrowable transfer;
    public bool Available => isActiveAndEnabled && !IgnitionLockout && ignitionAmount>0 &&
        Time.time>=_nextAllowedThrowTime;
    public bool BladeReady => Available && Charging && grip && grip.gameObject.activeInHierarchy;
    public void CancelPreparation()=>isPreparingThrow=false;
    void OnDisable()
    {
        CancelPreparation();
        if(grip) grip.gameObject.SetActive(false);
    }
    public bool Charging => isPreparingThrow;
    private bool isPreparingThrow = false;
    private float _nextAllowedThrowTime = 0f;
    private PsylinkThrowable psylink;
    private UpgradeManagerUI menus;

    void Start()
    {
        psylink = GetComponent<PsylinkThrowable>();
        transfer=GetComponent<TransferThrowable>();
        menus=transfer.upgradeManagerUI;
        // Cache the knife’s “rest” scale, then hide it and set to zero
        if (handKnife != null)
        {
            LabTool.Fit(handKnife, "Ignition");
            var fx=handKnife.GetComponentInChildren<AbilityFX>(true);
            if(fx) { grip=fx.transform; grip.gameObject.SetActive(false); }
            _knifeRestScale = handKnife.transform.localScale;
            handKnife.transform.localScale = Vector3.zero;      // ← NEW
            handKnife.SetActive(false);
        }

        ignitionAmount = playerUpgradeData.maxIgnitionAmount;
        if (ignitionAmount > 0) SpawnHandKnife();

        // 3) If leftAnimController is null, find it in children
        if (leftAnimController == null)
            leftAnimController = GetComponentInChildren<AnimationStateController>();

        // 4) Ditto for rightAnimController (if needed)
        if (rightAnimController == null)
            rightAnimController = GetComponentInChildren<AnimationStateController>();
    }

    // Both left-hand tools share Mouse0. Give a targeted Psylink press priority.
    void LateUpdate()
    {
        HandleInput(Input.GetKeyDown(throwKey),Input.GetKeyUp(throwKey));
    }

    internal void HandleInput(bool pressed,bool released)
    {
        if (!Available || menus.isPaused || menus.isOpen || psylink.UsedLeftHandThisFrame)
        {
            isPreparingThrow = false;
            return;
        }

        // 2) When player presses the throw key, begin windup only if not already preparing
        if(pressed && !isPreparingThrow)
        {
            isPreparingThrow = true;
            if(Motion) leftAnimController.PlayWindup();
            else leftAnimController.PlayLeftWindup();
        }

        // 3) When player releases the key, actually throw
        if (released && isPreparingThrow)
        {
            isPreparingThrow = false;
            if (PerformThrow()) _nextAllowedThrowTime = Time.time + cooldown;
        }
    }

    private bool PerformThrow()
    {
        Vector3 spawnPoint = playerCamera.ViewportToWorldPoint(new Vector3(0.5f, 0.5f, 0.5f));
        var owner = GetComponent<Rigidbody>();
        if (!KnifePhysics.CanLaunch(owner, spawnPoint, objectToThrow)) return false;

        Vector3 dir = playerCamera.transform.forward;
        Vector3 velocity = dir * throwForce + Vector3.up * throwUpwardForce;
        if(Motion) Motion.Release(false,spawnPoint,velocity);
        else leftAnimController.PlayThrowLeft();
        ignitionAmount--;
        if(grip) grip.gameObject.SetActive(false);
        if(!Motion) LabFoley.Emit(LabFoley.Cue.Heat);
        if (handKnife != null && ignitionAmount <= 0)
        {
            handKnife.SetActive(false);
        }

        Quaternion lookRot = Quaternion.LookRotation(dir, Vector3.up);
        Quaternion offset = Quaternion.Euler(0, 90f, 0);
        Quaternion rot = lookRot * offset;

        GameObject proj = Instantiate(objectToThrow, spawnPoint, rot);
        if(Motion && grip && proj.TryGetComponent<ThrowableDetection>(out var blade)) blade.LeaveHand(grip,Motion,false);
        var despawner = proj.AddComponent<DespawnOnCollision>();
        despawner.maxLifetime = knifeMaxLifetime;

        var rb = KnifePhysics.Prepare(proj, owner);
        rb.useGravity = true;
        rb.linearVelocity = velocity;
        return true;
    }

    public void SetIgnitionLockout(bool enabled)
    {
        IgnitionLockout = enabled;
        if(enabled) CancelPreparation();
        if (enabled)
        {
            ignitionAmount = 0;
            if (handKnife != null)
                handKnife.SetActive(false);
        }
    }

    public void SpawnHandKnife()
    {
        if (!handKnife || handKnife.activeSelf) return;
        handKnife.SetActive(true);
        if(grip) { handKnife.transform.localScale=_knifeRestScale; return; }
        handKnife.transform.localScale = Vector3.zero;
        StartCoroutine(GrowKnife());
    }

    private IEnumerator GrowKnife()
    {
        float duration=Motion?Mathf.Min(spawnDuration,.18f):spawnDuration;
        for (float elapsed=0;elapsed<duration;elapsed+=Time.deltaTime)
        {
            handKnife.transform.localScale = _knifeRestScale * Mathf.SmoothStep(0,1,elapsed/duration);
            yield return null;
        }
        handKnife.transform.localScale = _knifeRestScale;
    }
}

/// <summary>
/// Destroys the clone either on first collision or after maxLifetime seconds.
/// </summary>
public class DespawnOnCollision : MonoBehaviour
{
    [HideInInspector] public float maxLifetime = 10f;

    void Start()
    {
        if (maxLifetime > 0f)
            Destroy(gameObject, maxLifetime);
    }

    private void OnCollisionEnter(Collision _)
    {
        Destroy(gameObject);
    }
}
