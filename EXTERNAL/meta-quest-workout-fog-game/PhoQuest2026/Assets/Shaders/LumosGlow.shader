Shader "Lumos/LumosGlow"
{
    Properties
    {
        _Color ("Color", Color) = (1, 0.85, 0.3, 0.5)
        _FresnelPower ("Fresnel Power", Range(0.1, 10)) = 3.0
        _PulseSpeed ("Pulse Speed", Float) = 2.0
        _PulseAmount ("Pulse Amount", Range(0, 1)) = 0.3
        _Intensity ("Intensity", Range(0, 5)) = 1.5
    }

    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent+100" "RenderPipeline"="UniversalPipeline" }

        Blend One One // Additive
        ZWrite Off
        Cull Back

        Pass
        {
            Name "GlowPass"

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 normalWS : TEXCOORD0;
                float3 viewDirWS : TEXCOORD1;
            };

            CBUFFER_START(UnityPerMaterial)
                float4 _Color;
                float _FresnelPower;
                float _PulseSpeed;
                float _PulseAmount;
                float _Intensity;
            CBUFFER_END

            Varyings vert(Attributes input)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                o.normalWS = TransformObjectToWorldNormal(input.normalOS);
                float3 worldPos = TransformObjectToWorld(input.positionOS.xyz);
                o.viewDirWS = normalize(GetWorldSpaceViewDir(worldPos));
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float fresnel = pow(1.0 - saturate(dot(i.normalWS, i.viewDirWS)), _FresnelPower);
                float pulse = 1.0 - _PulseAmount + _PulseAmount * sin(_Time.y * _PulseSpeed);

                float3 color = _Color.rgb * fresnel * pulse * _Intensity;
                float alpha = fresnel * _Color.a * pulse;

                return half4(color, alpha);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
