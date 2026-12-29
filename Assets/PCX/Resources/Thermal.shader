Shader "PCX/Thermal"
{
    Properties { [HDR] _EmissionColor ("Temperature", Color)=(0,0,1,1)
        _BaseColor ("Body", Color)=(0,0,0,1)
        _Vrm("VRM",Vector)=(0,0,0,0)
    }
    SubShader {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _EmissionColor, _BaseColor;
                float4 _Vrm;
            CBUFFER_END
            struct Varyings { float4 positionCS:SV_POSITION; half shade:TEXCOORD0; half hot:TEXCOORD1; };
            Varyings Vert(float3 position:POSITION,float3 normal:NORMAL){
                Varyings o;
                o.positionCS=TransformObjectToHClip(position);
                half3 n=TransformObjectToWorldNormal(normal);
                o.shade=.82h+.18h*saturate(dot(n,half3(-.32,.56,-.76)));
                o.hot=lerp(1,saturate(1.6-distance(TransformObjectToWorld(position),_Vrm.xyz)*1.47),_Vrm.w);
                return o;
            }
            half4 Frag(Varyings i):SV_Target { return half4(lerp(half3(.018,.074,.43),_EmissionColor.rgb+_BaseColor.rgb*i.shade,i.hot)*(0.5h+0.5h*i.shade),1); }
            ENDHLSL
        }
    }
}
