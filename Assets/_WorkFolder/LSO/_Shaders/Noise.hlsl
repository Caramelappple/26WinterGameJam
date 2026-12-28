#ifndef LSO_NOISE_INCLUDED
#define LSO_NOISE_INCLUDED

float Hash(float2 p)
{
    float3 q = frac(p.xyx * 0.1031);
    q += dot(q, q.yzx + 33.33);
    return frac((q.x + q.y) * q.z);
}

float Noise(float2 p)
{
    float2 cell = floor(p);
    float2 t = frac(p);
    t = t * t * (3 - 2 * t);

    float bottom = lerp(Hash(cell), Hash(cell + float2(1, 0)), t.x);
    float top = lerp(Hash(cell + float2(0, 1)), Hash(cell + 1), t.x);
    return lerp(bottom, top, t.y);
}

#endif
