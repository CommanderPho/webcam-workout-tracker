Shader "Lumos/FogVolumetric"
{
    Properties
    {
        _BaseColor ("Base Color", Color) = (0.15, 0.05, 0.2, 0.8)
        _EdgeColor ("Edge Glow Color", Color) = (0.4, 0.1, 0.6, 1)
        _ScrollSpeed ("Scroll Speed", Float) = 0.1
        _NoiseScale ("Noise Scale", Float) = 2.0
        _Density ("Fog Density", Range(0, 2)) = 1.0
        _EdgeGlowWidth ("Edge Glow Width", Range(0, 1)) = 0.2
        _PulseSpeed ("Pulse Speed", Float) = 0.5
    }

    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" }
        LOD 100

        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off

        Pass
        {
            Name "FogPass"
            Tags { "LightMode"="UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 worldPos : TEXCOORD1;
            };

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseColor;
                float4 _EdgeColor;
                float _ScrollSpeed;
                float _NoiseScale;
                float _Density;
                float _EdgeGlowWidth;
                float _PulseSpeed;
            CBUFFER_END

            // Simple hash-based noise
            float hash(float2 p)
            {
                float3 p3 = frac(float3(p.xyx) * float3(.1031, .1030, .0973));
                p3 += dot(p3, p3.yzx + 33.33);
                return frac((p3.x + p3.y) * p3.z);
            }

            float noise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);

                float a = hash(i);
                float b = hash(i + float2(1, 0));
                float c = hash(i + float2(0, 1));
                float d = hash(i + float2(1, 1));

                return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
            }

            float fbm(float2 p)
            {
                float val = 0.0;
                float amp = 0.5;
                for (int i = 0; i < 3; i++)
                {
                    val += noise(p) * amp;
                    p *= 2.0;
                    amp *= 0.5;
                }
                return val;
            }

            Varyings vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = input.uv;
                output.worldPos = TransformObjectToWorld(input.positionOS.xyz);
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                float2 uv = input.uv;
                float time = _Time.y;

                // Multi-layer scrolling noise
                float2 noiseUV1 = uv * _NoiseScale + float2(time * _ScrollSpeed, 0);
                float2 noiseUV2 = uv * _NoiseScale * 1.5 + float2(0, time * _ScrollSpeed * 0.7);

                float n1 = fbm(noiseUV1);
                float n2 = fbm(noiseUV2);
                float combinedNoise = (n1 + n2) * 0.5;

                // Vertical gradient — thicker at bottom
                float vertGrad = 1.0 - uv.y * 0.6;

                // Density
                float density = combinedNoise * vertGrad * _Density;

                // Pulsing
                float pulse = 0.9 + 0.1 * sin(time * _PulseSpeed);
                density *= pulse;

                // Edge glow at boundary
                float edgeFactor = smoothstep(0.0, _EdgeGlowWidth, uv.y);
                float4 edgeGlow = _EdgeColor * (1.0 - edgeFactor) * 0.5;

                // Final color
                float4 color = _BaseColor;
                color.rgb += edgeGlow.rgb;
                color.a = saturate(density * _BaseColor.a);

                return color;
            }
            ENDHLSL
        }
    }
    FallBack "Universal Render Pipeline/Unlit"
}
