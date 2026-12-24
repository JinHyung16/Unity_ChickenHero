Shader "Chicken/FxToon"
{
    Properties
    {
        [MainTexture] _MainTex ("Heat", 2D) = "white" {}
        _Glow ("Glow", Range(0, 1)) = 0.3
        _Core ("White Core", Range(0, 1)) = 1
        [Toggle] _Soft ("Soft Fade", Float) = 0
        _Edge ("Edge Sharpness", Range(1, 12)) = 3
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" "PreviewType" = "Plane" }
        Cull Off
        ZWrite Off
        Blend One OneMinusSrcAlpha

        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                half _Glow;
                half _Core;
                half _Edge;
                half _Soft;
            CBUFFER_END

            struct Input { float3 position : POSITION; half4 color : COLOR; float2 uv : TEXCOORD0; };
            struct Output { float4 position : SV_POSITION; half4 color : COLOR; float2 uv : TEXCOORD0; };

            Output Vert(Input v)
            {
                Output o;
                o.position = TransformObjectToHClip(v.position);
                o.color = v.color * unity_SpriteColor;
                o.uv = v.uv;
                return o;
            }

            half4 Frag(Output i) : SV_Target
            {
                half heat = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv).r;
                half left = saturate((heat - (1.0h - i.color.a)) / max(i.color.a, 0.001h));
                half alpha = saturate(left * _Edge) * saturate(i.color.a * 4.0h);
                left = lerp(left, heat, _Soft);
                alpha = lerp(alpha, saturate(heat * _Edge) * i.color.a, _Soft);
                half3 rim = i.color.rgb * lerp(i.color.rgb, 1.0h, 0.25h);
                half3 body = lerp(rim, i.color.rgb, saturate(heat * 2.0h));
                body = lerp(body, 1.0h, saturate((left - 0.55h) * 2.5h) * _Core);
                return half4(body * alpha, alpha * (1.0h - _Glow));
            }
            ENDHLSL
        }
    }
}
