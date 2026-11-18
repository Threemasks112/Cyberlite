Shader "Custom/BlackwallVoid"
{
    Properties
    {
        [HDR] _HorizonColor ("Horizon Core Color", Color) = (4.0, 0.35, 0.65, 1.0)
        [HDR] _GridColor ("Data Grid Color", Color) = (1.6, 0.05, 0.12, 1.0)
        [HDR] _FringeColor ("Magenta Edge Fringe", Color) = (1.2, 0.1, 0.55, 1.0)
        _BackgroundColor ("Void Background", Color) = (0.01, 0.0, 0.005, 1.0)
        _GridScale ("Grid Density", Vector) = (45.0, 28.0, 0, 0)
        _ScrollSpeed ("Scroll Speed (X, Y)", Vector) = (0.12, 0.35, 0, 0)
        _HorizonHeight ("Horizon Y Position (0-1)", Range(0.0, 1.0)) = 0.5
        _HorizonThickness ("Horizon Glow Spread", Range(0.005, 0.25)) = 0.045
        _SpikeIntensity ("Data Spike Height", Range(0.0, 0.4)) = 0.16
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Background" }
    Cull Front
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
                float2 uv : TEXCOORD0;
            };

            CBUFFER_START(UnityPerMaterial)
                float4 _HorizonColor;
                float4 _GridColor;
                float4 _FringeColor;
                float4 _BackgroundColor;
                float4 _GridScale;
                float4 _ScrollSpeed;
                float _HorizonHeight;
                float _HorizonThickness;
                float _SpikeIntensity;
            CBUFFER_END

            float hash12(float2 p)
            {
                float3 p3 = frac(float3(p.xyx) * 0.1031);
                p3 += dot(p3, p3.yzx + 33.33);
                return frac((p3.x + p3.y) * p3.z);
            }

            float noise1D(float x)
            {
                float i = floor(x);
                float f = frac(x);
                float u = f * f * (3.0 - 2.0 * f);
                return lerp(hash12(float2(i, 1.0)), hash12(float2(i + 1.0, 1.0)), u);
            }

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionHCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.uv = IN.uv;
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float2 uv = IN.uv;
                float t = _Time.y;

                // 1. Dual scrolling digital lattice (vertical data streams + horizontal scanlines)
                float2 gridUV1 = uv * _GridScale.xy + float2(0.0, -t * _ScrollSpeed.y);
                float2 cell1 = frac(gridUV1);
                float vLine = smoothstep(0.06, 0.0, abs(cell1.x - 0.5));
                float hLine = smoothstep(0.05, 0.0, abs(cell1.y - 0.5));

                // Randomize individual grid cell brightness so it flickers like live data blocks
                float cellID = hash12(floor(gridUV1) + floor(t * 6.0) * 0.01);
                float blockPulse = step(0.78, cellID) * 0.65;

                // Secondary finer vertical interference lines
                float2 gridUV2 = uv * (_GridScale.xy * float2(2.4, 0.6)) + float2(t * _ScrollSpeed.x, t * _ScrollSpeed.y * 0.5);
                float fineV = smoothstep(0.04, 0.0, abs(frac(gridUV2.x) - 0.5)) * 0.5;

                float gridMask = saturate((vLine + hLine * 0.75 + fineV) * (0.45 + blockPulse));

                // 2. Jagged Blackwall horizon band + rising vertical data spikes
                float wave1 = noise1D(uv.x * 24.0 + t * 2.5);
                float wave2 = noise1D(uv.x * 65.0 - t * 4.2) * 0.5;
                float distFromHorizon = abs(uv.y - _HorizonHeight);

                // Asymmetric upward data spikes along the horizon line
                float upwardSpike = max(0.0, uv.y - _HorizonHeight);
                float spikeNoise = noise1D(floor(uv.x * 140.0) + floor(t * 14.0));
                float spikeMask = exp(-upwardSpike / max(0.001, _SpikeIntensity * spikeNoise * (wave1 + wave2)));
                spikeMask *= step(uv.y, _HorizonHeight + _SpikeIntensity * 1.8) * step(_HorizonHeight - 0.03, uv.y);

                float coreGlow = exp(-distFromHorizon / _HorizonThickness);
                float whiteHotCore = exp(-distFromHorizon / (_HorizonThickness * 0.22));

                // 3. Magenta/violet chromatic edge fringe
                float fringeBand = exp(-abs(distFromHorizon - _HorizonThickness * 1.6) / (_HorizonThickness * 1.4));

                // Combine layers
                float3 col = _BackgroundColor.rgb;
                col += _GridColor.rgb * gridMask * (0.35 + coreGlow * 1.4);
                col += _FringeColor.rgb * fringeBand * (0.4 + gridMask * 0.8);
                col += _HorizonColor.rgb * (coreGlow + spikeMask * 0.85);
                col += float3(2.5, 2.2, 2.3) * whiteHotCore; // Triggers URP Bloom for the white-pink center

                return half4(col, 1.0);
            }
            ENDHLSL
        }
    }
}