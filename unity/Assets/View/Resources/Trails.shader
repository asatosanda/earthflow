// Draws each particle as a thin ribbon through the places it has been.
Shader "Earthflow/Trails"
{
    SubShader
    {
        Tags { "Queue" = "Transparent+100" }
        Pass
        {
            Cull Off
            ZTest Always
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            #include "Particles.cginc"

            sampler2D _Colors;
            float _FirstRow;     // Where this part of the particles starts.
            float _SinceCapture; // From 0 to 1, how close the next capture is.
            float _FastestColor; // m/s
            float _Width;        // Pixels
            float _Strength;

            struct Varyings
            {
                float4 position : SV_POSITION;
                float4 color : COLOR;
                float across : TEXCOORD0;
            };

            float4 Place(float2 id, float point2)
            {
                float4 place = Particle(id, point2);
                // The end slides towards the next place instead of jumping there at each capture.
                if (point2 > BLOCKS - 1.5)
                    place.xyz = lerp(place.xyz, Particle(id, BLOCKS - 2).xyz, _SinceCapture);
                return place;
            }

            // The mesh holds numbers instead of places: particle, point along the trail, and side.
            Varyings vert(float4 vertex : POSITION)
            {
                float2 id = float2(fmod(vertex.x, SIDE), _FirstRow + floor(vertex.x / SIDE + 0.001));
                float4 here = Place(id, vertex.y);
                float4 clip = mul(UNITY_MATRIX_VP, float4(here.xyz, 1));
                float4 ahead = mul(UNITY_MATRIX_VP, float4(Place(id, max(vertex.y - 1, 0)).xyz, 1));
                float4 behind = mul(UNITY_MATRIX_VP, float4(Place(id, min(vertex.y + 1, BLOCKS - 1)).xyz, 1));
                float2 along = (ahead.xy / ahead.w - behind.xy / behind.w) * _ScreenParams.xy;
                float size = length(along);
                float2 across = size > 1e-4 ? float2(-along.y, along.x) / size : float2(0, 1);
                // One more pixel on each side leaves room for a soft edge.
                float reach = _Width / 2 + 1;

                Varyings o;
                o.position = clip;
                o.position.xy += across * vertex.z * reach * 2 / _ScreenParams.xy * clip.w;
                o.across = vertex.z * reach;

                float life = Life(Particle(id, 0));
                float fade = smoothstep(0, 0.12, life) * (1 - smoothstep(0.8, 0.98, life));
                // Above 1 the point is on this side of the horizon.
                float seen = saturate((dot(here.xyz, _WorldSpaceCameraPos) - 1) * 8);
                o.color.rgb = tex2Dlod(_Colors, float4(Speed(here) / _FastestColor, 0.5, 0, 0)).rgb;
                // Slow wind is fainter, so that crowds of short trails do not hide the globe.
                float strength = _Strength * lerp(0.35, 1, saturate(2 * Speed(here) / _FastestColor));
                o.color.a = strength * fade * seen * (1 - vertex.y / (BLOCKS - 1));
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                return half4(i.color.rgb, i.color.a * saturate(_Width / 2 + 0.5 - abs(i.across)));
            }
            ENDHLSL
        }
    }
}
