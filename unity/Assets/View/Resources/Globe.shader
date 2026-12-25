// One rectangle of longitude and latitude, bent onto a globe of radius 1.
Shader "Earthflow/Globe"
{
    Properties
    {
        _MainTex ("Picture", 2D) = "black" {}
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" }
        Pass
        {
            // The globe is convex and only its front is drawn, so drawing order alone decides what is on top.
            Cull Back
            ZTest Always
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _Bounds; // West, north, width and height, in radians.
            float _Opacity;
            float _GlobeLight; // Below 1 when the wind is on, so that it stands out.

            struct Varyings
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            Varyings vert(float4 vertex : POSITION)
            {
                // The mesh is a flat grid: x runs west to east and y runs north to south, both 0 to 1.
                float longitude = _Bounds.x + vertex.x * _Bounds.z;
                float latitude = _Bounds.y - vertex.y * _Bounds.w;
                float3 ground = float3(cos(latitude) * sin(longitude), sin(latitude), -cos(latitude) * cos(longitude));
                Varyings o;
                o.position = mul(UNITY_MATRIX_VP, float4(ground, 1));
                o.uv = float2(vertex.x, 1 - vertex.y);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                return half4(tex2D(_MainTex, i.uv).rgb * _GlobeLight, _Opacity);
            }
            ENDHLSL
        }
    }
}
