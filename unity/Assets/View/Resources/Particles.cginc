// How the particles are stored, shared by the shaders that move and draw them.
//
// Each particle has one dot in every block of a wide picture. Block 0 is where it is now, and the others are where
// it was before, newest first. A dot holds the place on a globe of radius 1 in xyz. The whole part of w is the wind
// speed there in tenths of m/s, and the rest is how much of its life the particle has used.
#define SIDE 320.0
#define BLOCKS 7.0

sampler2D_float _Particles;

float4 Particle(float2 id, float block)
{
    return tex2Dlod(_Particles, float4((id.x + block * SIDE + 0.5) / (SIDE * BLOCKS), (id.y + 0.5) / SIDE, 0, 0));
}

float Speed(float4 particle) { return floor(particle.w) * 0.1; }
float Life(float4 particle) { return frac(particle.w); }
