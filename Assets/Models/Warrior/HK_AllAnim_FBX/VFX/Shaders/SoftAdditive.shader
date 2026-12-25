Shader "LastCitadel/VFX/SoftAdditive"
{
    Properties
    {
        _Tint ("Tint", Color) = (1,1,1,1)
        _Intensity ("Glow intensity", Range(0,5)) = 1.65
        _EdgePower ("Soft edge curve", Range(0.5,4)) = 1.5
    }
    SubShader
    {
        // Unlit pass without RP-specific includes. Intended for Built-in and URP.
        Tags { "Queue"="Transparent+10" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Pass
        {
            Blend SrcAlpha One
            Cull Off
            ZWrite Off
            ZTest LEqual
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 2.0
            #include "UnityCG.cginc"
            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
                float4 color : COLOR;
            };
            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                float4 color : COLOR;
            };
            fixed4 _Tint;
            float _Intensity;
            float _EdgePower;
            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.color = v.color;
                return o;
            }
            half4 frag(v2f i) : SV_Target
            {
                float edge = pow(saturate(1.0-abs(i.uv.x*2.0-1.0)), _EdgePower);
                float core = pow(edge, 4.0);
                float3 col = i.color.rgb * _Tint.rgb * _Intensity * (0.75 + 0.45*core);
                return half4(col, saturate(i.color.a * _Tint.a * edge));
            }
            ENDCG
        }
    }
    Fallback Off
}
