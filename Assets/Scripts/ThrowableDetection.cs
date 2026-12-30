using UnityEngine;

[DefaultExecutionOrder(110)]
public class ThrowableDetection : MonoBehaviour
{
    public Rigidbody rb { get; private set; }
    public bool targetHit { get; private set; }
    public ContactPoint contactPoint { get; private set; }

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
    float released,draw;
    Vector3 launchScale,flightScale;
    Renderer shell,metal;
    MaterialPropertyBlock surface;
    Vector4 formation;
    AbilityFX bladeFX;
    public void LeaveHand(Transform hand,Transform view=null)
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
                formation=new Vector4(0,0,view?1:0,1);
                surface.SetVector("_Erosion",new Vector4(1,.14f,Time.time,1));
            }
        }
        origin=hand.position;
        orientation=hand.rotation;
        rest=model.localPosition;
        localRest=model.localRotation;
        draw=view?Mathf.Lerp(.4f,1,Mathf.InverseLerp(.28f,-.09f,view.InverseTransformPoint(origin).z)):.58f;
        effect.TrailDelay=.07f+.058f*draw;
        released=Time.time;
    }

    void LateUpdate()
    {
        if(!model) return;
        // Let the visible blade ride the moving grip into the flick. The
        // collision body has already launched and can still hit immediately.
        float age=Time.time-released;
        float t=Mathf.InverseLerp(.033f+.069f*draw,.105f+.061f*draw,age);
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
        if(t>=1 || targetHit)
        {
            model.localScale=flightScale;
            model.SetLocalPositionAndRotation(rest,localRest);
            castingHand=model=null;
            return;
        }
        float blend=t*t;
        model.localScale=Vector3.Lerp(launchScale,flightScale,blend);
        model.SetPositionAndRotation(Vector3.Lerp(origin,model.parent.TransformPoint(rest),blend),
            Quaternion.Slerp(orientation,model.parent.rotation*localRest,blend));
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
            // rotate around the blade’s length axis in local space
            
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
        targetHit = true;
        isSpinning = false;
        rb.collisionDetectionMode = CollisionDetectionMode.Discrete;
        rb.isKinematic = true;
    }
}
