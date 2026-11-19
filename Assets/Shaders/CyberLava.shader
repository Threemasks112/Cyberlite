Shader "Custom/CyberLava"
{
    Properties
    {
        [HDR] _CoreLavaColor ("Molten Core Color", Color) = (4.5, 0.75, 0.08, 1.0)
        [HDR] _MidLavaColor ("Mid Magma Color", Color) = (2.2, 0.15, 0.02, 1.0)
        _CrustColor ("Cooled Crust Color", Color) = (0.06, 0.015, 0.015, 1.0)
        _Scale ("Lava Flow Scale", Float) = 6.0
        _FlowSpeed ("Flow Speed (X, Y)", Vector) = (0.15, 0.08, 0, 0)
        _Turbulence ("Boiling Distortion", Range(0.0, 2.0)) = 0.85
        _CrustThreshold ("Crust Coverage", Range(0.1, 0.9)) = 0.52
        _PulseSpeed ("Heat Pulse Speed", Float) = 2.0
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        LOD 100

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float3 worldPos : TEXCOORD0;
            };

            CBUFFER_START(UnityPerMaterial)
                float4 _CoreLavaColor;
                float4 _MidLavaColor;
                float4 _CrustColor;
                float _Scale;
                float4 _FlowSpeed;
                float _Turbulence;
                float _CrustThreshold;
                float _PulseSpeed;
            CBUFFER_END

            float hash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            float valueNoise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                float2 u = f * f * (3.0 - 2.0 * f);

                float a = hash21(i);
                float b = hash21(i + float2(1.0, 0.0));
                float c = hash21(i + float2(0.0, 1.0));
                float d = hash21(i + float2(1.0, 1.0));

                return lerp(lerp(a, b, u.x), lerp(c, d, u.x), u.y);
            }

            // Fractal Brownian Motion for organic molten eddies
            float fbm(float2 p)
            {
                float total = 0.0;
                float amp = 0.5;
                for (int i = 0; i < 4; i++)
                {
                    total += valueNoise(p) * amp;
                    p = p * 2.03 + float2(17.1, 31.7);
                    amp *= 0.5;
                }
                return total;
            }

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionHCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.worldPos = TransformObjectToWorld(IN.positionOS.xyz);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float t = _Time.y;
                // Use world-space XZ coordinates so scaling the pit plane never stretches the lava
                float2 uv = IN.worldPos.xz * (_Scale * 0.1);

                // Domain warping for swirling convection currents
                float2 warp;
                warp.x = fbm(uv + t * _FlowSpeed.xy);
                warp.y = fbm(uv + float2(5.2, 1.3) - t * _FlowSpeed.yx * 0.8);

                float magma = fbm(uv + warp * _Turbulence + t * _FlowSpeed.xy * 0.5);

                // Subtle heat breathing pulse
                float pulse = 0.9 + 0.1 * sin(t * _PulseSpeed + magma * 6.2831);

                // Separate dark crust plates from glowing molten fissures
                float crackMask = smoothstep(_CrustThreshold - 0.12, _CrustThreshold + 0.18, magma);
                float hotCoreMask = smoothstep(_CrustThreshold + 0.12, _CrustThreshold + 0.35, magma);

                float3 col = lerp(_CrustColor.rgb, _MidLavaColor.rgb, crackMask);
                col = lerp(col, _CoreLavaColor.rgb * pulse, hotCoreMask);

                return half4(col, 1.0);
            }
            ENDHLSL
        }
    }
}