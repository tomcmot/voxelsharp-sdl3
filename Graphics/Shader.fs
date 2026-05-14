#nowarn "9"
module Shader
open System
open System.IO
open SDL3

open Vertex
type ShaderCounts =
    {
        Samplers: uint32
        UniformBuffers: uint32
        StorageBuffers: uint32
        StorageTextures: uint32
    }
let inline private shaderCounts (filename: string) =
    match filename with
    | "main-vert.spv" ->  
        {
            Samplers = 0u
            UniformBuffers = 1u
            StorageBuffers = 0u
            StorageTextures = 0u
        }
    | "main-frag.spv" ->  
        {
            Samplers = 1u
            UniformBuffers = 0u
            StorageBuffers = 0u
            StorageTextures = 0u
        }
    | _ -> failwith (sprintf "Unknown shader filename: %s" filename)
let private loadShader gpu (filename:string) =
    let stage = 
        if filename.Contains "vert"
        then SDL.GPUShaderStage.Vertex
        else SDL.GPUShaderStage.Fragment
    let main =
        if filename.Contains "vert"
        then "VSMain"
        else "FSMain"
    let path = Path.Combine [|AppContext.BaseDirectory; "shaders"; filename|]
    let code, size = SDL.LoadFile path
    if code = 0n then
        failwith (sprintf "Failed to load shader: %s" (SDL.GetError()))
    let {Samplers=samplers; UniformBuffers=uniformBuffers; StorageBuffers=storageBuffers; StorageTextures=storageTextures} = shaderCounts filename
    let shaderInfo = SDL.GPUShaderCreateInfo(
        Stage = stage,
        Code = code,
        CodeSize = size,
        Format = SDL.GPUShaderFormat.SPIRV,
        Entrypoint = main,
        NumSamplers = samplers,
        NumStorageTextures = storageTextures,  // match C order
        NumStorageBuffers = storageBuffers,
        NumUniformBuffers = uniformBuffers
    )
    let shader = SDL.CreateGPUShader(gpu, &shaderInfo)
    if shader = 0n then
        failwith (sprintf "Failed to create shader: %s" (SDL.GetError()))
    SDL.Free code
    shader

let SetupPipeline gpu window =
    let vertexShader = loadShader gpu "main-vert.spv"
    let fragmentShader = loadShader gpu "main-frag.spv"

    let bufferDescriptions = [|
        SDL.GPUVertexBufferDescription(
            Slot = 0u,
            InputRate = SDL.GPUVertexInputRate.Vertex,
            Pitch = (sizeof<Vertex> |> uint32)
        )
    |]
    let attributeDescriptions = [|
        SDL.GPUVertexAttribute(
            BufferSlot = 0u,
            Location = 0u,
            Offset = 0u,
            Format= SDL.GPUVertexElementFormat.Float3
        )
        SDL.GPUVertexAttribute(
            BufferSlot = 0u,
            Location = 1u,
            Offset = 12u,
            Format= SDL.GPUVertexElementFormat.Float3
        )

        SDL.GPUVertexAttribute(
            BufferSlot = 0u,
            Location = 2u,
            Offset = 24u,
            Format= SDL.GPUVertexElementFormat.Float2
        )
    |]

    use adescPtr = fixed attributeDescriptions
    use bdescPtr = fixed bufferDescriptions
    let c = [|
        SDL.GPUColorTargetDescription(Format=SDL.GetGPUSwapchainTextureFormat (gpu, window))
    |]
    use cdescPtr = fixed c
    let pipelineInfo = SDL.GPUGraphicsPipelineCreateInfo(
        VertexShader = vertexShader,
        FragmentShader = fragmentShader,
        PrimitiveType = SDL.GPUPrimitiveType.TriangleList,
        VertexInputState = SDL.GPUVertexInputState(
            NumVertexAttributes = 3u,
            NumVertexBuffers = 1u,
            VertexBufferDescriptions = NativeInterop.NativePtr.toNativeInt bdescPtr,
            VertexAttributes = NativeInterop.NativePtr.toNativeInt adescPtr
        ),
        TargetInfo= SDL.GPUGraphicsPipelineTargetInfo(
            NumColorTargets = 1u,
            ColorTargetDescriptions = NativeInterop.NativePtr.toNativeInt cdescPtr
        )
    )
    
    let pipeline = SDL.CreateGPUGraphicsPipeline(gpu, &pipelineInfo)
    if pipeline = 0n then
        failwith (sprintf "Failed to create graphics pipeline: %s" (SDL.GetError()))
    SDL.ReleaseGPUShader (gpu, vertexShader)
    SDL.ReleaseGPUShader (gpu, fragmentShader)
    pipeline