Shader "Transfer/Security monitor"
{
    Properties
    {
        _MainTex ("Facility cameras", 2D) = "black" {}
        _SelectedFeed ("Operator camera", Float) = 5
        _FeedStart ("Switch time", Float) = -1
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
                float _SelectedFeed;
                float _FeedStart;
            CBUFFER_END
            struct Input { float4 position : POSITION; float3 uv : TEXCOORD0; };
            struct Output { float4 position : SV_POSITION; float3 uv : TEXCOORD0; };

            Output Vert(Input i)
            {
                Output o;
                o.position=TransformObjectToHClip(i.position.xyz);
                o.uv=i.uv;
                return o;
            }

            float2 grid(float2 p)
            {
                return 1-smoothstep(.0,.055,abs(frac(p+.5)-.5));
            }

            half4 Frag(Output i) : SV_Target
            {
                float2 uv=i.uv.xy;
                float id=round(i.uv.z);
                float t=_Time.y;
                float3 teal=float3(.025,.81,.88);
                float3 gold=float3(1,.32,.033);
                float3 col=float3(.004,.016,.036);
                float2 lines=grid(uv*float2(16,9));
                if(id<6)
                {
                    // Only the operator's upper center screen is switchable.
                    float camera=id==5 ? _SelectedFeed : id;
                    float2 offset=float2(fmod(camera,3),2-floor(camera/3));
                    float2 p=(offset+clamp(uv,.013,.987))/3;
                    float3 view=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,p).rgb;
                    if(camera==7) view*=2.1; // compensate for the dim pod hall
                    float l=dot(view,float3(.23,.66,.11));
                    float3 tint=lerp(float3(.32,.69,1),float3(.13,.94,.73),fmod(camera,2));
                    col+=lerp(l*tint,view,.21)*.78;
                    float2 frame=abs(uv-.5);
                    if(all(frame<float2(.458,.42)) && all(frame>float2(.41,.33)) &&
                        any(frame>float2(.449,.403))) col+=.46*tint;
                    if(id==5)
                    {
                        float age=t-_FeedStart;
                        float sweep=1-smoothstep(.01,.075,abs(1-uv.y-age*5));
                        col+=tint*.26*sweep;
                    }
                    if(uv.y>.82) col*=.14;
                    if(distance((uv-float2(.906,.91))*float2(1.78,1),float2(0,0))<.031)
                        col=gold*(1.3+.6*sin(4*t));
                }
                else
                {
                    col+=teal*.045*(lines.x+lines.y);
                    if(id==6)
                    {
                        // Three sampled signals with a travelling sweep.
                        for(int k=0;k<3;k++)
                        {
                            float x=uv.x*38+t*2+k*3;
                            float wave=.11+.24*k+.037*sin(x)+.066*sin(x*.45)*pow(abs(sin(x*1.44)),5);
                            float level=1-smoothstep(.006,.022,abs(wave-uv.y));
                            col+=level*(k==1?gold:teal)*(.34+.95*frac(uv.x-t*.21));
                        }
                    }
                    else if(id==7)
                    {
                        float band=floor(uv.x*19);
                        float h=.42+.22*sin(band*1.34+t)+.084*sin(band*4.3-t*2);
                        if(uv.y<h && uv.y>.08 && frac(uv.x*19)>.19 && frac(uv.y*16)>.18)
                            col+=(band==9?gold:teal)*.83;
                    }
                    else
                    {
                        float2 q=(uv-float2(.5,.43))*float2(1.78,1);
                        float r=length(q);
                        float ring=grid(float2(r*8,0)).x;
                        float sweep=frac(atan2(q.y,q.x)/6.283+t*.18);
                        if(r<.396) col+=teal*(ring*.46+.38*pow(sweep,6));
                        if(distance(q,float2(.19,.17))<.027 || distance(q,float2(-.23,-.13))<.019) col=gold;
                        if(abs(q.x)>.55 && abs(q.x)<.78 && abs(q.y)<.32 && frac(q.y*16)>.74)
                            col+=teal*(.35+.24*sin(floor(q.y*16)*3+t));
                    }
                }
                float scan=frac(uv.y+t*.14+id*.23);
                col*=.89+.11*sin(uv.y*310)+.26*pow(scan,18);
                return half4(col*1.48,1);
            }
            ENDHLSL
        }
    }
}
