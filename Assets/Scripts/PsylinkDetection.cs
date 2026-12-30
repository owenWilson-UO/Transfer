using System.Collections;
using UnityEngine;

public class PsylinkDetection : MonoBehaviour
{
    [Header("Audio")]
    [SerializeField] private AudioSource idleLoopAudio;

    public Rigidbody rb { get; private set; }
    PsylinkThrowable pt;
    public bool targetHit {  get; private set; }
    public bool InFlight { get; private set; }
    public Vector3 ContactNormal { get; private set; }
    PsylinkGesture gesture;
    AbilityFX halo;
    Transform bearing;
    Vector3 releasePoint;
    Quaternion releaseAngle;
    float released, projectedScale=.55f;
    internal Vector3 Focus=>bearing?bearing.position:releasePoint;

    internal void FromProjection(PsylinkGesture source,Vector3 point,Quaternion angle,float scale)
    {
        gesture=source;
        releasePoint=point;
        releaseAngle=angle;
        projectedScale=scale;
        released=Time.time;
        foreach(var legacy in GetComponentsInChildren<ParticleSystem>(true))
            legacy.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
    }

    // The real trigger always starts at LeftThrowPoint and travels the same
    // quarter-second path. Only the visible disc leaves the grasp projection.
    void LateUpdate()=>UpdateBearing();
    void UpdateBearing()
    {
        if(!bearing || targetHit) return;
        float u=Mathf.SmoothStep(0,1,(Time.time-released)/.106f);
        Vector3 point=Vector3.Lerp(releasePoint,transform.position,u);
        bearing.SetPositionAndRotation(point,releaseAngle*Quaternion.AngleAxis(990*(Time.time-released),Vector3.forward));
        bearing.localScale=Vector3.one*(Mathf.Lerp(projectedScale,1.08f,u)/Mathf.Max(.001f,Mathf.Abs(transform.lossyScale.x)));
    }

    public void Launch(Vector3 surfaceNormal,PsylinkThrowable owner=null)
    {
        pt=owner;
        InFlight = true;
        // Keep the room-specific reflections under the close magnetic voices.
        LabFoley.Emit(LabFoley.Cue.Pull,gesture==null?1:.26f);
        ContactNormal = surfaceNormal;
        if(gesture!=null)
        {
            // Launch runs after Start on the player. Mount immediately so the
            // legacy projectile cannot flash for a frame before its own Start.
            LabTool.Fit(gameObject, "Psylink");
            halo=GetComponentInChildren<AbilityFX>();
            if(halo)
            {
                bearing=halo.transform;
                // The old free-flight helix projects back through the lens on
                // short launches. Use hand filaments until the surface pulse.
                halo.enabled=false;
            }
            UpdateBearing();
        }
    }

    private bool isSpinning;

    [Header("Still version Settings")]
    public float spinSpeed = 1f;
    public bool playSpawnAnimation = false;
    public bool playDestroyAnimation = false;
    public ParticleSystem spawnParticles;
    private Vector3 _knifeRestScale = new Vector3(0.2f, 0.2f, 0.2f);
    private Coroutine spawnCoroutine;


    void Start()
    {
        rb = GetComponent<Rigidbody>();
        LabTool.Fit(gameObject, "Psylink");
        if(idleLoopAudio)
        {
            idleLoopAudio.Stop();
            idleLoopAudio.playOnAwake=false;
            idleLoopAudio.loop=false;
            idleLoopAudio.clip=Resources.Load<AudioClip>("Cues/Charge");
        }
        if (!rb.isKinematic) rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;

        if(!pt) pt = FindAnyObjectByType<PsylinkThrowable>();

        isSpinning = true;
        playSpawnAnimation = false;
        playDestroyAnimation = false;
    
    }

