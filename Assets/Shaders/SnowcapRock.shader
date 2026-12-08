Shader "DarkBrine/Snowcap Rock"
{
 Properties{
  _BaseMap("Rock colour",2D)="white"{}
  _BumpMap("Rock normal",2D)="bump"{}
  _SnowColor("Snow",Color)=(.83,.91,1,1)
  _Coverage("Snow coverage",Range(0,1))=.64
 }
 SubShader{
  Tags{"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque"}
  Pass{
   Tags{"LightMode"="UniversalForward"}
   HLSLPROGRAM
   #pragma vertex Vert
   #pragma fragment Frag
   #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
   #pragma multi_compile_fragment _ _SHADOWS_SOFT
   #pragma multi_compile_fog
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
   TEXTURE2D(_BaseMap);SAMPLER(sampler_BaseMap);
   TEXTURE2D(_BumpMap);SAMPLER(sampler_BumpMap);
   CBUFFER_START(UnityPerMaterial)
   float4 _BaseMap_ST;half4 _SnowColor;half _Coverage;
   CBUFFER_END
   struct A{float4 positionOS:POSITION;float3 normalOS:NORMAL;float4 tangentOS:TANGENT;float2 uv:TEXCOORD0;};
   struct V{float4 pos:SV_POSITION;float3 world:TEXCOORD0;half3 normal:TEXCOORD1;half4 tangent:TEXCOORD2;float2 uv:TEXCOORD3;half fog:TEXCOORD4;};
   V Vert(A a){
    V o;VertexPositionInputs p=GetVertexPositionInputs(a.positionOS.xyz);
    VertexNormalInputs n=GetVertexNormalInputs(a.normalOS,a.tangentOS);
    o.pos=p.positionCS;o.world=p.positionWS;o.normal=n.normalWS;o.tangent=half4(n.tangentWS,a.tangentOS.w*GetOddNegativeScale());o.uv=TRANSFORM_TEX(a.uv,_BaseMap);o.fog=ComputeFogFactor(p.positionCS.z);return o;
   }
   half4 Frag(V i):SV_Target{
    half3 rock=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uv).rgb;
    half3 map=UnpackNormal(SAMPLE_TEXTURE2D(_BumpMap,sampler_BumpMap,i.uv));
    half3 baseN=normalize(i.normal),t=normalize(i.tangent.xyz),b=cross(baseN,t)*i.tangent.w;
    half3 n=normalize(t*map.x+b*map.y+baseN*map.z);
    float grain=sin(i.world.x*.67+sin(i.world.z*.5))*sin(i.world.z*.82+i.world.y*.31);
    float snow=smoothstep(1-_Coverage-.14,1-_Coverage+.16,baseN.y+grain*.09);
    half3 snowTint=_SnowColor.rgb*(.96+sin(i.world.x*18+i.world.z*31)*.025);
    SurfaceData s=(SurfaceData)0;s.albedo=lerp(rock,snowTint*(.68+dot(rock,half3(.21,.72,.07))*.55),snow*.88);s.smoothness=lerp(.22,.36,snow);s.occlusion=1;s.alpha=1;
    InputData d=(InputData)0;d.positionWS=i.world;d.normalWS=normalize(lerp(n,baseN,snow*.28));
    d.viewDirectionWS=GetWorldSpaceNormalizeViewDir(i.world);d.shadowCoord=TransformWorldToShadowCoord(i.world);
    d.bakedGI=max(SampleSH(d.normalWS),half3(.3,.33,.37));d.normalizedScreenSpaceUV=GetNormalizedScreenSpaceUV(i.pos);d.shadowMask=1;
    half4 color=UniversalFragmentPBR(d,s);color.rgb=MixFog(color.rgb,i.fog);return color;
   }
   ENDHLSL
  }
  UsePass "Universal Render Pipeline/Lit/ShadowCaster"
  UsePass "Universal Render Pipeline/Lit/DepthOnly"
 }
}