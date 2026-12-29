Shader "PCX/LightShaft"
{
    Properties
    {
        _Tint("Tint",Color)=(1,1,1,1)
        _Aperture("Opening",Float)=.3
        _Dust("Dust",Float)=0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent-5" }
        Pass
        {
            Cull Off ZWrite Off ZTest LEqual Blend One One
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Tint;
                half _Aperture, _Dust;
            CBUFFER_END
            struct Varyings {
                float4 positionCS : SV_POSITION;
                half2 offset : TEXCOORD0;
                half gain : TEXCOORD1;
            };
            Varyings Vert(float3 positionOS : POSITION, float2 uv : TEXCOORD0)
            {
                Varyings o;
                float3 world;
                if (_Dust>.5) {
                    float phase=positionOS.x*125+positionOS.y*32+_Time.y*.52;
                    world=TransformObjectToWorld(positionOS);
                    world+=float3(sin(phase),cos(phase*.8),sin(phase*.4))*.085;
                    world+=mul((float3x3)UNITY_MATRIX_I_V,float3(uv,0))*(.012+.014*abs(sin(phase)));
                    o.offset=uv;
                    o.gain=.62h;
                } else {
                    // One tapered ribbon, rotated about the beam axis. Fade when viewed end-on.
                    world=TransformObjectToWorld(float3(0,0,positionOS.y));
                    float3 axis=TransformObjectToWorldDir(float3(0,0,1));
                    float3 side=cross(axis,GetWorldSpaceNormalizeViewDir(TransformObjectToWorld(float3(0,0,0))));
                    float width=length(TransformObjectToWorldDir(float3(1,0,0),false));
                    float z=positionOS.y+.5;
                    world+=side*(positionOS.x*width*lerp(_Aperture,1,z)*.82);
                    o.offset=half2(positionOS.x*2,z);
                    o.gain=_Tint.a*.43h;
                }
                o.positionCS=TransformWorldToHClip(world);
                return o;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                half x=i.offset.x,y=i.offset.y;
                half fade=saturate(1-x*x);
                if (_Dust>.5h) fade=saturate(fade-y*y);
                else fade*=saturate(y*9)*(1-y);
                return half4(_Tint.rgb*(fade*fade*i.gain),0);
            }
            ENDHLSL
        }
    }
}
