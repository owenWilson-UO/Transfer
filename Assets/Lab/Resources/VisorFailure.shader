Shader "Hidden/Transfer/VisorFailure"
{
    Properties { [PerRendererData] _MainTex("Last exposure", 2D) = "black" {} }
    SubShader
    {
        Tags { "Queue"="Overlay" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off ZWrite Off ZTest Always
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            float _Elapsed;

            struct Varying { float4 position : SV_POSITION; float2 uv : TEXCOORD0; };
            Varying Vertex(float4 position : POSITION, float2 uv : TEXCOORD0)
            {
                Varying o;
                o.position=TransformObjectToHClip(position.xyz);
                o.uv=uv;
                return o;
            }

            float hash(float2 cell)
            {
                float3 h=frac(cell.xyx*float3(.1031,.1030,.0973));
                h+=dot(h,h.yzx+33.33);
                return frac((h.x+h.y)*h.z);
            }

            half4 Fragment(Varying i) : SV_Target
            {
                float t=_Elapsed;
                if(t>=.18) return half4(0,0,0,1-smoothstep(.205,.32,t));

                // The display loses horizontal sync in packets. Hold the
                // offsets for several scans instead of flickering every frame.
                float2 p=i.uv-.5;
                float tick=floor(t*26);
                float squeeze=smoothstep(.065,.16,t);
                float height=lerp(.5,.002,squeeze);
                float mask=1-smoothstep(height,height+.012,abs(p.y));
                float2 uv=float2(i.uv.x,.5+p.y/(2*height));
                float row=floor(uv.y*32);
                float broken=hash(float2(row,tick));
                float slip=hash(float2(floor(uv.y*124),tick+31));
                float drift=smoothstep(.68,1,broken);
                float skew=(hash(float2(row,tick+9))-.5)*drift;
                uv.x+=skew*.26+step(.92,slip)*(slip-.96)*1.8;
                float shift=(.0025+.012*drift+.003*squeeze);
                half3 rgb=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,uv).rgb;
                rgb.r=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,uv+float2(shift,0)).r;
                rgb.b=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,uv-float2(shift,0)).b;

                half luma=dot(rgb,half3(.2126,.7152,.0722));
                half3 ice=half3(.075,.84,1);
                half3 signal=lerp(rgb,luma*ice,.32+.64*squeeze);
                float packet=hash(float2(floor(uv.x*19),floor(uv.y*108)+tick*121));
                signal*=1-.72*step(.88,packet)*step(.42,broken);
                signal+=ice*.24*step(.97,packet)*step(.65,broken);
                signal*=.86+.14*cos(i.position.y*2.0944);
                signal*=1-.68*smoothstep(.25,.67,length(p));
                signal*=mask*(1-.72*squeeze);

                // One dying cyan trace converges to the centre. No white flash.
                float trace=exp2(-abs(p.y)*360)*smoothstep(.092,.15,t);
                float width=.53*(1-smoothstep(.143,.18,t));
                signal+=ice*trace*(1-smoothstep(width,width+.025,abs(p.x)))*.86;
                return half4(signal*(1-smoothstep(.163,.18,t)),1);
            }
            ENDHLSL
        }
    }
}
