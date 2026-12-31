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
            #pragma target 3.5
            #include "UnityCG.cginc"
            #include "Air.cginc"

            sampler2D _MainTex;
            float4 _Bounds; // West, north, width and height, in radians.
            float _Opacity;
            float _GlobeLight; // Without sunlight. Below 1 when the wind is on, so that it stands out.

            struct Varyings
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 ground : TEXCOORD1;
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
                o.ground = ground;
                return o;
            }

            float4 frag(Varyings i) : SV_Target
            {
                float3 color = tex2D(_MainTex, i.uv).rgb;
                if (_Sun.w > 0.5)
                {
                    float3 up = normalize(i.ground);
                    float towardsSun = dot(up, _Sun.xyz), towardsEye = dot(up, normalize(_WorldSpaceCameraPos - i.ground));
                    // Sunlight loses some of its light on the way down, and again on the way up to the camera.
                    float3 day = max(0, towardsSun) * ToSpace(GROUND, max(0, towardsSun)) * ToSpace(GROUND, max(0, towardsEye));
                    // The night is lit a little, so that the map stays visible. This part is not real.
                    color *= day * _Exposure + 0.04;
                }
                else
                    color *= _GlobeLight;
                return float4(color, _Opacity);
            }
            ENDHLSL
        }
    }
}
