using UnityEngine;

public class WallRun : MonoBehaviour
{
    [SerializeField] Transform orientation;
    [SerializeField] PlayerMovement playerMovement;

    [Header("Detection")]
    [SerializeField] private float wallDistance = 0.5f;
    [SerializeField] private float minimumJumpHeight = 1.5f;

    [Header("Wall Running")]
    [SerializeField] private float wallRunGravity;
    [SerializeField] private float wallRunJumpForce;

    [Header("Camera")]
    [SerializeField] private Camera cam;
    [SerializeField] private float fov;
    [SerializeField] private float wallRunfov;
    [SerializeField] private float wallRunfovTime;
    [SerializeField] private float cameraTilt;
    [SerializeField] private float cameraTiltTime;
    
    public float tilt { get; private set; }

    float detachTime, lostTime, elapsed;
    Vector3 blockedNormal;

    public Vector3 wallNormal {  get; private set; }

    // Present the same hit used for movement to the glove solver.
    public Vector3 ContactPoint { get; private set; }
    public Collider ContactCollider { get; private set; }
    public int ContactSide { get; private set; }

    Rigidbody rb;

    private void Start()
    {
        rb = GetComponent<Rigidbody>();
    }

    // Sweep both sides at torso height. Ignore pickups, horizontal surfaces,
    // head-on walls and the last wall during a deliberate push-off.
    bool FindWall(int side,out RaycastHit hit)
    {
        float range=wallDistance+(ContactSide==side?.17f:.075f);
        var dir=orientation.right*side;
        if(!Physics.SphereCast(rb.position,.105f,dir,out hit,range-.105f,
            Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)) return false;
        if(hit.rigidbody==rb || hit.collider.CompareTag("NoWallRun") ||
            Mathf.Abs(hit.normal.y)>.2f || Vector3.Dot(hit.normal,dir)>-.68f) return false;
        if(Time.time<detachTime && Vector3.Dot(hit.normal,blockedNormal)>.65f) return false;
        return true;
    }

    void Detach(float delay)
    {
        if(ContactSide==0) return;
        blockedNormal=wallNormal;
        detachTime=Time.time+delay;
        ContactSide=0;
        ContactCollider=null;
        rb.useGravity=true;
        elapsed=lostTime=0;
    }

    public void LeaveWall() => Detach(.18f);
    void OnDisable() => LeaveWall();

    void Update() => StepContact(Time.deltaTime);

    void StepContact(float dt)
    {
        if(dt<=0 || rb.isKinematic) return;
        bool free=!playerMovement.isGrounded && !playerMovement.isSliding &&
            playerMovement.verticalMovement>.1f &&
            !Physics.Raycast(rb.position,Vector3.down,Mathf.Min(minimumJumpHeight,1.28f),
                Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
        float lateral=playerMovement.horizontalMovement;
        bool jump=playerMovement.jumpButton.action.triggered;
        if(ContactSide!=0 && jump && !playerMovement.isGrounded) PushOff();
        else if(!free || (ContactSide!=0 && lateral*ContactSide<-.35f)) Detach(.13f);
        else
        {
            bool left=FindWall(-1,out var l) && lateral<.35f;
            bool right=FindWall(1,out var r) && lateral>-.35f;
            if(left || right)
            {
                int side=left && (!right || ContactSide<0 || (ContactSide==0 && l.distance<r.distance))?-1:1;
                var hit=side<0?l:r;
                wallNormal=Vector3.ProjectOnPlane(hit.normal,Vector3.up).normalized;
                ContactPoint=hit.point;
                ContactCollider=hit.collider;
                if(side!=ContactSide)
                {
                    var v=Vector3.ProjectOnPlane(rb.linearVelocity,wallNormal);
                    v.y=Mathf.Clamp(v.y*.45f,-1.2f,3.4f);
                    rb.linearVelocity=v;
                    elapsed=0;
                }
                ContactSide=side;
                lostTime=0;
                rb.useGravity=false;
            }
            else if(ContactSide!=0)
            {
                lostTime+=dt;
                if(lostTime>.067f || Mathf.Abs(Vector3.Dot(wallNormal,orientation.right))<.55f)
                    Detach(0);
            }
            if(ContactSide!=0 && jump) PushOff();
        }
        // Both arm animators reference this camera. Give the body sole
        // ownership of the lens so their updates cannot fight the wall bank.
        float baseLens=fov-5;
        float lens=ContactSide!=0?Mathf.Min(baseLens+7,wallRunfov):
            baseLens+(playerMovement.isSprinting?2:0);
        cam.fieldOfView=Mathf.Lerp(cam.fieldOfView,lens,1-Mathf.Exp(-wallRunfovTime*dt));
        tilt=Mathf.Lerp(tilt,cameraTilt*ContactSide,1-Mathf.Exp(-cameraTiltTime*dt));
    }

    void PushOff()
    {
        var along=Vector3.ProjectOnPlane(rb.linearVelocity,wallNormal);
        along.y=0;
        rb.linearVelocity=along+(Vector3.up+wallNormal)*(wallRunJumpForce*2f);
        LabFoley.Emit(LabFoley.Cue.Takeoff,.76f);
        Detach(.24f);
    }

    void FixedUpdate()
    {
        if(ContactSide==0 || rb.isKinematic) return;
        elapsed+=Time.fixedDeltaTime;
        var v=rb.linearVelocity;
        if(lostTime==0)
        {
            float gap=Vector3.Dot(rb.position-ContactPoint,wallNormal)-.51f;
            float inward=Mathf.Clamp(12*gap,0,1.6f);
            v-=wallNormal*(Vector3.Dot(v,wallNormal)+inward);
        }
        // Let the first stride carry, then gradually lose height.
        float gravity=Mathf.Max(wallRunGravity,Mathf.Lerp(.25f,3f,Mathf.InverseLerp(.8f,2.4f,elapsed)));
        v.y-=gravity*Time.fixedDeltaTime;
        rb.linearVelocity=v;
    }
}
