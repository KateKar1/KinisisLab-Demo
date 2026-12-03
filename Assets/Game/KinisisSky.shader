// Shader του νυχτερινού ουρανού: δημιουργεί τη διαβάθμιση του χρώματος από τον ορίζοντα προς τα πάνω, μια απαλή λάμψη στον ορίζοντα και αστέρια σε τυχαίες θέσεις, χωρίς τη χρήση εικόνας.
Shader "KinisisLab/NightSky"
{
    Properties
    {
        _ZenithColor   ("Zenith", Color) = (0.015, 0.03, 0.08, 1)
        _HorizonColor  ("Horizon", Color) = (0.08, 0.14, 0.30, 1)
        _GlowColor     ("Horizon Glow", Color) = (0.22, 0.20, 0.42, 1)
        _GlowHeight    ("Glow Height", Range(0.01, 0.5)) = 0.10
        _BelowColor    ("Below Horizon", Color) = (0.008, 0.015, 0.04, 1)
        _StarDensity   ("Star Density", Range(50, 600)) = 280
        _StarAmount    ("Star Amount", Range(0, 0.02)) = 0.004
        _StarBrightness("Star Brightness", Range(0, 4)) = 1.6
    }

    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off
        ZWrite Off

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            fixed4 _ZenithColor, _HorizonColor, _GlowColor, _BelowColor;
            float _GlowHeight, _StarDensity, _StarAmount, _StarBrightness;

            struct appdata
            {
                float4 vertex : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 dir : TEXCOORD0;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            v2f vert (appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.pos = UnityObjectToClipPos(v.vertex);
                o.dir = v.vertex.xyz;
                return o;
            }

            float Hash (float3 p)
            {
                return frac(sin(dot(p, float3(12.9898, 78.233, 45.164))) * 43758.5453);
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float3 d = normalize(i.dir);
                float h = d.y;

                // sky gradient
                float3 col;
                if (h >= 0)
                    col = lerp(_HorizonColor.rgb, _ZenithColor.rgb, pow(saturate(h), 0.5));
                else
                    col = lerp(_HorizonColor.rgb * 0.5, _BelowColor.rgb, saturate(-h * 5));

                // horizon glow
                col += _GlowColor.rgb * exp(-abs(h) / _GlowHeight);

                // stars
                float3 grid = d * _StarDensity;
                float3 cell = floor(grid);
                float isStar = step(1.0 - _StarAmount, Hash(cell));
                float3 local = frac(grid) - 0.5;
                float shape = saturate(1.0 - length(local) * 2.5);
                float size = 0.4 + 0.6 * Hash(cell + 7.0);
                float above = saturate((h - 0.03) * 6);
                col += isStar * shape * shape * size * _StarBrightness * above;

                return fixed4(col, 1);
            }
            ENDCG
        }
    }
    Fallback Off
}