    private void Update()
    {
        if (playSpawnAnimation)
        {
            playSpawnAnimation = false;
            if (spawnCoroutine != null){
                StopCoroutine(spawnCoroutine);
            }

            if (idleLoopAudio != null && !idleLoopAudio.isPlaying)
            {
                idleLoopAudio.pitch = 0.75f; 
                idleLoopAudio.Play();
            }
            spawnCoroutine = StartCoroutine(PrintCoroutine());
        }

        if (playDestroyAnimation)
        {
            if (idleLoopAudio != null && idleLoopAudio.isPlaying)
            {
                idleLoopAudio.Stop();
            }
            playDestroyAnimation = false;
            if (spawnCoroutine != null)
            {
                StopCoroutine(spawnCoroutine);
            }
            spawnCoroutine = StartCoroutine(DestroyCoroutine());
        }

        if (isSpinning)
        {
            transform.Rotate(0f, 1080f * spinSpeed * Time.deltaTime, 0f);
        }

        if (pt.readyToThrow == false && idleLoopAudio != null)
        {
            idleLoopAudio.Stop();
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!InFlight || targetHit || !other.gameObject.CompareTag("PsylinkInteractable")) return;

        pt.readyToThrow = true;
        isSpinning = false;

        for(int i=pt.activePsylinks.Count-1;i>=0;i--)
        {
            var item=pt.activePsylinks[i];
            if (item.obj == other.gameObject)
            {
                Destroy(item.psylink);
                pt.activePsylinks.RemoveAt(i);
            }
        }

        pt.activePsylinks.Add(new PsylinkAndObject()
        {
            obj = other.gameObject,
            psylink = gameObject
        });

        targetHit = true;
        LabFoley.Emit(LabFoley.Cue.Clamp,gesture==null?1:.25f);
        gesture?.Contact(this);
        if(bearing)
        {
            var up=Mathf.Abs(ContactNormal.y)>.96f?Vector3.forward:Vector3.up;
            bearing.SetPositionAndRotation(transform.position+ContactNormal*.038f,Quaternion.LookRotation(ContactNormal,up));
            halo.enabled=true;
        }
        rb.linearVelocity = Vector3.zero;
        rb.collisionDetectionMode = CollisionDetectionMode.Discrete;
        rb.isKinematic = true;
        transform.SetParent(other.transform);
    }

    private IEnumerator PrintCoroutine()
    {
        float elapsed = 0f;
        float spawnDuration = 0.2f;
        transform.localScale = Vector3.zero;
        spawnParticles.Play();

        while (elapsed < spawnDuration)
        {
            elapsed += Time.deltaTime;
            float p = Mathf.SmoothStep(0f, 1f, elapsed / spawnDuration);
            transform.localScale = new Vector3(
                Mathf.Lerp(0f, _knifeRestScale.x, p),
                Mathf.Lerp(0f, _knifeRestScale.y, p),
                Mathf.Lerp(0f, _knifeRestScale.z, p)
            );
            yield return null;
        }

        // ensure exact final scale
        transform.localScale = _knifeRestScale;

        yield return new WaitForSeconds(spawnDuration);

        spawnParticles.Stop();
        spawnCoroutine = null;
    }

    private IEnumerator DestroyCoroutine()
    {
        float elapsed = 0f;
        float spawnDuration = 0.2f;
        spawnParticles.Play();

        yield return new WaitForSeconds(spawnDuration);

        while (elapsed < spawnDuration)
        {
            elapsed += Time.deltaTime;
            float p = Mathf.SmoothStep(0f, 1f, elapsed / spawnDuration);
            transform.localScale = new Vector3(
                Mathf.Lerp(_knifeRestScale.x, 0f, p),
                Mathf.Lerp(_knifeRestScale.y, 0f, p),
                Mathf.Lerp(_knifeRestScale.z, 0f, p)
            );
            yield return null;
        }

        // ensure exact final scale
        transform.localScale = Vector3.zero;

        spawnParticles.Stop();
        spawnCoroutine = null;
    }

    public void StopSpawnCoroutine()
    {
        if (spawnCoroutine != null)
        {
            StopCoroutine(spawnCoroutine);
        }
        spawnParticles.Stop();
    }
}
