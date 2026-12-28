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

// Noise의 x, y 방향 기울기. 법선을 만들 때 끊기지 않게 5차 보간을 쓴다
float2 NoiseGradient(float2 p)
{
    float2 cell = floor(p);
    float2 t = frac(p);
    float2 u = t * t * t * (t * (t * 6 - 15) + 10);
    float2 du = 30 * t * t * (t * (t - 2) + 1);

    float a = Hash(cell);
    float b = Hash(cell + float2(1, 0));
    float c = Hash(cell + float2(0, 1));
    float d = Hash(cell + 1);

    return du * float2(lerp(b - a, d - c, u.y), lerp(c - a, d - b, u.x));
}

#endif
