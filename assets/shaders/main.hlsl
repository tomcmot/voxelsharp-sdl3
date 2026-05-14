#pragma target 6.0
#pragma pack_matrix(row_major)
cbuffer Camera : register(b0, space1) {
    matrix viewProj;
    matrix model;
};
struct VSInput
{
    float3 position : POSITION;
    float3 normal   : TEXCOORD0;
    float2 uv       : TEXCOORD1;
};

struct FSInput
{
    float4 position     : SV_POSITION;
    float3 fragPosition : TEXCOORD0;
    float3 normal       : TEXCOORD1;
    float2 uv           : TEXCOORD2;
};
[shader("vertex")]
FSInput VSMain(VSInput input)
{
    FSInput output;
    float4 withModel = mul(float4(input.position, 1.0), model);
    output.fragPosition = withModel.xyz;
    output.position = mul(withModel, viewProj);
    output.uv = input.uv;
    output.normal = input.normal;
    return output;
}

Texture2D<float4> albedo: register(t0,space2);
SamplerState Sampler:  register(s0, space2);
[shader("pixel")]
float4 FSMain(FSInput input) : SV_TARGET
{
    return albedo.Sample(Sampler, input.uv);
}