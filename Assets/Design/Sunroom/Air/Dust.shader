Shader "Origami/Sunroom/Dust"
{
    Properties
    {
        _Tint ("Sunlit dust", Color) = (1, .94, .79, 1)
        _Intensity ("Brightness", Range(0,1.5)) = .56
        _Speed ("Drift speed", Range(0,2)) = 1
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent+11" }
        Pass
        {
            Name "Drifting dust"
            Cull Off ZWrite Off ZTest LEqual
            Blend One One
            ColorMask RGB
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Tint;
                float _Intensity, _Speed;
            CBUFFER_END

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half2 uv : TEXCOORD0;
                half glow : TEXCOORD1;
            };

            Varyings Vert(float3 positionOS : POSITION, float2 corner : TEXCOORD0, float4 mote : TEXCOORD1)
            {
                float t = _Time.y * _Speed * mote.y;
                float3 phase = float3(t, .73*t, .57*t) + mote.x * float3(1.0, 3.1, 2.3);
                float3 drift = sin(phase) * float3(.011, .014, .006);
                float3 centreOS = positionOS - float3(.001 * corner, 0) + drift;
                float3 centreVS = TransformWorldToView(TransformObjectToWorld(centreOS));
                // Keep subpixel flecks soft and conserve their integrated brightness.
                float pixel = -2.0 * centreVS.z / (_ScaledScreenParams.y * abs(UNITY_MATRIX_P._m11));
                float radius = max(mote.z, 1.6 * pixel);
                centreVS.xy += corner * radius;
                Varyings o;
                o.positionCS = mul(UNITY_MATRIX_P, float4(centreVS, 1));
                o.uv = corner;
                float coverage = mote.z / radius;
                o.glow = _Intensity * coverage * coverage * mote.w * (.8 + .2 * sin(phase.x + phase.z));
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                half a = saturate(1.0h - dot(i.uv, i.uv));
                return half4(_Tint.rgb * (i.glow * a * a * a), 0);
            }
            ENDHLSL
        }
    }
}
