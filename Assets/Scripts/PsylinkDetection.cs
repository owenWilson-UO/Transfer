using System.Collections;
using System.Linq;
using TMPro;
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

    public void Launch(Vector3 surfaceNormal)
    {
        InFlight = true;
        LabFoley.Emit(LabFoley.Cue.Pull);
        ContactNormal = surfaceNormal;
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

        pt = FindAnyObjectByType<PsylinkThrowable>();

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

        foreach (var item in pt.activePsylinks.ToList())
        {
            if (item.obj == other.gameObject)
            {
                Destroy(item.psylink);
                pt.activePsylinks.Remove(item);
            }
        }

        pt.activePsylinks.Add(new PsylinkAndObject()
        {
            obj = other.gameObject,
            psylink = gameObject
        });

        targetHit = true;
        LabFoley.Emit(LabFoley.Cue.Clamp);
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
