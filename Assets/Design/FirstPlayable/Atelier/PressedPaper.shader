Shader "Origami/Pressed paper"
{
 Properties
 {
  [MainTexture] _BaseMap("Drawing", 2D) = "white" {}
  [MainColor] _BaseColor("Paper tint", Color) = (1,1,1,1)
  _Foil("Lettering", 2D) = "black" {}
  _Stamp("Centre, width and height", Vector) = (0,0,0,0)
  _Axes("Paper axes", Vector) = (1,0,0,1)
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
   TEXTURE2D(_Foil); SAMPLER(sampler_Foil);
   CBUFFER_START(UnityPerMaterial)
   float4 _BaseMap_ST, _Stamp, _Axes;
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
    if(_Stamp.z>0) {
     float2 offset=i.uv-_Stamp.xy;
     // Older saves store the height of the original lettering. Shine uses a square canvas.
     float2 uv=float2(dot(offset,_Axes.xy),dot(offset,_Axes.zw))/_Stamp.zz+.5;
     half4 foil=SAMPLE_TEXTURE2D(_Foil,sampler_Foil,uv);
     if(any(abs(uv-.5)>.5)) foil.a=0;
     // Derive the foil's groove direction from the printed UVs. It follows
     // the sticker through every fold, including turns about the surface normal.
     float2 dx=ddx(uv), dy=ddy(uv);
     float3 along=ddx(i.world)*dy.y-ddy(i.world)*dx.y;
     along*=sign(dx.x*dy.y-dy.x*dx.y)*rsqrt(max(dot(along,along),1e-20));
     float3 halfDir=SafeNormalize((float3)view+sun.direction);
     float incidence=dot(halfDir,along)+.28*dot(halfDir,cross(normal,along));
     float phase=.78*uv.x+.22*uv.y+1.85*incidence;
     half3 rainbow=.5+.5*cos(6.28318*(phase+float3(0,.33,.67)));
     half glint=pow(saturate(1-abs(.78*uv.x+.22*uv.y-.5+1.3*incidence)),16);
     half3 direct=sun.color*saturate(nl)*lerp(.13,1,sun.shadowAttenuation);
     half3 printColor=foil.rgb*(.25+.64*sky*ao+direct*(.26+.76*rainbow));
     printColor+=direct*(.34*glint+.16*pow(saturate(dot(normal,halfDir)),36));
     color=lerp(color,printColor,foil.a);
    }
    return half4(color,1);
   }
   ENDHLSL
  }
  UsePass "Universal Render Pipeline/Lit/ShadowCaster"
  UsePass "Universal Render Pipeline/Lit/DepthOnly"
  UsePass "Universal Render Pipeline/Lit/DepthNormals"
 }
}
