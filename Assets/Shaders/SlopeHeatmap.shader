Shader "Custom/SlopeHeatmap"
{
    Properties
    {
        _MinSlope("Min Slope Angle", Range(0, 90)) = 0
        _MaxSlope("Max Slope Angle", Range(0, 90)) = 45
        _Opacity("Opacity", Range(0, 1)) = 0.7
        _HeightOffset("Height Offset", Range(0, 100)) = 5
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Transparent"
            "Queue" = "Transparent+100"
            "IgnoreProjector" = "True"
        }

        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM

            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct appdata
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 worldPos : TEXCOORD0;
                float2 uv : TEXCOORD1;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            float _MinSlope;
            float _MaxSlope;
            float _Opacity;
            float _HeightOffset;

            v2f vert(appdata v)
            {
                v2f o;

                float3 worldPos = mul(unity_ObjectToWorld, v.vertex).xyz;
                worldPos.y += _HeightOffset;
                o.worldPos = worldPos;
                o.pos = mul(UNITY_MATRIX_VP, float4(worldPos, 1.0));
                o.uv = v.uv;

                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                float slopeDegrees = i.uv.x * 45.0;

                float3 deepBlue = float3(0.118, 0.227, 0.541);
                float3 green = float3(0.133, 0.773, 0.369);
                float3 yellow = float3(0.918, 0.702, 0.031);
                float3 orange = float3(0.976, 0.451, 0.086);
                float3 red = float3(0.863, 0.149, 0.149);

                float3 color;
                if (slopeDegrees < 5)
                    color = deepBlue;
                else if (slopeDegrees < 15)
                    color = lerp(green, yellow, (slopeDegrees - 5) / 10.0);
                else if (slopeDegrees < 25)
                    color = lerp(yellow, orange, (slopeDegrees - 15) / 10.0);
                else if (slopeDegrees < 35)
                    color = lerp(orange, red, (slopeDegrees - 25) / 10.0);
                else
                    color = red;

                float alpha = _Opacity * smoothstep(_MinSlope, _MinSlope + 5, slopeDegrees);

                return float4(color, alpha);
            }

            ENDHLSL
        }
    }
}