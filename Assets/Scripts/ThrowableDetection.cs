using UnityEngine;

[DefaultExecutionOrder(110)]
public class ThrowableDetection : MonoBehaviour
{
    public Rigidbody rb { get; private set; }
    public bool targetHit { get; private set; }
    public ContactPoint contactPoint { get; private set; }
    public Vector3 ImpactPoint { get; private set; }
    public Vector3 ImpactNormal { get; private set; }
    static readonly RaycastHit[] flightHits=new RaycastHit[12];
    Rigidbody thrower;
    Vector3 previous;
    float sweepRadius;

    public void TrackFlight(Rigidbody owner)
    {
        thrower=owner;
        previous=rb.position;
        var capsule=GetComponent<CapsuleCollider>();
        sweepRadius=capsule.radius*Mathf.Abs(capsule.transform.lossyScale.x);
    }

    // Cover every completed physics step, including multiple ticks between
    // frames. The spinning collider's offset must not move the sweep origin.
    void FixedUpdate() => ResolveFlight();

    public void ResolveFlight()
    {
        if(!thrower || targetHit || rb.isKinematic) return;
        Vector3 delta=rb.position-previous;
        float length=delta.magnitude;
        if(length<.00001f) return;
        var direction=delta/length;
        int count=Physics.SphereCastNonAlloc(previous,sweepRadius,direction,flightHits,
            length,Physics.AllLayers,QueryTriggerInteraction.Ignore);
        int closest=-1;
        for(int i=0;i<count;i++)
        {
            var other=flightHits[i].rigidbody;
            if(other==thrower || other==rb) continue;
            if(closest<0 || flightHits[i].distance<flightHits[closest].distance) closest=i;
        }
        if(closest>=0)
        {
            var hit=flightHits[closest];
            rb.position=previous+direction*hit.distance;
            Stick(hit.point,hit.normal);
        }
        previous=rb.position;
    }

    [SerializeField] private float spinSpeed = 1080f;
    [Tooltip("Local axis to spin around (e.g. right=X, up=Y, forward=Z)")]
    [SerializeField] private Vector3 spinAxis = Vector3.up;

    [SerializeField, Tooltip("Axis to pre-rotate around before spin")]
    private Vector3 initialRotationAxis = Vector3.forward;

    private bool isSpinning;

    // Only the visual travels out of the palm. The projectile, collider,
    // contact timing and teleport destination remain on the original ray.
    Transform model,castingHand;
    Vector3 origin,rest;
    Quaternion orientation,localRest;
    float released,detach,playback,draw;
    Quaternion launchView;
    Vector3 launchScale,flightScale;
    Renderer shell,metal;
    MaterialPropertyBlock surface;
    Vector4 formation;
    AbilityFX bladeFX;
    public void LeaveHand(Transform hand,FirstPersonMotion motion,bool transfer)
    {
        var effect=GetComponentInChildren<AbilityFX>();
        if(!effect) return;
        model=effect.transform;
        castingHand=hand;
        flightScale=model.localScale;
        launchScale=flightScale*(Mathf.Abs(hand.lossyScale.y)/Mathf.Max(.0001f,Mathf.Abs(model.lossyScale.y)));
        if(hand.TryGetComponent<AbilityFX>(out var source) && source.Coating && source.Formed<1)
        {
            // Quick release. Continue the interrupted shader on the one
            // physical projectile as it leaves, including same-frame taps.
            bladeFX=effect;
            shell=SummonFX.Coat(model);
            metal=model.GetComponent<MeshRenderer>();
            surface=new MaterialPropertyBlock();
            source.Coating.GetPropertyBlock(surface);
            formation=surface.GetVector("_Stage");
            if(formation==Vector4.zero)
            {
                formation=new Vector4(0,0,transfer?1:0,1);
                surface.SetVector("_Erosion",new Vector4(1,.14f,Time.time,1));
            }
        }
        rest=model.localPosition;
        localRest=model.localRotation;
        detach=motion.DetachTime(transfer);
        playback=motion.ReleaseRate(transfer);
        if(transfer)
        {
            effect.TransferSource=motion;
            draw=motion.DrawAtRelease;
            launchView=motion.ViewRotation;
        }
        effect.TrailDelay=(detach+.012f)/playback;
        released=Time.time;

        // Instantiation can happen after the new component's LateUpdate slot.
        // Seed the actual projectile mesh now, before any camera can render it.
        PresentBlade(0);
    }

    void LateUpdate()
    {
        if(model) PresentBlade((Time.time-released)*playback);
    }

    void PresentBlade(float age)
    {
        // The live grip is posed by FirstPersonMotion before this pass.
        float t=Mathf.InverseLerp(detach,detach+.073f,age);
        if(castingHand)
        {
            origin=castingHand.position;
            orientation=castingHand.rotation;
        }
        if(shell && shell.enabled)
        {
            float advance=targetHit?1:Mathf.Clamp01(age/.079f);
            var stage=formation;
            stage.x=Mathf.Lerp(stage.x,1,Mathf.Clamp01(advance*1.78f));
            stage.y=Mathf.Lerp(stage.y,1,Mathf.InverseLerp(.58f,1,advance));
            surface.SetVector("_Stage",stage);
            shell.SetPropertyBlock(surface);
            metal.enabled=stage.x>=1;
            bladeFX.Formed=stage.y;
            if(advance>=1) shell.enabled=false;
        }
        var flight=model.parent.rotation*localRest;
        if(draw>0 && t>0)
        {
            // Physical spin began on button-up. Give the mesh its own phase
            // starting at finger separation, then carry that offset in flight.
            float pitch=KnifePerformance.ReleasePitch+spinSpeed*(age-detach)/playback;
            var rolled=launchView*KnifePerformance.ThrowPlane(pitch);
            flight=rolled;
        }
        if(t>=1 || targetHit)
        {
            model.localScale=flightScale;
            model.SetLocalPositionAndRotation(rest,Quaternion.Inverse(model.parent.rotation)*flight);
            castingHand=model=null;
            return;
        }
        float blend=t*t*(3-2*t);
        model.localScale=Vector3.Lerp(launchScale,flightScale,blend);
        // A full draw is already in plane. Give interrupted draws more time
        // to align, always starting at the last finger pose.
        float turn=Mathf.SmoothStep(0,1,Mathf.InverseLerp(detach,detach+Mathf.Lerp(.073f,.017f,draw),age));
        model.SetPositionAndRotation(Vector3.Lerp(origin,model.parent.TransformPoint(rest),blend),
            Quaternion.Slerp(orientation,flight,turn));
    }

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        LabTool.Fit(gameObject, GetComponent<IgnitionDetection>() ? "Ignition" : "Transfer");
        
        // ONE-TIME 90° offset around your chosen axis (in local space):
        transform.Rotate(initialRotationAxis.normalized * 90f, Space.Self);
        
        isSpinning = true;
    }

    void Update()
    {
        if (isSpinning)
        {
            // Transfer spins end over end. Ignition rolls along its length.
            
            transform.Rotate(spinAxis * spinSpeed * Time.deltaTime, Space.Self);
        }
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (collision.gameObject.CompareTag("Player"))
            return;

        if (targetHit) 
            return;

        contactPoint = collision.GetContact(0);
        Stick(contactPoint.point,contactPoint.normal);
    }

    void Stick(Vector3 point,Vector3 normal)
    {
        ImpactPoint=point;
        ImpactNormal=normal;
        targetHit = true;
        isSpinning = false;
        rb.collisionDetectionMode = CollisionDetectionMode.Discrete;
        rb.isKinematic = true;
    }
}
