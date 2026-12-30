using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

// A reusable solid with six-segment quarter-rounds and inset bevels.
// Physics still uses the single box of the original block.
internal static class ChassisParts
{
    public static Mesh Trim()
    {
        const string path="Assets/Lab/Panel.asset";
        var asset=AssetDatabase.LoadAssetAtPath<Mesh>(path);
        var v=new List<Vector3>();
        var tris=new List<int>();
        const int count=28;
        for(int ring=0;ring<6;ring++)
        {
            float half=ring is 0 or 5?.461f:ring is 1 or 4?.49f:.5f;
            float z=new[]{-.5f,-.489f,-.455f,.455f,.489f,.5f}[ring];
            for(int i=0;i<count;i++)
            {
                float a=(i/7+(i%7)/6f)*Mathf.PI/2;
                float r=half-.392f;
                v.Add(new((i/7 is 0 or 3?.392f:-.392f)+r*Mathf.Cos(a),
                          (i/7<2?.392f:-.392f)+r*Mathf.Sin(a),z));
                if(ring==0) continue;
                int x=ring*count+i,y=ring*count+(i+1)%count;
                tris.AddRange(new[]{x-count,y-count,x,y-count,y,x});
            }
        }
        for(int i=1;i<count-1;i++) tris.AddRange(new[]{0,i+1,i,5*count,5*count+i,5*count+i+1});
        var mesh=new Mesh{name="Service panel"};
        mesh.SetVertices(v); mesh.SetTriangles(tris,0);
        mesh.RecalculateNormals();mesh.RecalculateBounds();
        if(!asset){AssetDatabase.CreateAsset(mesh,path);return mesh;}
        EditorUtility.CopySerialized(mesh,asset);
        Object.DestroyImmediate(mesh);
        return asset;
    }
}
