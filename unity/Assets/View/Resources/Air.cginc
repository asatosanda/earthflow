// Sunlight scattered once by the air. The same model as Air.cs, which explains it. Distances are in kilometers.
#define GROUND 6371.0
#define TOP 6471.0
#define STEPS 8
static const float3 Gas = float3(0.04096, 0.09707, 0.2426) / 8;
static const float Haze = 0.003996;
static const float Horizon = sqrt(TOP * TOP - GROUND * GROUND);

sampler2D_float _AirTable;
float4 _Sun;     // The direction to the Sun. W is 1 with sunlight on, and 0 for an evenly lit globe.
float _Exposure; // Like a camera's: how bright a white field in full sunlight looks.

// The share of light that gets from a point to space.
float3 ToSpace(float radius, float cosine)
{
    float level = sqrt(max(0, radius * radius - GROUND * GROUND));
    float shortest = TOP - radius, longest = level + Horizon;
    float length2 = -radius * cosine + sqrt(max(0, radius * radius * (cosine * cosine - 1) + TOP * TOP));
    float2 place = saturate(float2((length2 - shortest) / (longest - shortest), level / Horizon));
    // The first and last values sit in the middle of the outer dots.
    return tex2Dlod(_AirTable, float4((place * float2(127, 63) + 0.5) / float2(128, 64), 0, 0)).rgb;
}

// The light the air adds to a line of sight from space.
float3 Glow(float3 eye, float3 look)
{
    float toMiddle = -dot(eye, look);
    float3 middle = eye + look * toMiddle;
    float closest = length(middle);
    if (closest >= TOP || toMiddle < 0)
        return 0;
    float outer = sqrt(TOP * TOP - closest * closest);
    bool ground = closest < GROUND;
    float inner = ground ? sqrt(GROUND * GROUND - closest * closest) : 0;

    float3 gas = 0, haze = 0;
    for (int i = 0; i < STEPS * 2; i++)
    {
        // First the near half of the line, then the far half if the ground is not in the way.
        if (i == STEPS && ground)
            break;
        float share = (i % STEPS + 0.5) / STEPS;
        float along = (i < STEPS ? -1 : 1) * (inner + (outer - inner) * share * share);
        float size = (outer - inner) * 2 * share / STEPS;
        float3 place = middle + look * along;
        float radius = length(place), height = radius - GROUND;
        float towardsSun = dot(place, _Sun.xyz) / radius;
        // Earth's shadow.
        if (towardsSun < 0 && radius * radius * (1 - towardsSun * towardsSun) < GROUND * GROUND)
            continue;
        float3 light = ToSpace(radius, towardsSun) * ToSpace(radius, -dot(place, look) / radius) * size;
        gas += light * exp(-height / 8);
        haze += light * exp(-height / 1.2);
    }
    float cosine = dot(look, _Sun.xyz), g = 0.8;
    float gasShare = 3.0 / 16 * (1 + cosine * cosine);
    float hazeShare = 3.0 / 8 * (1 - g * g) * (1 + cosine * cosine) / ((2 + g * g) * pow(1 + g * g - 2 * g * cosine, 1.5));
    return gas * Gas * gasShare + haze * Haze * hazeShare;
}
