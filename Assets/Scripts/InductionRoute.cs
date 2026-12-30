using UnityEngine;

// The baked decks, coaching prompts, retries and editor runs share these
// world-space stations. Keep the wake room and the descent at either end.
public static class InductionRoute
{
    public const float Start=7, Takeoff=20, Landing=22.25f;
    public const float Shutter=34, Clear=36.6f;
    public const float LeftFace=-4, RightFace=2.85f;
    public const float Practice=47, Crossing=55.5f, Launch=68, Catch=77.5f;
    public const float FastGate=87, Exit=96;

    public static Vector3 Retry(float z)
    {
        if(z<Landing) return new(0,1.04f,12);
        if(z<Clear) return new(-.65f,1.04f,26);
        if(z<Crossing) return new(-2.7f,1.04f,39);
        if(z<Catch) return new(1.96f,1.04f,59);
        return new(0,1.04f,81);
    }
}
