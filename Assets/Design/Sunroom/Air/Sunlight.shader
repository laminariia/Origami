Shader "Origami/Sunroom/Sunlight"
{
    Properties
    {
        _Tint ("Scattered light", Color) = (1, .91, .72, 1)
        _Density ("Scattering per metre", Range(0,.35)) = .115
        _Softness ("Soft edge (m)", Range(.002,.055)) = .019
        [HideInInspector] _Jambs ("Clear widths", Vector) = (0,0,0,0)
        [HideInInspector] _Rails ("Clear heights", Vector) = (0,0,0,0)
        [HideInInspector] _Beam ("Direction and window plane", Vector) = (0,0,0,0)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent+10" }
        Pass
        {
            Name "Window light"
            Cull Front ZWrite Off ZTest Always
            Blend One One
            ColorMask RGB
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Tint;
                float _Density, _Softness;
                float4 _Jambs, _Rails, _Beam;
            CBUFFER_END

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float4 ray : TEXCOORD0;
                float3 eye : TEXCOORD1;
            };

            Varyings Vert(float3 positionOS : POSITION)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(positionOS);
                o.eye = TransformWorldToObject(GetCameraPositionWS());
                o.ray = float4(positionOS - o.eye, o.positionCS.w);
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                // t=1 is the exit face of the solid, clipped at the tabletop.
                float depth = SampleSceneDepth(GetNormalizedScreenSpaceUV(i.positionCS));
                float stop = min(1.0, LinearEyeDepth(depth, _ZBufferParams) / i.ray.w);

                // Shear the view ray into the window plane. Its intersections with
                // the two columns and rows give four lit intervals without marching.
                float2 start = i.eye.xy + (i.eye.z - _Beam.z) * _Beam.xy;
                float2 slope = i.ray.xy + i.ray.z * _Beam.xy;
                float2 inv = (step(0.0, slope) * 2.0 - 1.0) / max(abs(slope), 1e-6);
                float4 x = (_Jambs - start.x) * inv.x;
                float4 y = (_Rails - start.y) * inv.y;
                float4 enter = max(0.0, max(min(x.xxzz, x.yyww), min(y.xzxz, y.ywyw)));
                float4 leave = min(stop, min(max(x.xxzz, x.yyww), max(y.xzxz, y.ywyw)));
                float4 span = max(0.0, leave - enter);
                float4 t = saturate(enter + .5 * span);
                float4 u = start.x + slope.x * t;
                float4 v = start.y + slope.y * t;
                float4 margin = min(min(u - _Jambs.xxzz, _Jambs.yyww - u),
                                    min(v - _Rails.xzxz, _Rails.ywyw - v));
                float4 soft = smoothstep(0.0, _Softness, margin);
                float4 height = i.eye.y + i.ray.y * t;
                float4 falloff = smoothstep(_Beam.w, _Beam.w + .19, height);
                float energy = dot(span * soft * falloff, float4(.58, .92, .74, 1.0));
                return half4(_Tint.rgb * (_Density * energy * length(i.ray.xyz)), 0);
            }
            ENDHLSL
        }
    }
}
