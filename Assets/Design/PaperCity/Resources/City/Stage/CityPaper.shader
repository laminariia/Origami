Shader "Origami/CityPaper"
{
    Properties
    {
        [MainColor] _BaseColor("Paper tint", Color) = (1,1,1,1)
        [MainTexture] _BaseMap("Drawing", 2D) = "white" {}
        _Lift("Spotlight", Float) = 0
        _Fibres("Fibres", Range(0,1)) = 1
        [HideInInspector] _Board("Board scale", Vector) = (0,0,0,0)
        [HideInInspector] _Cull("Cull", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Name "Paper"
            Tags { "LightMode"="UniversalForward" }
            Cull Off
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
                half _Lift, _Fibres;
                float4 _Board;
            CBUFFER_END
            float4 _Footprints[6];
            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            struct Interpolators
            {
                float4 clip : SV_POSITION;
                float3 world : TEXCOORD0;
                float3 normal : TEXCOORD1;
                float2 sheet : TEXCOORD2;
                float2 uv : TEXCOORD3;
            };

            Interpolators Vert(float3 position : POSITION, float3 normal : NORMAL, float2 uv : TEXCOORD0)
            {
                Interpolators o;
                o.world = TransformObjectToWorld(position);
                o.clip = TransformWorldToHClip(o.world);
                o.normal = TransformObjectToWorldNormal(normal);
                o.sheet = position.xz + position.y*float2(.37,.84);
                o.uv = TRANSFORM_TEX(uv, _BaseMap);
                return o;
            }

            float Seed(float2 p)
            {
                float3 v = frac(float3(p.xyx)*float3(.1031,.1030,.0973));
                v += dot(v,v.yzx+33.33);
                return frac((v.x+v.y)*v.z);
            }

            // Fade each thread frequency before it gets smaller than a pixel.
            half Grain(float2 uv)
            {
                float2 base = floor(uv);
                float2 t = frac(uv);
                t = t*t*(3-2*t);
                float a = lerp(Seed(base), Seed(base+float2(1,0)), t.x);
                float b = lerp(Seed(base+float2(0,1)), Seed(base+1), t.x);
                return (lerp(a,b,t.y)-.5)*(1-smoothstep(.35,1.1,length(fwidth(uv))));
            }

            half3 Page(float2 p, half3 c)
            {
                half edge = smoothstep(.44,1.22,length(p*float2(.19,.21)));
                c *= lerp(half3(1,.995,.99),half3(.84,.72,.56),edge);
                float width = max(.013,length(fwidth(p)));
                [unroll] for (int j=0;j<6;j++)
                {
                    float4 actor = _Footprints[j];
                    float2 d = p-actor.xy;
                    float r2 = dot(d,d);
                    c *= 1 - actor.z*(.28*exp2(-r2*6)+.14*exp2(-r2*2));
                    float ring = 1-smoothstep(.013,.013+width,abs(sqrt(r2)-.82));
                    c += actor.w*(half3(.5,.31,.05)*exp2(-r2*1.35) + half3(.53,.19,.015)*ring);
                }
                return c;
            }

            half4 Frag(Interpolators i, FRONT_FACE_TYPE face : FRONT_FACE_SEMANTIC) : SV_Target
            {
                half side = IS_FRONT_VFACE(face, 1, -1);
                half3 n = normalize(i.normal)*side;
                Light key = GetMainLight(TransformWorldToShadowCoord(i.world));
                half3 v = GetWorldSpaceNormalizeViewDir(i.world);
                half3 ink = SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uv).rgb*_BaseColor.rgb;
                if (side < 0) ink = lerp(ink,half3(1,.89,.73),.16);
                half3 bounce = lerp(half3(.41,.30,.29),half3(.41,.48,.56),saturate(n.y*.58+.45));
                half diffuse = saturate(.12 + dot(n,key.direction)*.88);
                half sheen = pow(saturate(dot(n,normalize(key.direction+v))),19);
                half rim = pow(1-saturate(dot(n,v)),3);
                half3 direct = key.color * (.64*diffuse*ink + .045*sheen);
                half3 colour = bounce*ink + direct*key.shadowAttenuation;
                float2 p = i.sheet;
                half pulp = .06*Grain(p*9) + .13*Grain(p*float2(17,44))
                    + .09*Grain(float2(p.x-p.y*.27,p.y+p.x*.27)*float2(72,20));
                colour *= 1 + _Fibres*pulp;
                colour += half3(1,.72,.26)*(_Lift*(.09+.50*rim) + rim*.037);
                if (_Board.x > .5) colour = Page(i.sheet*_Board.xy,colour);
                return half4(colour,1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
    }
}
