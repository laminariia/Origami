Shader "Origami/Pressed paper"
{
 Properties
 {
  [MainTexture] _BaseMap("Drawing", 2D) = "white" {}
  [MainColor] _BaseColor("Paper tint", Color) = (1,1,1,1)
  _Grain("Pulp", 2D) = "gray" {}
  _Smoothness("Sizing", Range(0,1)) = .18
  [HideInInspector] _Cutoff("Cutoff", Float) = .5
  [HideInInspector] _Cull("Cull", Float) = 2
 }
 SubShader
 {
  Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry"}
  Pass
  {
   Name "Paper"
   Tags { "LightMode"="UniversalForwardOnly" }
   HLSLPROGRAM
   #pragma target 3.5
   #pragma vertex Vert
   #pragma fragment Frag
   #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
   #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
   #pragma multi_compile_fragment _ _LIGHT_COOKIES
   #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
   TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
   TEXTURE2D(_Grain); SAMPLER(sampler_Grain);
   CBUFFER_START(UnityPerMaterial)
   float4 _BaseMap_ST;
   half4 _BaseColor;
   half _Smoothness;
   CBUFFER_END
   struct In { float4 vertex : POSITION; float3 n:NORMAL; float2 uv:TEXCOORD0; float4 a:TEXCOORD1; float4 b:TEXCOORD2; };
   struct V { float4 pos:SV_POSITION; float3 normal:TEXCOORD0; float2 uv:TEXCOORD1; float3 world:TEXCOORD2; float4 a:TEXCOORD3; float4 b:TEXCOORD4; };
   V Vert(In i) {
    V o;
    o.world=TransformObjectToWorld(i.vertex.xyz);
    o.pos=TransformWorldToHClip(o.world);
    o.normal=TransformObjectToWorldNormal(i.n);
    o.uv=i.uv; o.a=i.a; o.b=i.b;
    return o;
   }
   half4 Frag(V i):SV_Target {
    half3 paper=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uv).rgb*_BaseColor.rgb;
    half grain=SAMPLE_TEXTURE2D(_Grain,sampler_Grain,i.uv*1.7).r-.5;
    float4 d=min(i.a,i.b);
    float edge=min(min(d.x,d.y),min(d.z,d.w));
    float pixel=max(.000065,fwidth(edge));
    float fold=1-smoothstep(0,.00048+pixel,edge);
    float lip=1-smoothstep(0,.00011+pixel*.66,edge);
    half3 normal=normalize(i.normal);
    half3 view=GetWorldSpaceNormalizeViewDir(i.world);
    Light sun=GetMainLight(TransformWorldToShadowCoord(i.world),i.world,half4(1,1,1,1));
    half nl=dot(normal,sun.direction);
    half3 sky=max(SampleSH(normal),half3(.16,.14,.12));
    half ao=GetScreenSpaceAmbientOcclusion(GetNormalizedScreenSpaceUV(i.pos)).indirectAmbientOcclusion;
    half3 light=sky*ao+sun.color*(.08+.91*saturate(nl)+.12*saturate(-nl))*lerp(.13,1,sun.shadowAttenuation);
    half sheen=pow(1-saturate(dot(view,normal)),3)*.10;
    half3 color=paper*(light+half3(.065,.046,.023))*(1+grain*.39-fold*.25)+lip*.073+sheen;
    return half4(color,1);
   }
   ENDHLSL
  }
  UsePass "Universal Render Pipeline/Lit/ShadowCaster"
  UsePass "Universal Render Pipeline/Lit/DepthOnly"
  UsePass "Universal Render Pipeline/Lit/DepthNormals"
 }
}
