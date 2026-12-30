using UnityEngine;

// Shared launch and landing checks. Both player and knife use upright Y capsules
// in prefab space. Sweeping the enclosing sphere also covers the spinning blade.
public static class KnifePhysics
{
    const float Skin = 0.015f;

    public static bool CanLaunch(Rigidbody owner, Vector3 spawn, GameObject prefab)
    {
        var blade = prefab.GetComponent<CapsuleCollider>();
        var scale = blade.transform.lossyScale;
        float radius = (blade.center.magnitude + blade.height * .5f)
                     * Mathf.Max(scale.x, scale.y, scale.z);
        Vector3 origin = owner.worldCenterOfMass;
        Vector3 path = spawn - origin;
        foreach (var hit in Physics.SphereCastAll(origin, radius, path.normalized,
                     path.magnitude, Physics.AllLayers, QueryTriggerInteraction.Ignore))
            if (hit.rigidbody != owner) return false;
        foreach (var other in Physics.OverlapSphere(spawn, radius, Physics.AllLayers,
                     QueryTriggerInteraction.Ignore))
            if (other.attachedRigidbody != owner) return false;
        return true;
    }

    public static Rigidbody Prepare(GameObject knife, Rigidbody owner)
    {
        var body = knife.GetComponent<Rigidbody>();
        body.isKinematic = false;
        body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        var blade = knife.GetComponent<Collider>();
        foreach (var part in owner.GetComponentsInChildren<Collider>())
            if (part.attachedRigidbody == owner) Physics.IgnoreCollision(blade, part);
        return body;
    }

    public static bool TryGetLanding(CapsuleCollider player, ThrowableDetection knife,
                                     out Vector3 destination)
    {
        var body = player.attachedRigidbody;
        var scale = player.transform.lossyScale;
        float radius = player.radius * Mathf.Max(scale.x, scale.z);
        float halfSegment = Mathf.Max(0, player.height * scale.y * .5f - radius);
        Vector3 axis = player.transform.up * halfSegment;
        Vector3 center = knife.transform.position;
        if (knife.targetHit)
        {
            var contact = knife.contactPoint;
            // Capsule support along the impact normal accounts for floors,
            // sloped walls, ceilings and the player's current crouch height.
            float clearance = radius + Mathf.Abs(Vector3.Dot(axis, contact.normal));
            center = contact.point + contact.normal * (clearance + Skin);
        }
        destination = center - (player.transform.TransformPoint(player.center) - body.position);
        foreach (var other in Physics.OverlapCapsule(center - axis, center + axis,
                     radius - .001f, Physics.AllLayers, QueryTriggerInteraction.Ignore))
        {
            if (other.attachedRigidbody != body && other.attachedRigidbody != knife.rb)
                return false;
        }
        return true;
    }
}
