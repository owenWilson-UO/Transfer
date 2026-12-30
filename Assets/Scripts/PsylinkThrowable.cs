using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;
using System.Collections;
using UnityEngine.InputSystem;


public class PsylinkThrowable : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Transform cam;
    [SerializeField] private RawImage dot;
    [SerializeField] private RawImage outerCrossHair;
    [SerializeField] private RawImage circleDot;
    [SerializeField] private Transform attackPoint;
    [SerializeField] private GameObject objectToThrow;
    [SerializeField] private PlayerUpgradeData playerUpgradeData;
    [SerializeField] private UpgradeManagerUI upgradeManagerUI;

    [SerializeField] private AnimationStateController rightAnimController;
    [SerializeField] private AnimationStateController leftAnimController;

    [Header("KeyBinds")]
    [SerializeField] InputActionReference throwButton;

    public bool psylinkInSight {  get; private set; }
    public bool readyToThrow;
    public bool UsedLeftHandThisFrame => lastLaunchFrame == Time.frameCount;
    private int lastLaunchFrame = -1;
    private bool launchRequested;
    private bool? socketLoaded;
    [SerializeField] private GameObject projectile;
    private bool playDespawn = false;
    public List<PsylinkAndObject> activePsylinks { get; private set; }
    internal PsylinkGesture Gesture { get; private set; }

    internal void BindHand(Transform lens,Transform wrist)
    {
        Gesture=new PsylinkGesture(lens,wrist);
        // Only the legacy Animator uses the preview projectile. The procedural
        // hand has its own collider-free bearing, scaled independently of flight.
        projectile.SetActive(false);
    }

    void OnDestroy()=>Gesture?.Dispose();

    public bool Linked(GameObject target)
    {
        if(activePsylinks!=null)
            foreach(var item in activePsylinks)
                if(item.obj==target) return true;
        return false;
    }

    private void Start()
    {
        readyToThrow = true; //change when we add pickups
        activePsylinks = new List<PsylinkAndObject>();
    }

    private void OnEnable()
    {
        throwButton.action.performed += RequestLaunch;
        throwButton.action.Enable();
    }

    private void RequestLaunch(InputAction.CallbackContext _) => launchRequested = true;

    private void OnDisable()
    {
        Gesture?.Clear();
        throwButton.action.performed -= RequestLaunch;
        launchRequested = false;
        throwButton.action.Disable();
    }

    private void Update()
    {
        //This is the logic for changing the crosshair when the player is looking
        //at a psyling interactable object (object with the PsylinkInteractable tag)
        RaycastHit hit;
        psylinkInSight = Physics.Raycast(cam.position, cam.forward, out hit, 30f) &&
            hit.transform.CompareTag("PsylinkInteractable") &&
            hit.transform.TryGetComponent<PsylinkInteractableObject>(out var target) &&
            !target.isMoving && playerUpgradeData.maxPsylinkAmount > 0 &&
            !Linked(hit.transform.gameObject);
        bool loaded=playerUpgradeData.maxPsylinkAmount>0;
        bool live=!upgradeManagerUI.isOpen && !upgradeManagerUI.isPaused;
        if(loaded && socketLoaded==false && live) Gesture?.Load();
        socketLoaded=loaded;
        Gesture?.Aim(psylinkInSight && readyToThrow && live,hit.point,loaded);
        if (psylinkInSight && readyToThrow)
        {
            dot.color = new(dot.color.r, dot.color.g, dot.color.b, 0f);
            circleDot.color = new(dot.color.r, dot.color.g, dot.color.b, 1f);
            outerCrossHair.rectTransform.Rotate(0f, 0f, 100f * Time.unscaledDeltaTime);
            if(Gesture==null) leftAnimController.PlayPsylinkWindup(true);
            if (Gesture==null && projectile.transform.localScale == Vector3.zero)
            {
                PsylinkDetection pd = projectile.GetComponent<PsylinkDetection>();
                pd.playSpawnAnimation = true;
                playDespawn = true;
                projectile.transform.rotation = Quaternion.LookRotation(new Ray(cam.position, cam.forward).direction);
                Quaternion tilt = Quaternion.Euler(90f, 0f, 0f);
                projectile.transform.rotation = projectile.transform.rotation * tilt;
            }
        }
        else
        {
            dot.color = new(dot.color.r, dot.color.g, dot.color.b, 1f);
            circleDot.color = new(dot.color.r, dot.color.g, dot.color.b, 0f);
            outerCrossHair.rectTransform.rotation = Quaternion.identity;
            
            if (playDespawn && readyToThrow)
            {
                playDespawn = false;
                PsylinkDetection pd = projectile.GetComponent<PsylinkDetection>();
                pd.playDestroyAnimation = true;

            }
        }
        if (Gesture==null && !psylinkInSight)
        {
            leftAnimController.PlayPsylinkWindup(false);
        }

        if (launchRequested && !upgradeManagerUI.isOpen && !upgradeManagerUI.isPaused)
        {
            if (psylinkInSight && readyToThrow) //later on add max Psylink var and skill tree upgrades
            {
                if (activePsylinks.Count >= playerUpgradeData.maxPsylinkAmount)
                {
                    Destroy(activePsylinks[0].psylink);
                    activePsylinks.RemoveAt(0);
                }
                lastLaunchFrame = Time.frameCount;
                if(Gesture==null) leftAnimController.PlayPsylinkThrow();
                Throw(hit);
                readyToThrow = false;
            }
        }
        launchRequested = false;
    }

    private void Throw(RaycastHit hit)
    {
        if(Gesture==null)
        {
            projectile.GetComponent<PsylinkDetection>().StopSpawnCoroutine();
            projectile.transform.localScale = Vector3.zero;
            playDespawn = false;
        }

        GameObject projectileThrow = Instantiate(objectToThrow, attackPoint.position, cam.rotation);
        projectileThrow.transform.rotation = Quaternion.LookRotation(new Ray(cam.position, cam.forward).direction);
        Quaternion tilt = Quaternion.Euler(90f, 0f, 0f);
        projectileThrow.transform.rotation = projectileThrow.transform.rotation * tilt;
        var body=projectileThrow.GetComponent<PsylinkDetection>();
        Gesture?.Launch(body);
        body.Launch(hit.normal,this);
        StartCoroutine(MoveToTarget(projectileThrow.transform, hit.point, 0.25f));
    }

    private IEnumerator MoveToTarget(Transform obj, Vector3 target, float duration)
    {
        Vector3 start = obj.position;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            if (!obj) { readyToThrow = true; yield break; }
            if (obj.parent) yield break; // Already attached to the moving platform.
            obj.position = Vector3.Lerp(start, target, elapsed / duration);
            elapsed += Time.deltaTime;
            yield return null;
        }

        if (obj && !obj.parent) obj.position = target;
        yield return new WaitForFixedUpdate();
        yield return new WaitForFixedUpdate();
        if (!obj || !obj.GetComponent<PsylinkDetection>().targetHit)
        {
            if (obj) Destroy(obj.gameObject);
            readyToThrow = true;
        }
    }

    private void OnDrawGizmos()
    {
        //This is for drawing out the raycast in the scene view for testing
        Gizmos.color = Color.green;
        Gizmos.DrawLine(cam.position, cam.forward * 20f + cam.position);
    }
}

public class PsylinkAndObject
{
    public GameObject obj;
    public GameObject psylink;
    public PsylinkAndObject() { }
}
