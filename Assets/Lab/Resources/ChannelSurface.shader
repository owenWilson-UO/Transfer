Shader "Transfer/Channel Surface"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Geometry+10" }
        Pass
        {
            Offset -1,-2
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            float4 _Stage; // formation, peel, electrical, strength
            float4 _Erosion; // direction, amplitude, time, emission
            struct Pixel { float4 clipPos:SV_POSITION; float3 local:TEXCOORD0; };
            Pixel vert(float3 p:POSITION,float3 n:NORMAL)
            {
                Pixel o;
                o.local=p;
                float wobble=sin(p.y*125+_Erosion.z*21)*sin(p.x*137+_Erosion.z*7);
                float heat=(1-_Stage.z)*(1-_Stage.y);
                o.clipPos=TransformObjectToHClip(p+n*(.00036+.0012*heat)+float3(wobble*.0013*heat,0,0));
                return o;
            }
            float2 hash(float2 q)
            {
                q=frac(q*float2(.1031,.11369));
                q+=dot(q,q.yx+33.33);
                return frac((q.xx+q.yx)*q.yx);
            }
            // Difference of the two nearest feature distances forms a
            // continuous network of fissures around cooling islands.
            float crust(float2 p)
            {
                float2 grid=floor(p), d=frac(p);
                float a=4,b=4;
                [unroll] for(int i=-1;i<=1;i++)
                [unroll] for(int j=-1;j<=1;j++)
                {
                    float2 cell=float2(i,j);
                    float2 v=cell+.09+.82*hash(grid+cell)-d;
                    float l=dot(v,v);
                    b=min(b,max(a,l)); a=min(a,l);
                }
                return sqrt(b)-sqrt(a);
            }
            half4 frag(Pixel i):SV_TARGET
            {
                float t=_Erosion.z;
                float h=saturate((i.local.y+.164)/(_Stage.z>.5?.388:.421));
                float2 p=(i.local.xy+float2(.57,-.23)*i.local.z)*61;
                float2 flow=.13*sin(p.yx*2.4+float2(1,-1)*t*5)+.07*sin(p.yx*6-t*3);
                float crack=crust(p+flow+float2(0,-t*1.46));
                float coarse=hash(floor(p*1.9)).x-.5;
                float irregular=(_Stage.z>.5?coarse:crack-.26)*_Erosion.y;
                float build=lerp(-.26,1.26,_Stage.x)-h+irregular;
                float peel=(_Erosion.x<0?1-h:h)+irregular-lerp(-.26,1.26,_Stage.y);
                clip(min(build,peel));
                float edge=1-smoothstep(.0,.067,min(build,peel));
                float3 light;
                if(_Stage.z>.5)
                {
                    float scan=pow(.5+.5*sin(h*431-t*107),5);
                    light=float3(.015,.48,1.45)*(.65+scan+coarse*.68)+float3(.65,2,3)*edge;
                }
                else
                {
                    float cooling=smoothstep(.48,1,_Stage.x);
                    float seam=1-smoothstep(.015,.14,crack);
                    float lava=1-smoothstep(.07,.5,crack*cooling);
                    light=lerp(float3(.083,.012,.008),float3(1.44,.105,.001),lava);
                    light+=float3(1.36,.66,.016)*seam+float3(2,1.16,.26)*edge;
                }
                return half4(light*_Stage.w*_Erosion.w,1);
            }
            ENDHLSL
        }
    }
}
