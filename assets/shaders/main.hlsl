#pragma target 6.0
// cbuffer Camera : register(b0)
// {
//     matrix viewProj;
// }

struct VSInput
{
    float3 position : POSITION;
    float4 color       : COLOR0;
};

struct FSInput
{
    float4 position : SV_POSITION;
    float4 color       : COLOR0;
};
[shader("vertex")]
FSInput VSMain(VSInput input)
{
    FSInput output;
    // output.position = mul(float4(input.position, 1.0), viewProj);
    output.position = float4(input.position, 1.0);
    output.color = input.color;
    return output;
}

[shader("pixel")]
float4 FSMain(FSInput input) : SV_TARGET
{
    return input.color;
}