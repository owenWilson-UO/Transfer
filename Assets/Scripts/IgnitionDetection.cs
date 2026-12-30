using UnityEngine;

public class IgnitionDetection : MonoBehaviour
{
    [SerializeField] private float destroyDelay = 1.25f;
    [SerializeField] private bool destroySelfOnHit = true;
    private bool spent;

    private void OnCollisionEnter(Collision collision)
    {
        Collider other = collision.collider;
        if (spent || other.CompareTag("Player")) return;
        spent = true;
        var hit = collision.GetContact(0);
        bool burn = collision.gameObject.CompareTag("IgnitionInteractable");
        float radius = burn ? Mathf.Clamp(other.bounds.extents.magnitude*.56f,.42f,2.8f) : .27f;
        AbilityFX.Burst(AbilityFX.Effect.Scorch,hit.point+hit.normal*(burn?.31f:.08f),hit.normal,
            radius,burn ? destroyDelay : .27f,burn ? other.transform : null);
        LabFoley.Emit(LabFoley.Cue.Burn,burn?1f:.54f);
        if (burn)
        {
            Destroy(other.gameObject,destroyDelay);
        }
        if (!burn || destroySelfOnHit) Destroy(gameObject);
    }
}
