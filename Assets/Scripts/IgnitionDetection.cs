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
            AbilityFX.Burst(AbilityFX.Effect.Scorch,hit.point+hit.normal*.08f,hit.normal,.27f,.27f);
            var sound=new GameObject("Ignition | glancing hit");
            sound.transform.position=hit.point;
            TransferAudio.Current.BurnVoice(sound,"Char",.63f);
            Destroy(sound,1);
        }
        if (!burn || destroySelfOnHit) Destroy(gameObject);
    }
}
