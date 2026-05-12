#pragma target 6.0

struct VSInput
{
    float3 position : POSITION;
    float2 uv       : TEXCOORD0;
};

struct FSInput
{
    float4 position : SV_POSITION;
    float2 uv       : TEXCOORD0;
};
[shader("vertex")]
FSInput VSMain(VSInput input)
{
    FSInput output;
    // output.position = mul(float4(input.position, 1.0), viewProj);
    output.position = float4(input.position, 1.0);
    output.uv = input.uv;
    return output;
}

Texture2D<float4> albedo: register(t0,space2);
SamplerState Sampler:  register(s0, space2);
[shader("pixel")]
float4 FSMain(FSInput input) : SV_TARGET
{
    return albedo.Sample(Sampler, input.uv);
}