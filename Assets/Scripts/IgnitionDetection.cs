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
        if (burn)
        {
            Destroy(other.gameObject,destroyDelay);
            IgnitionBurn.Ignite(other,hit,destroyDelay);
        }
        else
        {
            // Fast contacts can be reported inside the panel. Project back
            // onto this collider only, never a nearby piece of scenery.
            var normal=hit.normal;
            var point=hit.point;
            if(other.Raycast(new Ray(point+normal*.5f,-normal),out var surface,1f))
            {
                normal=surface.normal;
                point=surface.point;
            }
            AbilityFX.Burst(AbilityFX.Effect.Puncture,point+normal*.009f,
                normal,.121f,3.6f,other.transform);
            var sound=new GameObject("Ignition | glancing hit");
            sound.transform.position=hit.point;
            TransferAudio.Current.BurnVoice(sound,"Char",.63f);
            Destroy(sound,1);
        }
        if (!burn || destroySelfOnHit) Destroy(gameObject);
    }
}
