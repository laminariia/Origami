Shader "Origami/Window air"
{
    Properties
    {
        _Density("Density",Float)=0.08
        [HideInInspector] _MainTex("Window",2D)="white" {}
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_local _ CONTACT
            #pragma multi_compile_fragment _ _LIGHT_COOKIES
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/LightCookie/LightCookie.hlsl"
            CBUFFER_START(UnityPerMaterial)
            half _Density;
            CBUFFER_END
            struct V {float4 pos:SV_POSITION; float3 world:TEXCOORD0; float2 local:TEXCOORD1;};
            V Vert(float3 p:POSITION)
            {
                V o;
                o.world=TransformObjectToWorld(p);
                o.pos=TransformWorldToHClip(o.world);
                o.local=p.xz;
                return o;
            }
            half4 Frag(V i):SV_Target
            {
                #if defined(CONTACT)
                    half falloff=saturate(1-dot(i.local,i.local));
                    return half4(.024,.012,.033,_Density*falloff*falloff);
                #elif defined(_LIGHT_COOKIES)
                    // Integrate the projected window along a short section of the view ray.
                    // The same world-to-light matrix places both the shafts and the lit wood.
                    float3 view=_WorldSpaceCameraPos-i.world;
                    float3 stride=view*(.019/max(.02,view.y));
                    // Shaft widths follow the vertical panes in Window.png.
                    float u=mul(_MainLightWorldToLight,float4(i.world,1)).x*.5+.5;
                    half bands=1-smoothstep(.005,.046,abs(u-.221));
                    bands+=.67*(1-smoothstep(.002,.019,abs(u-.269)));
                    bands+=.52*(1-smoothstep(.008,.047,abs(u-.375)));
                    bands+=.86*(1-smoothstep(.008,.036,abs(u-.636)));
                    bands+=.46*(1-smoothstep(.003,.014,abs(u-.592)));
                    bands+=.67*(1-smoothstep(.011,.048,abs(u-.789)));
                    half light=0;
                    [unroll] for(int j=0;j<7;j++)
                    {
                        float3 p=i.world+stride*(j-3);
                        half cookie=SampleMainLightCookie(p).r;
                        light+=smoothstep(.34,.98,cookie);
                    }
                    half fade=smoothstep(.15,.38,_WorldSpaceCameraPos.y);
                    fade*=1-smoothstep(-.05,.29,i.world.x);
                    half edge=1-smoothstep(.73,1,max(abs(i.local.x),abs(i.local.y)));
                    return half4(1,.856,.57,_Density*light/7*edge*fade*(.04+bands));
                #else
                    return 0;
                #endif
            }
            ENDHLSL
        }
        Pass
        {
            Name "WindowMask"
            Tags { "LightMode"="WindowMask" }
            Cull Off ZTest Always Blend Off
            HLSLPROGRAM
            #pragma vertex vert_img
            #pragma fragment Mask
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            half4 Mask(v2f_img i):SV_Target
            {
                float2 d=abs(i.uv-.5);
                half border=1-smoothstep(.245,.462,max(d.x,d.y));
                half pane=tex2D(_MainTex,i.uv).r;
                half transmission=lerp(.027,smoothstep(.25,.97,pane),border);
                // The nearby sash is sharper than the leaves outside.
                float2 rail=abs(i.uv-float2(.293,.749));
                half frame=smoothstep(.006,.017,min(rail.x,rail.y));
                transmission*=lerp(1,.24+.76*frame,border);
                return half4(transmission.xxx,1);
            }
            ENDHLSL
        }
    }
}
