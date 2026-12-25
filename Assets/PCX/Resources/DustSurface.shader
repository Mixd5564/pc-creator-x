Shader "PCX/DustSurface"
{
    Properties
    {
        _BaseColor("Tint",Color)=(1,1,1,1)
        _BaseMap("Surface",2D)="white"{}
        _Metallic("Metal",Range(0,1))=0
        _Smoothness("Smoothness",Range(0,1))=.3
        _BumpMap("Normal",2D)="bump"{}
        _BumpScale("Normal strength",Float)=1
        _Cull("Cull",Float)=2
        _ZWrite("Depth",Float)=1
        _DustMap("Dust",2D)="white"{}
        _ZoneMap("Coverage",2D)="white"{}
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex LitPassVertex
            #pragma fragment DustFragment
            #pragma multi_compile_local _ _NORMALMAP
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BOX_PROJECTION
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitForwardPass.hlsl"

            float4x4 _PCXWorldToCase;
            TEXTURE2D(_DustMap); SAMPLER(sampler_DustMap);
            TEXTURE2D(_ZoneMap); SAMPLER(sampler_ZoneMap);

            half4 DustFragment(Varyings input):SV_Target
            {
                SurfaceData surface;
                InitializeStandardLitSurfaceData(input.uv,surface);
                float3 p=mul(_PCXWorldToCase,float4(input.positionWS,1)).xyz;
                // Oblique projection keeps the grain visible on horizontal and vertical faces.
                float2 uv=p.xy+float2(.63,-.52)*p.z;
                half4 dust=SAMPLE_TEXTURE2D(_DustMap,sampler_DustMap,uv*.43);
                half mask=SAMPLE_TEXTURE2D(_ZoneMap,sampler_ZoneMap,p.xy/5+float2(.5,.04)).r;
                half top=saturate(input.normalWS.y);
                // Exposed trim collects less than the recessed tray and upward facing fins.
                half trim=max(smoothstep(1.91,2.07,abs(p.x)),smoothstep(2.01,2.16,abs(p.y-2.32)));
                half tray=smoothstep(.57,.77,p.z);
                half settlement=lerp(.75h,.29h,max(trim,.72h*tray));
                half amount=saturate(mask*(settlement+.42h*top)*dust.a*1.17h);
                surface.albedo=lerp(surface.albedo,dust.rgb,amount);
                surface.metallic*=1-amount;
                surface.smoothness*=1-.88h*amount;
                InputData lighting;
                InitializeInputData(input,surface.normalTS,lighting);
                InitializeBakedGIData(input,lighting);
                return UniversalFragmentPBR(lighting,surface,IsSpecularSetup(),UseSpecularHighlights(),
                    false,false,ReceiveShadows(),false,UseEnvironmentReflections());
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
    }
}
