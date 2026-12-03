// Shader της επιφάνειας του νερού: συνδυάζει την αντανάκλαση της σκηνής με απαλούς κυματισμούς, ενισχύει την αντανάκλαση όσο μικραίνει η γωνία θέασης και σβήνει σταδιακά το νερό στο βάθος.
Shader "KinisisLab/Water"
{
    Properties
    {
        _DeepColor ("Deep Color", Color) = (0.01, 0.02, 0.05, 1)
        _FarColor ("Far Color", Color) = (0.10, 0.12, 0.26, 1)
        _FarDensity ("Far Fade", Range(0, 0.1)) = 0.02
        _ReflectionStrength ("Reflection", Range(0, 1)) = 0.85
        _Distortion ("Ripple Distortion", Range(0, 0.05)) = 0.008
        _RippleScale ("Ripple Scale", Range(0.1, 5)) = 1.2
        _RippleSpeed ("Ripple Speed", Range(0, 2)) = 0.35
        [Toggle] _FlipY ("Flip Y", Float) = 1
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _KinisisReflectionTex;
            fixed4 _DeepColor, _FarColor;
            float _FarDensity, _ReflectionStrength, _Distortion, _RippleScale, _RippleSpeed, _FlipY;

            struct appdata
            {
                float4 vertex : POSITION;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float4 screen : TEXCOORD0;
                float3 world : TEXCOORD1;
            };

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.screen = ComputeScreenPos(o.pos);
                o.world = mul(unity_ObjectToWorld, v.vertex).xyz;
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float dist = length(_WorldSpaceCameraPos - i.world);

                // soft ripples
                float t = _Time.y * _RippleSpeed;
                float2 p = i.world.xz * _RippleScale;
                float2 ripple;
                ripple.x = sin(p.x * 1.3 + t) + sin(p.y * 2.1 - t * 0.7) * 0.5;
                ripple.y = sin(p.y * 1.7 + t * 0.8) + sin(p.x * 2.3 + t * 0.5) * 0.5;

                // reflection
                float2 uv = i.screen.xy / i.screen.w;
                if (_FlipY > 0.5) uv.y = 1 - uv.y;
                uv += ripple * _Distortion * saturate(10 / dist);
                float3 refl = tex2D(_KinisisReflectionTex, uv).rgb;

                // stronger reflection at low angles
                float3 viewDir = normalize(_WorldSpaceCameraPos - i.world);
                float fresnel = pow(1 - saturate(viewDir.y), 3);
                float amount = _ReflectionStrength * lerp(0.4, 1.0, fresnel);
                float3 col = lerp(_DeepColor.rgb, refl, amount);

                // fade into the distance
                float fade = 1 - exp(-dist * _FarDensity);
                col = lerp(col, _FarColor.rgb, fade * 0.6);

                return fixed4(col, 1);
            }
            ENDCG
        }
    }
}