Shader "PCX/Orbit"
{
    Properties { _Mode("Surface",Float)=0 }
    SubShader
    {
        Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque"}
        Pass
        {
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float _Mode;
            float4 _OuterPlane, _InnerPlane;
            CBUFFER_END
            struct Input { float3 pos:POSITION; float3 normal:NORMAL; float2 uv:TEXCOORD0; };
            struct V { float4 pos:SV_POSITION; float3 world:TEXCOORD0; float3 local:TEXCOORD1;
                       half3 normal:TEXCOORD2; float2 uv:TEXCOORD3; };
            V vert(Input v){
                V o;
                o.pos=TransformObjectToHClip(v.pos);
                o.world=TransformObjectToWorld(v.pos);
                o.normal=TransformObjectToWorldNormal(v.normal);
                o.local=v.pos;
                o.uv=v.uv;
                return o;
            }
            // Project the halo onto the background without extra transparent geometry.
            float glow(float3 origin,float3 view,float3 axis,float radius){
                float facing=dot(view,axis);
                float t=dot(origin,axis)*sign(facing)/max(abs(facing),.001);
                float error=abs(length(origin-view*t)-radius);
                return exp2(-12*error)*saturate(t)*saturate(9-t);
            }
            half4 frag(V i):SV_Target{
                float3 p=i.local;
                float3 v=normalize(_WorldSpaceCameraPos-i.world);
                float3 n=normalize(i.normal);
                float3 blue=float3(.012,.47,1.0),pink=float3(.96,.055,.47);
                if(_Mode>2.5){
                    // Distant haze and anti-aliased perspective lines on the ground.
                    float horizon=exp(-abs(v.y-.076)*12.0);
                    float3 haze=lerp(blue,pink,smoothstep(-.4,.4,-v.x));
                    float3 c=float3(.002,.004,.022)+haze*(.075*horizon+.12*exp(-6*length(v.xy)));
                    if(_Mode>3.5){
                        float2 uv=p.xz*1.35;
                        float2 g=abs(frac(uv-.5)-.5)/max(fwidth(uv),.0001);
                        float grid=1-smoothstep(.15,.95,min(g.x,g.y));
                        float fade=exp(-.10*max(0,p.z));
                        float pool=exp(-.12*dot(p.xz,p.xz));
                        float3 light=lerp(blue,pink,smoothstep(-2.,2.,p.x));
                        c+=light*(pool*.16+grid*(.16+.42*pool)*fade);
                        c+=blue*exp(-9*abs(length(p.xz)-1.5))*.34;
                        c*=.53+.47*smoothstep(0.,1.4,length(p.xz));
                    }
                    float3 origin=TransformWorldToObject(_WorldSpaceCameraPos);
                    c+=blue*.38*glow(origin,v,_OuterPlane.xyz,1.801);
                    c+=pink*.43*glow(origin,v,_InnerPlane.xyz,1.494);
                    return half4(c,1);
                }
                n*=dot(n,v)<0?-1:1;
                float3 r=reflect(-v,n);
                float fresnel=pow(1-saturate(dot(n,v)),3);
                float key=saturate(dot(n,normalize(float3(-.6,.8,-.4))));
                float rim=saturate(dot(n,normalize(float3(.82,.24,.61))));
                float3 spec=pow(saturate(dot(r,normalize(float3(-.52,.62,-.65)))),22)*float3(2,2.4,3);
                spec+=pow(saturate(1-abs(r.y-.32)),16)*float3(.65,.87,1.1);
                spec+=pow(saturate(1-abs(r.x-.53)),12)*pink*1.7;
                if(_Mode>.5){
                    float3 neon=_Mode<1.5?blue:pink;
                    float a=atan2(p.y,p.x)*.159155+.5;
                    float stripe=step(.13,frac(a*4));
                    float edge=abs(length(p.xy)-(_Mode<1.5?1.801:1.494));
                    float band=1-smoothstep(.008,.028,edge);
                    float3 c=neon*(.19+stripe*(.46+band*1.22))+spec*.45;
                    c+=stripe*band*.5+step(.975,frac(a*20))*.52;
                    return half4(c,1);
                }
                float3 c=float3(.006,.011,.036)+blue*key*key*.48+pink*rim*rim*1.6;
                c+=spec+fresnel*lerp(blue,pink,saturate(n.x+.5))*.8;
                float edge=min(min(i.uv.x,i.uv.y),1-i.uv.x-i.uv.y);
                c+=lerp(blue,pink,saturate(n.x+.55))*(1-smoothstep(0,.026,edge))*.45;
                return half4(c,1);
            }
            ENDHLSL
        }
    }
}
