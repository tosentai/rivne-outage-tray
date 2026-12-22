// Coordinates span the panel. The rounded-rectangle distance field supplies
// the normal of the bevel, which bends the sampled background along its rim.
sampler2D background : register(s0);
float2 lightPosition : register(c0);
float dark : register(c1);
float aspect : register(c2);

float4 main(float2 uv : TEXCOORD0) : COLOR
{
    float2 scale = float2(1, aspect);
    float2 p = (uv - 0.5) * scale;
    float2 q = abs(p) - (0.5 * scale - 0.055);
    float2 corner = max(q, 0);
    float distance = length(corner) + min(max(q.x, q.y), 0) - 0.055;
    float2 face = q.x > q.y ? float2(1, 0) : float2(0, 1);
    float2 normal = sign(p) * normalize(corner + face * 0.0001);
    float rim = saturate(1 + distance / 0.084);
    float2 sampleAt = saturate(uv - normal / scale * rim * rim * 0.048);
    float3 scene = tex2D(background, sampleAt).rgb;
    float3 tint = lerp(float3(0.98, 0.97, 0.95), float3(0.09, 0.10, 0.12), dark);
    float3 body = lerp(scene, tint, 0.70 - 0.50 * rim);
    float2 light = normalize((lightPosition - uv) * scale + 0.0001);
    float glint = saturate(dot(normal, light));
    float edge = saturate(1 + distance / 0.013);
    float3 color = body + edge * (0.09 + glint * 0.65) + rim * rim * 0.07;
    float coverage = saturate(-distance * 440);
    return float4(saturate(color) * coverage, coverage);
}
