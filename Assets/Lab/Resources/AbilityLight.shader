Shader "Transfer/AbilityLight"
{
    SubShader
    {
        Tags { "Queue"="Transparent+20" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Cull Off
            ZWrite Off
            Blend One OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Input { float3 pos : POSITION; float4 data : TEXCOORD0; half4 color : COLOR; };
            struct Varyings { float4 pos : SV_POSITION; float4 data : TEXCOORD0; half4 color : COLOR; };
            Varyings Vert(Input v)
            {
                Varyings o;
                o.pos = TransformObjectToHClip(v.pos);
                o.data = v.data;
                o.color = v.color;
                return o;
            }

            float hash(float2 p)
            {
                float3 q = frac(p.xyx * float3(.1031,.1030,.0973));
                q += dot(q,q.yzx+33.33);
                return frac((q.x+q.y)*q.z);
            }
            float noise(float2 p)
            {
                float2 c = floor(p), f = frac(p);
                f = f*f*(3-2*f);
                return lerp(lerp(hash(c),hash(c+float2(1,0)),f.x),
                    lerp(hash(c+float2(0,1)),hash(c+1),f.x),f.y);
            }

            half4 Frag(Varyings v) : SV_Target
            {
                float2 p = v.data.xy;
                float gain = v.color.a;
                // A surface-aligned heat scar. Keep the pitted silhouette fixed
                // while the incandescent lip cools to the surrounding metal.
                if (v.data.z > 5.5)
                {
                    float age = v.data.w;
                    float2 q = p * 6.0;
                    float pits = noise(q * 2.4);
                    float r = length(p) + .105*(noise(q)-.5) + .06*(pits-.5);
                    float aa = clamp(fwidth(r),.012,.13);
                    float heat = 1-smoothstep(.18,.95,age);
                    float outer = 1-smoothstep(.54,.96,r);
                    float lip = 1-smoothstep(.045,.095+aa,abs(r-.39));
                    float inner = smoothstep(.21-aa,.38+aa,r);
                    float halo = exp2(-15*abs(r-.39));
                    half3 metal = lerp(half3(.008,.004,.003),half3(.11,.056,.04)*pits,inner);
                    half3 white = lerp(half3(1.8,.12,.008),half3(4.3,3.55,2.4),heat*heat);
                    half3 light = heat*(white*lip+half3(2.6,.42,.015)*halo);
                    return half4((metal+light)*outer*gain,outer*gain);
                }
                if (v.data.z > 4.5)
                {
                    float2 uv=p*2.3+float2(v.data.w,-_Time.y*1.47);
                    float eddy=noise(uv)+.43*noise(uv*2.7+_Time.y*.37);
                    float ash=smoothstep(.18,.91,eddy-dot(p,p))*gain;
                    return half4(v.color.rgb*ash,ash);
                }
                // Transfer sparks. A hot core and a wider blue fringe keep
                // the short exposure readable against both glass and white walls.
                if (v.data.z > 3.5)
                {
                    float h = saturate(p.y);
                    float cap = max(0,p.y-1);
                    float d2 = p.x*p.x + cap*cap;
                    float halo = exp2(-6*d2)*h*h;
                    float arc = exp2(-55*d2)*h;
                    float core = exp2(-360*d2)*h;
                    half3 light = v.color.rgb*(.48*halo+1.6*arc)+half3(.95,1.8,2.8)*core;
                    float head = exp2(-60*d2-45*(1-h)*(1-h));
                    light += half3(.65,1.35,1.65)*head;
                    return half4(light*gain,saturate((.28*halo+.54*arc+.32*core)*gain));
                }
                // Flame sheets. Two rising fields move at different speeds and
                // the outer sheath breaks apart sooner than the hot interior.
                if (v.data.z > 2.5)
                    return half4(lerp(half3(.08,.014,.009),v.color.rgb,gain*gain)*gain,gain);
                if (v.data.z > 1.5)
                {
                    float t = _Time.y;
                    float seed = v.data.w;
                    float h = p.y;
                    float2 uv = float2(p.x*1.4 + seed, h*2.8 - t*4.6);
                    float bend = noise(uv * .69) - .5;
                    float x = p.x + h * (bend*1.34 + .245*sin(t*7+seed+h*7));
                    float edge = noise(uv+float2(2*bend,0))*.66 +
                        noise(uv*2.7+float2(seed,t*2))*.25 + noise(uv*5.1)*.09;
                    float heat = .89 - abs(x)*1.26 - h*1.07 + (edge-.46)*(.94+h*.97);
                    float a = smoothstep(-.15,.09,heat) * smoothstep(0,.17,h) *
                        (1-smoothstep(.75,1,h)) * (1-smoothstep(.8,1,abs(p.x))) * gain;
                    half3 rgb = lerp(half3(.96,.034,.002),half3(2.5,.41,.006),smoothstep(.02,.28,heat));
                    rgb = lerp(rgb,half3(3.6,2.1,.32),smoothstep(.29,.7,heat));
                    return half4(rgb*a,.84*a);
                }
                // Soft radial sprites or luminous strips with a narrow white core.
                if (v.data.z > .5)
                {
                    float r = dot(p,p);
                    float intensity = pow(saturate(1-r),3)*gain;
                    return half4(v.color.rgb*intensity, intensity*.1);
                }
                float d = abs(p.x);
                float core = 1-smoothstep(.025,.145,d);
                float halo = pow(saturate(1-d),3);
                return half4((v.color.rgb*(halo*1.55+core)+core*.8)*gain,
                             saturate(core*.85+halo*.23)*gain);
            }
            ENDHLSL
        }
    }
}
