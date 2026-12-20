Shader "Origami/Sunroom/Contact"
{
    Properties
    {
        _Strength ("Contact strength", Range(0,1)) = .74
        [NoScaleOffset] _Mask ("Static contact", 2D) = "black" {}
        [HideInInspector] _Stamp ("Radius / plane / rest / die", Vector) = (0,0,0,0)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent"
               "Queue"="Transparent-40" "DisableBatching"="True" }
        Pass
        {
            Name "Contact"
            Cull Off ZWrite Off ZTest LEqual
            Blend DstColor Zero
            ColorMask RGB
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_Mask);
            SAMPLER(sampler_Mask);
            CBUFFER_START(UnityPerMaterial)
                float4 _Stamp;
                float _Strength;
            CBUFFER_END

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                half density : TEXCOORD1;
            };

            Varyings Vert(float3 positionOS : POSITION)
            {
                Varyings o;
                o.uv = positionOS.xy + .5;
                o.density = _Strength;
                float3 pos = TransformObjectToWorld(positionOS);
                if (_Stamp.x > 0)
                {
                    float3 centre = TransformObjectToWorld(float3(0, 0, 0));
                    float lift = max(0, centre.y - _Stamp.z);
                    float spread = saturate(lift / .042);
                    float2 p = positionOS.xy * 6;
                    o.uv = p / (1 + spread * .42);
                    o.density *= (1 - smoothstep(.015, .068, lift)) / (1 + lift * 55);

                    // Keep the square footprint aligned with a horizontal die edge after a roll.
                    float2 x = TransformObjectToWorldDir(float3(1, 0, 0)).xz;
                    float2 y = TransformObjectToWorldDir(float3(0, 1, 0)).xz;
                    float2 edge = normalize(dot(x, x) > dot(y, y) ? x : y);
                    pos.xz = centre.xz + _Stamp.x * (p.x * edge + p.y * float2(-edge.y, edge.x));
                    pos.y = _Stamp.y + .00008;
                }
                o.positionCS = TransformWorldToHClip(pos);
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                half coverage;
                if (_Stamp.x > 0)
                {
                    half2 d = abs(i.uv);
                    half r = lerp(length(d), max(d.x, d.y), .81h * _Stamp.w);
                    coverage = .63h * (1 - smoothstep(.70h, 1.49h, r))
                             + .37h * (1 - smoothstep(.30h, 2.08h, r));
                }
                else
                    coverage = SAMPLE_TEXTURE2D(_Mask, sampler_Mask, i.uv).r;
                return half4(1 - half3(.93h, .97h, 1) * (i.density * coverage), 1);
            }
            ENDHLSL
        }
    }
}
