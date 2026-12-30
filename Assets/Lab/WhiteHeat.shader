Shader "Transfer/White Heat"
{
    Properties
    {
        _Heat("Radiance",Range(0,3))=1
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
            float _Heat;
            CBUFFER_END
            struct Pixel
            {
                float4 position : SV_POSITION;
                float2 grind : TEXCOORD0;
                float3 local : TEXCOORD1;
                float3 normal : TEXCOORD2;
                float3 view : TEXCOORD3;
            };
            Pixel Vertex(float3 p:POSITION, float2 uv:TEXCOORD0,float3 n:NORMAL)
            {
                Pixel o;
                o.position=TransformObjectToHClip(p);
                o.grind=uv;
                o.local=p;
                o.normal=TransformObjectToWorldNormal(n);
                o.view=GetWorldSpaceViewDir(TransformObjectToWorld(p));
                return o;
            }
            float hash(float2 p)
            {
                float3 q=frac(p.xyx*float3(.1031,.11369,.13787));
                q+=dot(q,q.yzx+19.19);
                return frac((q.x+q.y)*q.z);
            }
            float scalePattern(float2 p)
            {
                float2 c=floor(p),f=frac(p);
                f=f*f*(3-2*f);
                return lerp(lerp(hash(c),hash(c+float2(1,0)),f.x),
                            lerp(hash(c+float2(0,1)),hash(c+1),f.x),f.y);
            }
            half4 Fragment(Pixel i):SV_Target
            {
                // The oxidation pattern is fixed to the steel. Only its
                // temperature shifts, keeping the bevel optically solid.
                float2 p=i.local.xy*1000;
                float u=saturate(i.grind.x);
                float blade=saturate((p.y-13)/243.6);
                float scale=scalePattern(p*float2(.23,.116));
                float grain=scalePattern(p*float2(.54,.29));
                float streak=scalePattern(p*float2(.088,.025));
                float temper=.5+.5*sin(3.7*_Time.y-7*blade+streak*2);
                float textureHeat=.15*(streak-.5)+.084*(scale-.5)+.034*(grain-.5);
                float heat=.93-.61*u+textureHeat+.038*temper;
                heat+=.07*smoothstep(.61,1,blade);
                heat-=.2*(1-smoothstep(0,.10,blade))*u;
                // Distinct lip, primary bevel, flat and cooler back bevel.
                float facet=round(i.grind.y*4);
                if (facet==2) heat=1;
                else if (facet==1) heat=.99-.81*u+.014*temper+.33*textureHeat+.03*blade;
                else if (facet==4) heat=.18+.32*textureHeat;
                else if (facet==3) heat-=.095;
                else heat-=.03;
                heat=saturate(heat);
                float3 c=lerp(float3(.026,.012,.016),float3(.76,.026,.002),smoothstep(.13,.53,heat));
                c=lerp(c,float3(2.52,.245,.004),smoothstep(.48,.79,heat));
                c=lerp(c,float3(4.4,1.53,.098),smoothstep(.74,.95,heat));
                c=lerp(c,float3(5.1,3.4,1.39),smoothstep(.94,1,heat));
                float facing=abs(dot(normalize(i.normal),normalize(i.view)));
                float glint=.055+.19*pow(1-saturate(facing),2);
                c+=glint*float3(.9,.58,.41)*(.4+.6*grain);
                return half4(c*_Heat,1);
            }
            ENDHLSL
        }
    }
}
