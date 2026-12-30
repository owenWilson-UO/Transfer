using UnityEngine;

// The two Level 1 vents still serialize this speed on the fan's missing script.
public sealed class LabFan : MonoBehaviour
{
    [SerializeField] float TurnZ = 200f;
    void Update() => transform.Rotate(0, 0, TurnZ * Time.deltaTime, Space.Self);
}
