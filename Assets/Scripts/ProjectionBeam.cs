using UnityEngine;
using UnityEngine.UI;

// A four-vertex light fan between the emitter and the lower bezel.
public sealed class ProjectionBeam : MaskableGraphic
{
    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        var r=rectTransform.rect;
        var hot=new Color32(78,248,255,102);
        var faint=new Color32(77,209,255,13);
        vh.AddVert(new Vector3(-35,r.yMin),hot,Vector2.zero);
        vh.AddVert(new Vector3(r.xMin,r.yMax),faint,Vector2.up);
        vh.AddVert(new Vector3(r.xMax,r.yMax),faint,Vector2.one);
        vh.AddVert(new Vector3(35,r.yMin),hot,Vector2.right);
        vh.AddTriangle(0,1,2);
        vh.AddTriangle(0,2,3);
    }
}
