Shader "Custom/DiscoTile"
{
    Properties
    {
        _TileColor ("Tile Color", Color) = (0, 0.9, 1, 1)
        _Glow ("Glow Intensity", Float) = 1.0
        _Opacity ("Opacity", Range(0, 1)) = 0.94
    }
    SubShader
    {
        Tags { "Queue"="Transparent-400" "RenderType"="Transparent" "IgnoreProjector"="True" }
        LOD 100
        Cull Back
        ZWrite Off
        ZTest LEqual
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
                float2 uv : TEXCOORD0;
            };

            struct v2f
            {
                float4 vertex : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 worldNormal : TEXCOORD1;
            };

            float4 _TileColor;
            float _Glow;
            float _Opacity;

            v2f vert (appdata v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.worldNormal = UnityObjectToWorldNormal(v.normal);
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float4 tileCol = _TileColor;
                float glow = _Glow;
                float opacity = _Opacity;

                // Top face of the 3D square block
                if (i.worldNormal.y > 0.5)
                {
                    float edgeDist = min(min(i.uv.x, 1.0 - i.uv.x), min(i.uv.y, 1.0 - i.uv.y));
                    float2 centered = i.uv - float2(0.5, 0.5);
                    float radial = saturate(1.0 - length(centered) * 1.6);

                    // Hairline seam between flush tiles (no gap)
                    float bezelMask = smoothstep(0.003, 0.016, edgeDist);
                    // Crisp glowing neon rim along each square's edge
                    float rimMask = smoothstep(0.012, 0.035, edgeDist) * (1.0 - smoothstep(0.04, 0.095, edgeDist));

                    float3 darkBezel = float3(0.018, 0.02, 0.035);
                    float3 innerCore = tileCol.rgb * (0.72 + radial * 0.58) * glow;
                    float hotCenter = saturate((glow - 0.9) * 0.7) * radial * radial;
                    innerCore = lerp(innerCore, float3(1.0, 1.0, 1.0), hotCenter * 0.45);

                    float3 neonRim = lerp(tileCol.rgb, float3(1.0, 1.0, 1.0), 0.32) * (0.9 + glow * 0.7);
                    float3 surface = lerp(darkBezel, innerCore, bezelMask) + neonRim * rimMask * 0.6;

                    float alpha = lerp(0.96, opacity, bezelMask);
                    return fixed4(saturate(surface), saturate(alpha));
                }
                else
                {
                    // 3D side/front bevel walls of the block
                    float topLip = smoothstep(0.62, 0.98, i.uv.y);
                    float sideShade = i.worldNormal.z > 0.2 ? 0.68 : 0.46;
                    float3 sideBase = float3(0.015, 0.018, 0.03) + tileCol.rgb * (sideShade * 0.6 * glow);
                    float3 sideCol = lerp(sideBase, tileCol.rgb * (0.9 * glow), topLip * 0.7);
                    return fixed4(saturate(sideCol), saturate(opacity * 0.97));
                }
            }
            ENDCG
        }
    }
}
