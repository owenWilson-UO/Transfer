using System;
using UnityEngine;

// Optional override for props whose collision shell doesn't show the finish.
[DisallowMultipleComponent]
public sealed class FootstepSurface : MonoBehaviour
{
    public enum Kind { HardFloor, Steel, Grate, Tile, Glass, Rubber }
    public Kind surface;

    public static Kind Resolve(Collider contact)
    {
        if(!contact) return Kind.HardFloor;
        var manual=contact.GetComponentInParent<FootstepSurface>();
        if(manual) return manual.surface;
        var physics=contact.sharedMaterial;
        if(physics && MaterialKind(physics.name) is Kind physical) return physical;

        // These load-bearing colliders sit under decorative, non-solid meshes.
        switch(contact.name)
        {
            case "Test deck": case "Deck": return Kind.HardFloor;
            case "Magnetic track": case "Stride wall": case "Catch floor": return Kind.Rubber;
            case "Suspended step": case "Service shuttle": case "Service bridge":
            case "Service landing": case "Loading ramp": case "Load block":
            case "Piston": case "platform": return Kind.Steel;
            case "Shelf Grate": return Kind.Grate;
        }
        if(contact.TryGetComponent<Renderer>(out var renderer) && renderer.sharedMaterial &&
           MaterialKind(renderer.sharedMaterial.name) is Kind visible) return visible;
        if(MaterialKind(contact.name) is Kind named) return named;
        var parent=contact.transform.parent;
        if(parent)
        {
            var group=parent.name;
            if(Contains(group,"Elevator")) return Kind.Steel;
            if(Contains(group,"FloorPrefab")) return Kind.Tile;
        }
        return Kind.HardFloor;
    }

    static bool Contains(string name,string token) =>
        name.IndexOf(token,StringComparison.OrdinalIgnoreCase)>=0;

    static Kind? MaterialKind(string name)
    {
        if(Contains(name,"grate") || Contains(name,"grating")) return Kind.Grate;
        if(Contains(name,"rubber") || name=="Seal") return Kind.Rubber;
        if(Contains(name,"glass")) return Kind.Glass;
        if(Contains(name,"tile") || Contains(name,"ceramic") || name is "Porcelain" or "Clean room" or "Glazed enamel")
            return Kind.Tile;
        if(Contains(name,"steel") || Contains(name,"metal") || Contains(name,"alloy") ||
           name is "Carbide" or "Nickel" or "Copper") return Kind.Steel;
        if(Contains(name,"concrete") || name=="Deck") return Kind.HardFloor;
        return null;
    }
}
