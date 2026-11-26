Shader "Lumos/EnemyDissolve"
{
    Properties
    {
        _BaseColor ("Base Color", Color) = (0.05, 0.02, 0.08, 1)
        _EmissionColor ("Edge Emission", Color) = (1, 0.4, 0.1, 1)
        _DissolveAmount ("Dissolve", Range(0, 1)) = 0
        _EdgeWidth ("Edge Width", Range(0, 0.2)) = 0.05
        _NoiseScale ("Noise Scale", Float) = 5.0
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" "RenderPipeline"="UniversalPipeline" }

        Pass
        {
            Name "DissolvePass"
            Tags { "LightMode"="UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float3 worldPos : TEXCOORD2;
            };

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseColor;
                float4 _EmissionColor;
                float _DissolveAmount;
                float _EdgeWidth;
                float _NoiseScale;
            CBUFFER_END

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
                return lerp(lerp(hash(i), hash(i + float2(1,0)), f.x),
                           lerp(hash(i + float2(0,1)), hash(i + float2(1,1)), f.x), f.y);
            }

            Varyings vert(Attributes input)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                o.uv = input.uv;
                o.normalWS = TransformObjectToWorldNormal(input.normalOS);
                o.worldPos = TransformObjectToWorld(input.positionOS.xyz);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float n = noise(i.uv * _NoiseScale);

                // Clip dissolved pixels
                clip(n - _DissolveAmount);

                // Edge glow
                float edge = smoothstep(_DissolveAmount, _DissolveAmount + _EdgeWidth, n);
                float edgeFactor = 1.0 - edge;

                // Simple lighting
                float3 lightDir = normalize(float3(0.5, 1, 0.3));
                float ndl = saturate(dot(i.normalWS, lightDir)) * 0.5 + 0.5;

                float3 color = _BaseColor.rgb * ndl;
                color += _EmissionColor.rgb * edgeFactor * 3.0;

                return half4(color, 1);
            }
            ENDHLSL
        }
    }
    FallBack "Universal Render Pipeline/Lit"
}
