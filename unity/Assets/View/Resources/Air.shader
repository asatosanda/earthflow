Shader "Earthflow/Air"
{
    SubShader
    {
        // DrawMesh draws every pass, so AirCheck has its own shader.
        Tags { "Queue" = "Transparent+50" }
        // Adds the glow of the air on top of the globe and around its edge.
        Pass
        {
            Cull Back
            ZTest Always
            ZWrite Off
            Blend One One

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            #include "Air.cginc"

            struct Varyings
            {
                float4 position : SV_POSITION;
                float3 place : TEXCOORD0;
            };

            Varyings vert(float4 vertex : POSITION)
            {
                float longitude = (vertex.x - 0.5) * UNITY_TWO_PI, latitude = (0.5 - vertex.y) * UNITY_PI;
                Varyings o;
                // A little larger than the air, because the flat triangles cut the corners.
                o.place = 1.0165 * float3(cos(latitude) * sin(longitude), sin(latitude), -cos(latitude) * cos(longitude));
                o.position = mul(UNITY_MATRIX_VP, float4(o.place, 1));
                return o;
            }

            float4 frag(Varyings i) : SV_Target
            {
                return float4(Glow(_WorldSpaceCameraPos * GROUND, normalize(i.place - _WorldSpaceCameraPos)) * _Exposure, 0);
            }
            ENDHLSL
        }
    }
}
