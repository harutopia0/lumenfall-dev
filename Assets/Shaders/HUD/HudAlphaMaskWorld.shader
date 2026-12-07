Shader "Lumenfall/HUD/AlphaMaskWorld"
{
    Properties
    {
        [PerRendererData] _MainTex ("Liquid Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1, 1, 1, 1)
        _AlphaTex ("Alpha Mask Atlas", 2D) = "white" {}
        _MaskSubRect ("Mask SubRect (u0, v0, uWidth, vHeight)", Vector) = (0, 0, 1, 1)
        _MaskCenter ("Mask World Center (x, y)", Vector) = (0, 0, 0, 0)
        _MaskInvSize ("Mask Inverse World Size (1/w, 1/h)", Vector) = (1, 1, 0, 0)
        _OuterFeather ("Outer Feather Range", Float) = 0.115
        [Toggle] _UseAlphaChannel ("Use Mask Alpha Channel", Float) = 1
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Transparent"
            "RenderType" = "Transparent"
            "RenderPipeline" = "UniversalPipeline"
            "IgnoreProjector" = "True"
            "CanUseSpriteAtlas" = "True"
        }

        Cull Off
        Lighting Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            Name "Universal2D"
            Tags { "LightMode" = "Universal2D" }

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float4 color : COLOR;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
                float2 worldXY : TEXCOORD1;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            TEXTURE2D(_AlphaTex);
            SAMPLER(sampler_AlphaTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                half4 _Color;
                float4 _MaskSubRect;
                float4 _MaskCenter;
                float4 _MaskInvSize;
                float _OuterFeather;
                float _UseAlphaChannel;
            CBUFFER_END

            Varyings Vert(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

                float3 posWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionHCS = TransformWorldToHClip(posWS);
                output.worldXY = posWS.xy;
                output.uv = TRANSFORM_TEX(input.uv, _MainTex);
                output.color = (half4)input.color * _Color;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half4 col = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv) * input.color;

                float2 local01 = (input.worldXY - _MaskCenter.xy) * _MaskInvSize.xy + 0.5;
                float2 delta = (local01 - 0.5) * 2.0;
                float r = length(delta);

                float scaleSample = r > 0.96 ? (0.96 / max(r, 1e-4)) : 1.0;
                float2 edgeSample01 = 0.5 + 0.5 * delta * scaleSample;

                float2 directUv = _MaskSubRect.xy + saturate(local01) * _MaskSubRect.zw;
                float2 edgeUv = _MaskSubRect.xy + saturate(edgeSample01) * _MaskSubRect.zw;

                half4 directSample = SAMPLE_TEXTURE2D(_AlphaTex, sampler_AlphaTex, directUv);
                half4 edgeSample = SAMPLE_TEXTURE2D(_AlphaTex, sampler_AlphaTex, edgeUv);

                half useAlpha = step(0.5h, (half)_UseAlphaChannel);
                half directAlpha = lerp(dot(directSample.rgb, half3(0.299h, 0.587h, 0.114h)), directSample.a, useAlpha);
                half edgeAlpha = lerp(dot(edgeSample.rgb, half3(0.299h, 0.587h, 0.114h)), edgeSample.a, useAlpha);

                half baseAlpha = r <= 0.96 ? directAlpha : edgeAlpha;

                // Match export_alt soul_orb_full_v020000 radial edge falloff and convert Gamma tail to Linear perceptual contrast
                float feather = max(_OuterFeather, 0.0);
                float outerMax = 1.0 + feather;
                float rimT = (feather > 0.001) ? 1.020 : 1.0;
                float rimAlpha = (feather > 0.001) ? 0.19 : 0.0;
                float innerDrop = 1.0 - smoothstep(0.985, rimT, r) * (1.0 - rimAlpha);
                float tOuter = saturate((outerMax - r) / max(outerMax - rimT, 0.001));
                float outerDecay = (feather > 0.001 && tOuter > 0.0001) ? pow(tOuter, 2.15) : 0.0;
                float radialProfile = (r <= rimT) ? innerDrop : (rimAlpha * outerDecay);
                radialProfile *= step(r, outerMax);

                #if !defined(UNITY_COLORSPACE_GAMMA)
                    radialProfile = (radialProfile > 0.0001) ? pow(saturate(radialProfile), 1.9) : 0.0;
                #endif

                col.a *= baseAlpha * (half)radialProfile;
                return col;
            }
            ENDHLSL
        }
    }
}
