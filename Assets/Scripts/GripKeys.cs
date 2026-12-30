using UnityEngine;

// Local bone channels baked from the non-destructive Blender action at 60 Hz.
public sealed class GripKeys : ScriptableObject
{
    public string[] bones;
    public Quaternion[] keys;
    public Quaternion Sample(int joint,float frame)
    {
        float f=Mathf.Clamp(frame,0,60);
        int a=(int)f;
        int start=joint*61;
        return Quaternion.Slerp(keys[start+a],keys[start+Mathf.Min(60,a+1)],f-a);
    }
}
