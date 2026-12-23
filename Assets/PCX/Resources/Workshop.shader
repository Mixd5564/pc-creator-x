Shader "PCX/Brushed"
{
 Properties { _Power("Power",Range(0,1))=1 }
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
   half _Power;
   CBUFFER_END
   struct Input { float4 position:POSITION; float3 normal:NORMAL; float4 color:COLOR; };
   struct V {float4 pos:SV_POSITION; float3 world:TEXCOORD0; half3 n:TEXCOORD1; half4 color:COLOR; float3 local:TEXCOORD2;};
   V vert(Input i){
    V o;
    o.local=i.position.xyz;
    o.world=TransformObjectToWorld(i.position.xyz);
    o.pos=TransformWorldToHClip(o.world);
    float3 normalOS=dot(i.normal,i.normal)<.001?float3(0,0,-1):i.normal;
    o.n=TransformObjectToWorldNormal(normalOS);
    o.color=i.color;
    return o;
   }
   float rand2(float2 p){float3 p3=frac(p.xyx*.1031);p3+=dot(p3,p3.yzx+33.33);return frac((p3.x+p3.y)*p3.z);}
   half4 frag(V i):SV_Target{
    float3 p=i.world;
    half3 n=normalize(i.n), v=normalize(_WorldSpaceCameraPos-p);
    half k=i.color.a;
    half3 base=i.color.rgb;
    if(k>0.5) return half4(lerp(half3(.09,.12,.15),base*(k-0.5)*11.0,_Power),1);
    half3 l=normalize(half3(-0.45,0.84,-0.6));
    half3 r=reflect(-v,n);
    half3 light=half3(.18,.23,.32)+saturate(dot(l,n))*half3(1.05,1.05,1.1);
    light+=half3(.32,.54,.91)*saturate(dot(n,normalize(half3(1,.25,-.2))));
    half fres=pow(1-saturate(abs(dot(n,v))),4);
    half strip=pow(saturate(1-abs(r.y-.5)*1.45),10);
    float3 q=i.local;
    half3 c=base*light+(strip*.46+fres*.39)*half3(.45,.7,1)*k;
    c*=.53+.66*saturate(p.y*.21);
    c+=half3(.08,.14,.21)*k*pow(saturate(1-abs(r.x+.27+r.y*.11)),12);
    c+=pow(saturate(dot(l,r)),24)*k*.6;
    if(k<.01){
      float2 uv=p.xz;
      float grain=rand2(floor(uv*float2(7,360)));
      c*=.81+grain*.29;
      c*=.38+.62*smoothstep(.72,1.47,length(uv*float2(.45,.89)));
      c+=half3(.008,.066,.123)*exp(-length((uv-float2(2,0))*float2(1.45,.94)));
    }
    else if(k<.06){
      c*=.72+.28*rand2(floor(p.xy*160));
      c+=half3(.01,.058,.103)*exp(-length((p.xy-float2(2,3))*.67));
    }
    else {
      float d=distance(q.xy,float2(-.64,2.88));
      half occlusion=saturate(1-abs(q.z-.5)*1.6);
      c*=1-.56*occlusion*saturate(1.45-d);
      c+=_Power*half3(.004,.085,.12)*exp(-d*2.7)*saturate(1-abs(q.z));
      c+=_Power*half3(.006,.03,.095)*saturate(q.x-1)*saturate(-n.x);
      c+=_Power*half3(.012,.06,.085)*exp(-abs(q.y-1.77)*5)*saturate(-q.z);
      c+=_Power*half3(.005,.047,.07)*saturate(1-abs(q.x-.3)*2)*saturate(1-abs(q.y-3));
      c*=1-.46*saturate(1-abs(q.y-1.19)*3)*saturate(q.z+.95);
    }
    return half4(c,1);
   }
   ENDHLSL
  }
 }
}
