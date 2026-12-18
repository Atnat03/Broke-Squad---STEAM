Shader "Custom/PaintSplat"
{
    Properties { }
    SubShader
    {
        Cull Off ZWrite Off ZTest Off
        Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            float3 _HitPos;
            float  _Radius;
            float  _Hardness;
            float4 _Color;

            struct appdata { float4 vertex : POSITION; float2 uv2 : TEXCOORD1; };
            struct v2f     { float4 pos : SV_POSITION; float3 worldPos : TEXCOORD0; };

            v2f vert (appdata v)
            {
                v2f o;
                o.worldPos = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.pos = float4(v.uv2 * 2 - 1, 0, 1);
                #if UNITY_UV_STARTS_AT_TOP
                    o.pos.y = -o.pos.y;
                #endif
                return o;
            }

            float4 frag (v2f i) : SV_Target
            {
                float d = distance(i.worldPos, _HitPos);
                float a = 1 - smoothstep(_Radius * _Hardness, _Radius, d);
                return float4(_Color.rgb, a);
            }
            ENDCG
        }
    }
}