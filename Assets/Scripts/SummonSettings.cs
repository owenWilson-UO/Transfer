using UnityEngine;

// Values affect first-person presentation only, never input or projectile time.
public sealed class SummonSettings : ScriptableObject
{
    [Range(.5f,2)] public float playbackSpeed=1;
    [Range(.32f,1)] public float transferDuration=.54f;
    [Range(.4f,1.5f)] public float ignitionDuration=.72f;
    [Range(.1f,.5f)] public float recoveryDuration=.255f;
    [Range(.6f,2)] public float materializationSpeed=1;
    [Range(-1,1)] public float dissolveDirection=1;
    [Range(0,.4f)] public float dissolveNoise=.14f;
    [Range(0,3)] public float magmaIntensity=1, flameIntensity=1, electricalIntensity=1, emissiveStrength=1;
    [Range(.005f,.07f)] public float hoverDistance=.024f;
    [Range(0,.014f)] public float hoverAmplitude=.003f;
    [Range(0,2)] public float particleDensity=1;
}
