using UnityEngine;
using UnityEngine.UI;

// Fade the physical workstation behind the wordmark without hiding the worker.
public sealed class TitleShade : BaseMeshEffect
{
    public override void ModifyMesh(VertexHelper vertices)
    {
        if(!IsActive()) return;
        var v=new UIVertex();
        for(int i=0;i<vertices.currentVertCount;i++)
        {
            vertices.PopulateUIVertex(ref v,i);
            if(v.position.x>0) v.color=new Color32(0,10,18,0);
            vertices.SetUIVertex(v,i);
        }
    }
}
