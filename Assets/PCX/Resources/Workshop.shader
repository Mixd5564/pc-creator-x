Shader "PCX/Brushed"
{
 Properties { _Power("Power",Range(0,1))=1
              _Interior("Garage",Float)=0 }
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
   half _Interior;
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
    if(_Interior>.5){
      half3 ambient=half3(.42,.51,.64)+.52*saturate(n.y)+.14*saturate(-n.z);
      float2 lamp=float2(abs(p.x)-11, fmod(abs(p.z-2.5),13)-6.5);
      float2 bench=float2(fmod(abs(p.x)+7,14)-7,p.y-6.7);
      float edgeAO=saturate((23.9-abs(p.x))*.42)*saturate((20.8-abs(p.z+17))*.58);
      float warm=exp(-length(bench*float2(.21,.24)))*saturate((p.z+10)*.087);
      float daylight=exp(-length(float2(24-abs(p.x),p.z+7))*.127);
      half3 illumination=ambient*(.5+.7*saturate((p.y+8)*.07));
      illumination+=exp(-length(lamp)*.19)*half3(.76,.87,1.15);
      illumination+=warm*(abs(p.x)<7?half3(2.9,1.26,.55):half3(1.42,2,2.52));
      illumination+=daylight*half3(.78,1.41,2.11);
      half3 surface=base*illumination;
      surface+=half3(.31,.43,.59)*(fres*.58+strip*.51)*k;
      if(p.y< -8.51){
        float2 tile=frac(p.xz*.19);
        float seam=min(min(tile.x,tile.y),min(1-tile.x,1-tile.y));
        surface*=lerp(.42,1,smoothstep(.001,.012,seam));
        surface*=.66+.34*rand2(floor(p.xz*26));
        surface*=.14+.86*edgeAO;
        surface*=.31+.69*smoothstep(3,8,-p.z);
        surface*=1-.77*saturate((21-abs(p.z+22))*.43)*saturate((abs(p.x)-16)*.28);
        surface+=half3(.02,.036,.055)*exp(-abs(11-abs(p.x))*.6)*saturate(r.y*2);
      }else{
        surface*=.51+.49*smoothstep(-8.6,-6.8,p.y);
        surface+=half3(.055,.105,.175)*daylight*max(0,n.y);
        if(p.y<.08&&p.y>-.08&&p.z>-3.6)
            surface*=.42+.58*smoothstep(1.8,3.8,length(float2(bench.x,p.z*1.65)));
        if(k<.06)surface*=.74+.26*rand2(floor((p.xy+p.zy)*18));
      }
      return half4(surface,1);
    }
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
