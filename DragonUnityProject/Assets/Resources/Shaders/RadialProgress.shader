Shader "Custom/RadialProgress"
{
    Properties
    {
        _Progress ("Progress", Range(0, 1)) = 1.0
        _Color ("Fill Color", Color) = (0.22, 0.85, 1.0, 1.0)
        _BgColor ("Background Color", Color) = (0.0, 0.0, 0.0, 0.0)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        LOD 100
        Cull Off
        Lighting Off
        ZWrite Off
        ZTest Always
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
                float2 uv : TEXCOORD0;
            };

            struct v2f
            {
                float4 vertex : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            float _Progress;
            fixed4 _Color;
            fixed4 _BgColor;

            v2f vert(appdata v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float2 p = i.uv * 2.0 - 1.0;
                float r = length(p);

                // Smooth outer circle mask
                float outerAlpha = smoothstep(0.98, 0.88, r);
                if (outerAlpha <= 0.001) discard;

                // Counter-clockwise angle from 12 o'clock (0 at top -> 1 full circle)
                float angle = atan2(-p.x, p.y);
                float normAngle = frac(angle / 6.28318530718);

                float ringMask = smoothstep(0.30, 0.38, r) * smoothstep(0.90, 0.82, r);
                float fillMask = (_Progress > 0.001 ? step(normAngle, _Progress) : 0.0) * ringMask;

                fixed4 col = _BgColor;
                col = lerp(col, _Color, fillMask);
                col.a *= outerAlpha;
                if (col.a <= 0.001) discard;
                return col;
            }
            ENDCG
        }
    }
}

