using UnityEngine;

// Preserve the original animation targets, hitboxes and particle systems.
public static class LabTool
{
    public static void FitArms(Transform rig)
    {
        foreach (var skin in rig.GetComponentsInChildren<SkinnedMeshRenderer>(true))
        {
            string side = skin.transform.parent.name switch
            {
                "FPS_ARMS_RIGHT" => "Right",
                "FPS_ARMS_LEFT" => "Left",
                _ => null
            };
            if (side == null) continue;
            var source = Resources.Load<GameObject>("Manipulator"+side);
            if (!source) continue;
            var model = source.GetComponent<SkinnedMeshRenderer>();
            if (skin.bones.Length != model.sharedMesh.bindposes.Length) continue;
            Bounds bounds = skin.localBounds;
            skin.sharedMesh = model.sharedMesh;
            skin.sharedMaterials = model.sharedMaterials;
            skin.localBounds = bounds;
        }
    }

    public static void Fit(GameObject host, string tool)
    {
        if (!host) return;
        var original = host.GetComponent<MeshRenderer>();
        if (original && original.enabled) Mount(original, host.transform, tool);
    }

    public static GameObject FitTransferGrip(GameObject grip)
    {
        if (!grip) return null;
        var blade = grip.GetComponentInChildren<SkinnedMeshRenderer>(true);
        // The inspect clip drives one rigid bone. Use bounds in its local space.
        return blade && blade.bones.Length == 1 ? Mount(blade, blade.rootBone, "Transfer") : null;
    }

    static GameObject Model(string tool)=>Resources.Load<GameObject>(
        tool=="Transfer"?"ArcKnife":tool=="Ignition"?"EmberKnife":"Lab"+tool);

    // Ready poses measured in the live hand rig, including the forge's
    // framing correction. A pickup has no hand transform to supply the scale.
    public static GameObject DisplayModel(AbilityFX.Effect kind,Transform parent)
    {
        var model=Object.Instantiate(Model(kind.ToString()),parent,false);
        float scale=kind switch
        {
            AbilityFX.Effect.Transfer=>.961182f,
            AbilityFX.Effect.Ignition=>.818616f,
            _=>.55f
        };
        model.transform.localScale=Vector3.one*scale;
        return model;
    }

    static GameObject Mount(Renderer original, Transform parent, string tool)
    {
        var source = Model(tool);
        if (!source || !parent) return null;
        var model = Object.Instantiate(source, parent, false);
        var renderer = model.GetComponent<MeshRenderer>();
        var bounds = renderer.localBounds;
        // Use the original envelope as the scale reference so blade revisions keep the grip size.
        float height=tool=="Transfer"?.3905f:tool=="Ignition"?.3655f:bounds.size.y;
        float scale = original.localBounds.size.y / height;
        if (tool == "Psylink") scale *= .68f;
        model.transform.localScale = Vector3.one * scale;
        model.transform.localPosition = original.localBounds.center - bounds.center * scale;
        model.layer = original.gameObject.layer;
        model.name="Lab"+tool+"(Clone)";
        renderer.shadowCastingMode = original.shadowCastingMode;
        original.enabled = false;
        var kind = tool switch
        {
            "Transfer" => AbilityFX.Effect.Transfer,
            "Ignition" => AbilityFX.Effect.Ignition,
            _ => AbilityFX.Effect.Psylink
        };
        bool flying = parent.GetComponent<ThrowableDetection>() ||
            (parent.TryGetComponent<PsylinkDetection>(out var disc) && disc.InFlight);
        // Align the handle across the metacarpals, 73 mm below the guard.
        if(kind==AbilityFX.Effect.Ignition && !flying && parent.parent &&
            parent.parent.name.EndsWith(":LeftHand"))
        {
            var palm=parent.parent;
            model.transform.rotation=palm.rotation*
                Quaternion.LookRotation(new Vector3(0,-.95f,.31f),Vector3.right);
            model.transform.position=palm.TransformPoint(new Vector3(.073f,.08f,.028f));
        }
        // Old prefab particles were centred on the discarded blade mesh.
        // Leave the audio and gameplay components on those objects intact.
        if(kind!=AbilityFX.Effect.Psylink)
            foreach(var fx in original.GetComponentsInChildren<ParticleSystemRenderer>(true)) fx.enabled=false;
        AbilityFX.Attach(model,kind,flying);
        return model;
    }
}