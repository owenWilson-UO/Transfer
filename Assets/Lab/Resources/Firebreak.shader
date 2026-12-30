Shader "Transfer/Firebreak"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-100" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite On
            Offset -1, -1
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct Out { float4 pos:SV_POSITION; float3 surface:TEXCOORD0; };
            float4 _Origin, _Side, _Scale;
            Out Vert(float3 p:POSITION)
            {
                Out o;
                float3 world=TransformObjectToWorld(p);
                o.pos=TransformWorldToHClip(world);
                float3 d=world-_Origin.xyz;
                o.surface=float3(dot(d,_Side.xyz),d.y,dot(d,cross(_Side.xyz,float3(0,1,0))));
                return o;
            }
            float hash(float2 p)
            {
                float3 q=frac(p.xyx*float3(.1031,.11369,.13787));
                q+=dot(q,q.yzx+19.19);
                return frac((q.x+q.y)*q.z);
            }
            float field(float2 p)
            {
                float2 c=floor(p), f=frac(p);
                f=f*f*(3-2*f);
                return lerp(lerp(hash(c),hash(c+float2(1,0)),f.x),
                            lerp(hash(c+float2(0,1)),hash(c+1),f.x),f.y);
            }
            half4 Frag(Out i):SV_Target
            {
                float t=_Origin.w;
                float2 d=i.surface.xy;
                float2 p=(d+i.surface.z*float2(.27,.21))*_Scale.z;
                float grain=field(p*23);
                float islands=.57*field(p*2.8)+.29*field(p*7.1)+.14*grain;
                float distance=length(d*_Scale.xy);
                float front=t*1.56-distance*.88+(islands-.5)*.38+.035*d.y*_Scale.y;
                float mask=smoothstep(-.06,.07,front);
                // An expanding carbon front. The fracture pattern stays on
                // the object even while the heat moves underneath.
                float fracture=abs(islands-.48);
                float vein=1-smoothstep(.003,.037,fracture);
                float edge=1-smoothstep(.005,.18,abs(front-.04));
                float wave=field(p*4-float2(0,_Time.y*3));
                float solid=.839+.098*islands+.068*distance+.019*grain-t;
                clip(solid);
                float lip=1-smoothstep(0,.026,solid);
                float heat=saturate(edge+lip+vein*(.21+.78*wave)*smoothstep(.14,.56,t));
                half3 charred=half3(.072,.037,.028)*(.25+grain*islands*2);
                half3 fire=half3(2.4,.17,.004)*heat*heat+half3(1.6,1.12,.15)*pow(heat,7);
                return half4(charred+fire,mask);
            }
            ENDHLSL
        }
    }
}
