Shader "Transfer/Charge Glass"
{
    Properties { _Cells("Cell energy and capacity", Vector) = (0,0,0,0) }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float4 _Cells;
            CBUFFER_END
            struct Pixel
            {
                float4 pos:SV_POSITION;
                float2 cut:TEXCOORD0;
                half3 normal:TEXCOORD1;
                float3 eye:TEXCOORD2;
                float3 local:TEXCOORD3;
            };
            Pixel Vert(float3 pos:POSITION, float3 n:NORMAL, float2 uv:TEXCOORD0)
            {
                Pixel o;
                o.pos=TransformObjectToHClip(pos);
                o.cut=uv;
                o.normal=TransformObjectToWorldNormal(n);
                o.eye=GetWorldSpaceViewDir(TransformObjectToWorld(pos));
                o.local=pos;
                return o;
            }

            half4 Frag(Pixel p):SV_Target
            {
                float id=round(p.cut.x);
                half3 n=normalize(p.normal), v=normalize(p.eye);
                Light sun=GetMainLight();
                half rim=pow(1-saturate(dot(v,n)),3);
                half glint=pow(saturate(dot(n,normalize(sun.direction+v))),22);
                half3 metal=id< -1.5?half3(.085,.116,.16):id<-.5?half3(.31,.386,.46):half3(.019,.03,.052);
                if(id<-2.5) metal=id<-3.5?half3(.78,.72,.59):half3(.86,.31,.076);
                half3 ambient=max(half3(.11,.13,.17),SampleSH(n));
                half3 shell=metal*(ambient+.32*sun.color*saturate(dot(n,sun.direction)))+
                    (glint*.27+rim*.11)*(id<-.5?1:.3);
                if(id<.5) return half4(shell,1);
                float cell=id>6.5?1:id>3.5?id-3:id;
                float energy=cell==1?_Cells.x:cell==2?_Cells.y:_Cells.z;
                float u=saturate(p.cut.y);
                // Cold, sealed sockets have no pilot color until installed.
                half3 glass=shell*.55+glint*.22+rim*.047;
                if(cell>_Cells.w)
                {
                    // Recessed thermoceramic window, cool even in a bright room.
                    if(id>6.5) glass=half3(.079,.044,.033)+rim*.108+glint*.12;
                    else glass+=half3(.014,.023,.031)*sin(3.14159*u);
                    return half4(glass,1);
                }
                half3 light;
                if(id>6.5)
                {
                    float grain=sin(dot(p.local,float3(412,190,873)))*.04;
                    float core=sin(3.14159*u)+grain;
                    light=lerp(half3(1.6,.108,.004),half3(2.95,.63,.026),smoothstep(0,.49,core));
                    light=lerp(light,half3(3.8,2.55,1.32),smoothstep(.53,.93,core));
                }
                else if(id>3.5)
                {
                    half core=sin(saturate(u)*3.14159);
                    light=lerp(half3(.145,.006,1.48),half3(.79,.31,4.25),core);
                    light+=half3(.48,.29,.62)*pow(saturate(core),9);
                }
                else
                {
                    light=lerp(half3(.005,.15,.99),half3(.008,.88,3.9),1-smoothstep(.56,1,u));
                    light+=half3(1.72,1.56,.89)*(1-smoothstep(.10,.52,u));
                }
                half pilot=id>6.5?.017:.024;
                return half4(lerp(glass,light+glint*.3,max(energy,pilot)),1);
            }
            ENDHLSL
        }
    }
}
