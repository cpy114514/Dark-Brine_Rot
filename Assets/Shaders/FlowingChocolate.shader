Shader "DarkBrine/Flowing Chocolate"
{
    Properties
    {
        _BaseColor("Chocolate",Color)=(0.24,0.075,0.027,1)
        _FoamColor("Aerated chocolate",Color)=(0.46,0.245,0.105,1)
        _Smoothness("Gloss",Range(0,1))=.84
        _FlowSpeed("Flow speed",Float)=1
        _Pool("Pool",Float)=0
        _FlowTime("Preview time",Float)=0
        _Impact("Impact",Vector)=(0,5.6,0,0)
    }
    SubShader
    {
        Tags{"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry"}
        Cull Off
        Pass
        {
            Name "Chocolate"
            Tags{"LightMode"="UniversalForward"}
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            CBUFFER_START(UnityPerMaterial)
            half4 _BaseColor,_FoamColor;
            half _Smoothness,_FlowSpeed,_Pool;
            float _FlowTime;
            float4 _Impact;
            CBUFFER_END
            struct Attributes{float4 positionOS:POSITION;float3 normalOS:NORMAL;float4 tangentOS:TANGENT;float2 uv:TEXCOORD0;half4 color:COLOR;};
            struct Varyings{float4 positionCS:SV_POSITION;float3 positionWS:TEXCOORD0;half3 normalWS:TEXCOORD1;half4 tangentWS:TEXCOORD2;float2 uv:TEXCOORD3;half4 color:TEXCOORD4;half fog:TEXCOORD5;};
            float Hash(float2 p){return frac(sin(dot(p,float2(127.1,311.7)))*43758.5453);}
            float Noise(float2 p)
            {
                float2 i=floor(p),f=frac(p);f=f*f*(3-2*f);
                return lerp(lerp(Hash(i),Hash(i+float2(1,0)),f.x),lerp(Hash(i+float2(0,1)),Hash(i+1),f.x),f.y);
            }
            float Height(float2 p)
            {
                float t=_FlowTime*_FlowSpeed;
                float2 q=p-float2(.05,t);
                if(_Pool>.5)
                {
                    float radius=length(p-_Impact.xy);
                    return sin(radius*7-t*3)*.035+Noise(p*3+float2(t*.08,-t*.1))*.08;
                }
                float ribbons=sin(q.x*7+Noise(q*float2(1.4,.55))*5+sin(q.y*.8+q.x*2)*1.2);
                return ribbons*.12+sin(q.x*19+q.y*1.7)*.018+Noise(q*float2(5,1.3))*.08;
            }
            Varyings Vert(Attributes a)
            {
                Varyings o;
                float wave=sin(a.uv.y*2-_FlowTime*_FlowSpeed*3+a.uv.x*1.7)*.22+sin(a.uv.y*4-_FlowTime*2+a.uv.x*.8)*.08;
                a.positionOS.xyz+=a.normalOS*wave*lerp(1,.08,_Pool);
                VertexPositionInputs p=GetVertexPositionInputs(a.positionOS.xyz);
                VertexNormalInputs n=GetVertexNormalInputs(a.normalOS,a.tangentOS);
                o.positionCS=p.positionCS;o.positionWS=p.positionWS;o.normalWS=n.normalWS;
                o.tangentWS=half4(n.tangentWS,a.tangentOS.w*GetOddNegativeScale());
                o.uv=a.uv;o.color=a.color;o.fog=ComputeFogFactor(p.positionCS.z);
                return o;
            }
            half4 Frag(Varyings i,bool front:SV_IsFrontFace):SV_Target
            {
                float2 uv=i.uv;

                float h=Height(uv);
                float dx=(Height(uv+float2(.035,0))-h)/.035;
                float dy=(Height(uv+float2(0,.035))-h)/.035;
                half3 n=normalize(i.normalWS)*(front?1:-1);
                half3 t=normalize(i.tangentWS.xyz),b=normalize(cross(n,t))*i.tangentWS.w;
                n=normalize(n-t*dx*.18-b*dy*.18);
                half froth=i.color.r*smoothstep(.47,.78,Noise(uv*1.7-float2(0,_FlowTime*.7)))*.55;
                half variation=.985+sin(uv.x*5+sin(uv.y-_FlowTime*_FlowSpeed)*.5)*.015;
                SurfaceData surface=(SurfaceData)0;
                surface.albedo=lerp(_BaseColor.rgb*variation,_FoamColor.rgb,froth);
                surface.metallic=0;surface.specular=half3(.04,.04,.04);
                surface.smoothness=lerp(_Smoothness,.52,froth);surface.normalTS=half3(0,0,1);surface.occlusion=1;surface.alpha=1;
                InputData input=(InputData)0;
                input.positionWS=i.positionWS;input.normalWS=n;
                input.viewDirectionWS=GetWorldSpaceNormalizeViewDir(i.positionWS);
                input.shadowCoord=TransformWorldToShadowCoord(i.positionWS);
                input.bakedGI=max(SampleSH(n),half3(.22,.25,.30));input.normalizedScreenSpaceUV=GetNormalizedScreenSpaceUV(i.positionCS);
                input.shadowMask=half4(1,1,1,1);
                half4 color=UniversalFragmentPBR(input,surface);
                half3 view=input.viewDirectionWS;
                half fresnel=pow(1-saturate(dot(n,view)),4);
                half3 reflection=reflect(-view,n);
                half sheen=pow(saturate(dot(reflection,normalize(half3(-.35,.7,.45)))),12);
                half softbox=pow(saturate(dot(reflection,normalize(half3(.35,.35,.86)))),24);
                half amber=pow(saturate(dot(reflection,normalize(half3(-.6,.3,.4)))),8);
                color.rgb+=half3(.83,.79,.73)*(.045+fresnel*.13+sheen*.28+softbox*.26)*_Smoothness;
                color.rgb+=_BaseColor.rgb*(.30+amber*.18);
                color.rgb=MixFog(color.rgb,i.fog);
                return color;
            }
            ENDHLSL
        }
    }
}
