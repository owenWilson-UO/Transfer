using UnityEngine;
using UnityEngine.Rendering;

[DefaultExecutionOrder(50)] // Read the current capsule height before the arm and body solves.
public class MoveCamera : MonoBehaviour
{
    [SerializeField] Transform cameraPosition;
    [SerializeField, Range(0, 1)] float headBobStrength = 1f;

    Camera lens;
    Rigidbody body;
    LabFoley steps;
    PlayerMovement runner;
    Vector2 bob;
    float slideDip;
    internal float SlidePose => Mathf.SmoothStep(0,1,slideDip);
    // Keep a blocked recovery crouched until the capsule can stand.
    internal bool FollowCrouch => slideDip<=0 || (runner && runner.isCrouching && !runner.isSliding);
    float roll;
    Vector3 restPosition;
    Quaternion restRotation;
    bool offsetApplied;

    void Awake()
    {
        lens = GetComponentInChildren<Camera>(true);
        body = cameraPosition.GetComponentInParent<Rigidbody>();
        if(body) runner=body.GetComponent<PlayerMovement>();
    }

    void OnEnable()
    {
        RenderPipelineManager.beginCameraRendering += BeginView;
        RenderPipelineManager.endCameraRendering += EndView;
    }

    void OnDisable()
    {
        RenderPipelineManager.beginCameraRendering -= BeginView;
        RenderPipelineManager.endCameraRendering -= EndView;
        RestoreView();
        bob = Vector2.zero;
        slideDip = 0;
        roll = 0;
    }

    void Update()
    {
        // Lower the eye into the seated pose without tilting aim or changing the capsule.
        bool sliding=runner && runner.isSliding;
        // The capsule shrinks immediately for clearance. Ease the eye and
        // legs together, with a longer push back up to running height.
        slideDip=Mathf.MoveTowards(slideDip,sliding?1:0,Time.deltaTime/(sliding?.24f:.32f));
        float drop=Mathf.Max(runner && FollowCrouch?runner.EyeDrop:0,.975f*SlidePose);
        // The pitched camera boom already lowers the lens. Leave room for
        // the thighs when the player looks down over their knees.
        if(lens && slideDip>0)
        {
            float look=Mathf.InverseLerp(.1f,.95f,-lens.transform.forward.y);
            drop-=.48f*SlidePose*Mathf.SmoothStep(0,1,look);
            // On a late dive the eye can briefly lag above the capsule.
            // Limit the extra height only when a low ceiling is overhead.
            if(sliding && drop<runner.EyeDrop)
            {
                var origin=cameraPosition.position+lens.transform.position-transform.position-Vector3.up*runner.EyeDrop;
                if(Physics.Raycast(origin,Vector3.up,out var hit,runner.EyeDrop-drop+.05f,
                    Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore) && hit.rigidbody!=body)
                    drop=runner.EyeDrop-hit.distance+.05f;
            }
        }
        transform.position=cameraPosition.position-Vector3.up*drop;
    }

    void LateUpdate()
    {
        if (!body || Time.deltaTime <= 0) return;
        // PlayerMovement adds the footstep clock at startup.
        if (!steps) steps = body.GetComponent<LabFoley>();
        Vector2 target = Vector2.zero;
        float targetRoll = 0;
        if (steps && steps.Stepping)
        {
            var v = body.linearVelocity;
            float speed = Mathf.Sqrt(v.x * v.x + v.z * v.z);
            float run = Mathf.InverseLerp(3.6f, 8.4f, speed);
            float amplitude = Mathf.Lerp(.010f, .022f, run) * Mathf.InverseLerp(.5f, 4, speed);
            amplitude *= 1-SlidePose;
            if (!body.useGravity) amplitude *= .4f; // Wallruns already bank the view.

            // One dip per footfall, one lateral weight shift per pair of steps.
            float phase = steps.StrideAngle;
            float load = 2 * phase - .14f;
            float dip = -Mathf.Cos(load);
            // Short compression, longer float between contacts. Roll around
            // the sight line only, with no pitch or yaw kick.
            float drive = body.useGravity ? run : 0;
            dip -= .11f * drive * Mathf.Cos(2 * load);
            float shift = Mathf.Cos(phase - .58f);
            target = amplitude * new Vector2(Mathf.Lerp(.36f, .42f, drive) * shift, dip);
            targetRoll = .57f * drive * Mathf.Cos(phase - .88f) * (1-SlidePose);
        }
        float response = steps && steps.Stepping ? 34 : 19;
        float blend = 1 - Mathf.Exp(-response * Time.deltaTime);
        bob = Vector2.Lerp(bob, target, blend);
        roll = Mathf.Lerp(roll, targetRoll, blend);
        if (Mathf.Abs(roll) < .0001f) roll = 0;
        if (bob.sqrMagnitude < 1e-10f) bob = Vector2.zero;
    }

    // Move the whole first-person rig only while URP draws this view. Aim
    // queries and launch rays continue to use the unmodified camera pose.
    void BeginView(ScriptableRenderContext context, Camera camera)
    {
        if (camera != lens || offsetApplied || headBobStrength <= 0 || (bob == Vector2.zero && roll == 0)) return;
        restPosition = transform.position;
        restRotation = transform.localRotation;
        offsetApplied = true;
        var offset = headBobStrength * (transform.right * bob.x + Vector3.up * bob.y);
        if (roll != 0) transform.RotateAround(lens.transform.position, lens.transform.forward, roll * headBobStrength);
        transform.position += offset;
    }

    void EndView(ScriptableRenderContext context, Camera camera)
    {
        if (camera == lens) RestoreView();
    }

    void RestoreView()
    {
        if (!offsetApplied) return;
        transform.localRotation = restRotation;
        transform.position = restPosition;
        offsetApplied = false;
    }
}
