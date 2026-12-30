Shader "Hidden/Transfer/SlowEcho"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" }
        ZWrite Off Cull Off ZTest Always
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
            TEXTURE2D_X(_Recent);
            TEXTURE2D_X(_Early);
            float _SlowDepth;

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float2 uv = input.texcoord.xy;
                float2 p = uv - .5;
                float radius = length(p);
                float rim = smoothstep(.12, .62, radius);
                float amount = _SlowDepth;
                float shock = 4 * amount * (1 - amount);
                float2 split = p * rim * (.006 * amount + .033 * shock);
                half4 image = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, uv);
                half3 old = SAMPLE_TEXTURE2D_X(_Early, sampler_LinearClamp, uv - split).rgb;
                half3 last = SAMPLE_TEXTURE2D_X(_Recent, sampler_LinearClamp, uv + split).rgb;
                // Relative contrast gives the bright lab and dim passages the
                // same contour strength. Limit HDR sparks in the delayed images.
                half3 light = half3(.2126,.7152,.0722);
                half here = dot(image.rgb, light);
                half before = dot(old, light);
                half nearTime = dot(last, light);
                half2 delta = half2(nearTime - here, before - nearTime);
                delta = saturate(abs(delta) / (.13 + max(here, max(before, nearTime))) - .055);
                half3 contours = delta.x * half3(.025,.58,.42) + delta.y * half3(.32,.12,.66);
                // Keep aim sharp. A pressure ring travels outward on entry
                // and back in as the player returns to full speed.
                float wave = 1 - smoothstep(0, .075, abs(radius - (.08 + .65 * amount)));
                half3 colour = lerp(image.rgb, here.xxx, .29 * amount);
                colour *= lerp(1, half3(.70,1.04,.98), amount * (.34 + .66 * rim));
                colour *= 1 - .46 * rim * amount;
                colour += contours * (.75 * amount + .41 * shock) * smoothstep(.06, .40, radius);
                colour += half3(.025,.21,.18) * rim * (rim * .42 * amount + wave * shock);
                return half4(colour, image.a);
            }
            ENDHLSL
        }
    }
}
