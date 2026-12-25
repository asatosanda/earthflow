// Moves every particle with the wind. WebGL 2 has no compute shaders, so this draws a new picture of all places
// from the picture of the frame before.
Shader "Earthflow/Move particles"
{
    SubShader
    {
        Pass
        {
            Cull Off
            ZTest Always
            ZWrite Off

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"
            #include "Particles.cginc"

            sampler2D_float _WindBefore, _WindAfter;
            float4 _Wind;       // The strongest wind of each map, how far time is between them, radians per m/s.
            float4 _Cap;        // The middle of the view, and the cosine of the angle to its edge.
            float _LeaveBelow;  // Particles further out than this cosine start again.
            float _Newcomers;   // The share that starts again because the view grew.
            float _Aging;       // Real seconds since the last frame.
            float _Capture;     // 1 when the trail moves on by one block.
            float _Fresh;       // 1 to start all particles at random ages.
            uint _Frame;

            // Three random numbers from three whole numbers. "pcg3d" from Jarzynski and Olano (2020),
            // "Hash Functions for GPU Rendering", Journal of Computer Graphics Techniques 9(3).
            float3 Random(uint3 v)
            {
                v = v * 1664525u + 1013904223u;
                v.x += v.y * v.z; v.y += v.z * v.x; v.z += v.x * v.y;
                v ^= v >> 16u;
                v.x += v.y * v.z; v.y += v.z * v.x; v.z += v.x * v.y;
                return float3(v >> 8u) / 16777216.0;
            }

            // East and north wind in m/s, turned into a direction in space. The same as WindGrid.At.
            float3 WindAt(float3 p)
            {
                float ring = max(length(p.xz), 1e-6);
                float2 place = float2(atan2(p.x, -p.z) / 6.28318531 + 0.5, atan2(p.y, ring) / 3.14159265 + 0.5);
                // Dots are centered on whole half-degrees, and the first and last rows are the poles.
                float4 uv = float4(place.x + 0.5 / 720, (place.y * 360 + 0.5) / 361, 0, 0);
                float2 before = (tex2Dlod(_WindBefore, uv).rg * 255 - 128) * _Wind.x;
                float2 after = (tex2Dlod(_WindAfter, uv).rg * 255 - 128) * _Wind.y;
                float2 wind = lerp(before, after, _Wind.z) / 127;
                float3 east = float3(-p.z, 0, p.x) / ring;
                float3 north = float3(-p.y * east.z, ring, p.y * east.x);
                return east * wind.x + north * wind.y;
            }

            float4 Pack(float3 place, float speed, float life)
            {
                return float4(place, floor(speed * 10) + min(life, 0.999));
            }

            float4 frag(v2f_img i) : SV_Target
            {
                float2 dot2 = floor(i.uv * float2(SIDE * BLOCKS, SIDE));
                float block = floor(dot2.x / SIDE);
                float2 id = float2(dot2.x - block * SIDE, dot2.y);
                float4 now = Particle(id, 0);

                float3 fixedRandom = Random(uint3(id, 7u)), random = Random(uint3(id, _Frame + 8u));
                float life = Life(now) + _Aging / lerp(2.5, 6, fixedRandom.x);
                bool again = _Fresh > 0.5 || life > 0.99 || dot(now.xyz, _Cap.xyz) < _LeaveBelow || random.z < _Newcomers;
                if (again)
                {
                    // Every block starts at the new place, so no trail connects it with the old one.
                    float up = 1 - random.x * (1 - _Cap.w), out2 = sqrt(saturate(1 - up * up)), turn = 6.28318531 * random.y;
                    float3 side = normalize(abs(_Cap.y) < 0.9 ? float3(_Cap.z, 0, -_Cap.x) : float3(0, -_Cap.z, _Cap.y));
                    float3 other = cross(_Cap.xyz, side);
                    float3 place = normalize(_Cap.xyz * up + (side * cos(turn) + other * sin(turn)) * out2);
                    return Pack(place, length(WindAt(place)), _Fresh > 0.5 ? fixedRandom.y * 0.98 : 0);
                }
                if (block > 0.5)
                    return Particle(id, _Capture > 0.5 ? block - 1 : block);

                // The midpoint method: look half a step ahead, then go the whole step with the wind found there.
                float3 halfway = normalize(now.xyz + WindAt(now.xyz) * (0.5 * _Wind.w));
                float3 wind = WindAt(halfway);
                return Pack(normalize(now.xyz + wind * _Wind.w), length(wind), life);
            }
            ENDHLSL
        }
    }
}
