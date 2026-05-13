#nowarn "9"
module RenderSystem

open System
open System.IO
open System.Numerics
open System.Runtime.InteropServices
open SDL3

[<Struct; StructLayout(LayoutKind.Sequential)>]
type Vertex =
    {
        Position: Vector3
        UV: Vector2
    }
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

let private debugBuffer (gpu: nativeint) (buffer: nativeint) (size: uint32) =
    // Create a transfer buffer to copy data from GPU to CPU
    let transferInfo = SDL.GPUTransferBufferCreateInfo(
        Usage = SDL.GPUTransferBufferUsage.Download,
        Size = size
    )
    let transferBuffer = SDL.CreateGPUTransferBuffer(gpu, &transferInfo)
    if transferBuffer = 0n then
        failwith (sprintf "Failed to create transfer buffer: %s" (SDL.GetError()))
    let cmdBuff = SDL.AcquireGPUCommandBuffer gpu
    if cmdBuff = 0n then
        failwith (sprintf "Failed to acquire GPU command buffer: %s" (SDL.GetError()))
    let copyPass = SDL.BeginGPUCopyPass cmdBuff
    let source = SDL.GPUBufferLocation(
        Buffer = buffer,
        Offset = 0u
    )
    let dest = SDL.GPUBufferLocation(
        Buffer = transferBuffer,
        Offset = 0u
    )
    SDL.CopyGPUBufferToBuffer(copyPass, &source, &dest, size, false)
    SDL.EndGPUCopyPass copyPass
    SDL.SubmitGPUCommandBuffer cmdBuff |> ignore
    let transferData = SDL.MapGPUTransferBuffer(gpu, transferBuffer, false)
    if transferData = 0n then
        failwith (sprintf "Failed to map transfer buffer: %s" (SDL.GetError()))
    let ptr = NativeInterop.NativePtr.ofNativeInt<Vertex> transferData
    printf "Value at 0: %A\n" (NativeInterop.NativePtr.get ptr 0)
    printf "Value at 1: %A\n" (NativeInterop.NativePtr.get ptr 1)
    printf "Value at 2: %A\n" (NativeInterop.NativePtr.get ptr 2)
    SDL.UnmapGPUTransferBuffer(gpu, transferBuffer)
    SDL.ReleaseGPUTransferBuffer(gpu, transferBuffer)

let private uploadDataToBuffer (gpu: nativeint) (buffer: nativeint) (vertices: Vertex array) =
    let transferInfo = SDL.GPUTransferBufferCreateInfo(
        Usage = SDL.GPUTransferBufferUsage.Upload,
        Size = uint32 (sizeof<Vertex> * vertices.Length)
    )
    let transferBuffer = SDL.CreateGPUTransferBuffer(gpu, &transferInfo)
    if transferBuffer = 0n then
        failwith (sprintf "Failed to create transfer buffer: %s" (SDL.GetError()))
    
    let cmdBuff = SDL.AcquireGPUCommandBuffer gpu
    if cmdBuff = 0n then
        failwith (sprintf "Failed to acquire GPU command buffer: %s" (SDL.GetError()))
    let copyPass = SDL.BeginGPUCopyPass cmdBuff

    let transferData = SDL.MapGPUTransferBuffer(gpu, transferBuffer, false)
    let dataSpan = Span<Vertex>(NativeInterop.NativePtr.toVoidPtr (NativeInterop.NativePtr.ofNativeInt<Vertex> transferData), vertices.Length)
    vertices.CopyTo dataSpan
    SDL.UnmapGPUTransferBuffer(gpu, transferBuffer)
    let source = SDL.GPUTransferBufferLocation(
        TransferBuffer = transferBuffer,
        Offset = 0u
    )
    let dest = SDL.GPUBufferRegion(
        Buffer = buffer,
        Offset = 0u,
        Size = uint32 (sizeof<Vertex> * vertices.Length)
    )
    SDL.UploadToGPUBuffer(copyPass, &source, & dest, false)
    SDL.EndGPUCopyPass copyPass
    SDL.SubmitGPUCommandBuffer cmdBuff |> ignore
    SDL.ReleaseGPUTransferBuffer(gpu, transferBuffer)
    
    ()

let mutable private pipeline = 0n
let mutable private vertexBuffer = 0n
let mutable private sampler = 0n
let mutable private texture = 0n
let render (gpu, window) d =
    //#region initialize
    if vertexBuffer = 0n then

        let vertices = [|
            {Position = Vector3(0f, 0f, 0f); UV = Vector2(1f, 0f)}
            {Position = Vector3(1f, 1f, 0f); UV = Vector2(0f, 1f) }
            {Position = Vector3(0f, 1f, 0f); UV = Vector2(0f, 0f) }
            {Position = Vector3(0f, 0f, 0f); UV = Vector2(1f, 0f)}
            {Position = Vector3(1f, 0f, 0f); UV = Vector2(1f, 1f) }
            {Position = Vector3(1f, 1f, 0f); UV = Vector2(0f, 1f) }
        |]
        let bufferInfo = SDL.GPUBufferCreateInfo(
            Size = uint (sizeof<Vertex> * vertices.Length),
            Usage = SDL.GPUBufferUsageFlags.Vertex
        )
        vertexBuffer <- SDL.CreateGPUBuffer(gpu, &bufferInfo)
        SDL.SetGPUBufferName (gpu, vertexBuffer, "Vertexes!")
        uploadDataToBuffer gpu vertexBuffer vertices
    if pipeline = 0n then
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
                NumVertexAttributes = 2u,
                NumVertexBuffers = 1u,
                VertexBufferDescriptions = NativeInterop.NativePtr.toNativeInt bdescPtr,
                VertexAttributes = NativeInterop.NativePtr.toNativeInt adescPtr
            ),
            TargetInfo= SDL.GPUGraphicsPipelineTargetInfo(
                NumColorTargets = 1u,
                ColorTargetDescriptions = NativeInterop.NativePtr.toNativeInt cdescPtr
            )
        )
        pipeline <- SDL.CreateGPUGraphicsPipeline(gpu, &pipelineInfo)
        
        if pipeline = 0n then
            failwith (sprintf "Failed to create graphics pipeline: %s" (SDL.GetError()))
        SDL.ReleaseGPUShader (gpu, vertexShader)
        SDL.ReleaseGPUShader (gpu, fragmentShader)

    if sampler = 0n then
        texture <- Texture.loadTexture (Path.Combine [|AppContext.BaseDirectory; "textures"; "blocks"; "dirt.png"|]) gpu
        sampler <- Texture.makeSampler gpu

    //#endregion
    let cmdBuff = SDL.AcquireGPUCommandBuffer gpu
    if cmdBuff = 0n then
        failwith (sprintf "Failed to acquire GPU command buffer: %s" (SDL.GetError()))
    let success, swapTexture, swapW, swapH = SDL.WaitAndAcquireGPUSwapchainTexture (cmdBuff, window)
    if success |> not then
        failwith (sprintf "Failed to acquire swapchain texture: %s" (SDL.GetError()))
    let colorTargetInfo = SDL.GPUColorTargetInfo(
        ClearColor= SDL.FColor(R=0.25f, G=0.5f, B=0.75f, A=1.0f),
        LoadOp = SDL.GPULoadOp.Clear,
        StoreOp = SDL.GPUStoreOp.Store,
        Texture = swapTexture
    )
    let colorTargets = [|colorTargetInfo|]
    let renderPass = SDL.BeginGPURenderPass (cmdBuff, &colorTargets, 1u, IntPtr.Zero)
    if renderPass = 0n then
        failwith (sprintf "Failed to begin GPU render pass: %s" (SDL.GetError()))
    SDL.BindGPUGraphicsPipeline(renderPass, pipeline)
    let binding = 
        [|
            SDL.GPUBufferBinding(
                Buffer=vertexBuffer,
                Offset=0u
            )
        |]
    SDL.BindGPUVertexBuffers (renderPass, 0u, binding, 1u)
    Camera.setCameraUniform cmdBuff (Matrix4x4.Identity * Matrix4x4.CreateRotationX((SDL.GetTicks() |> float32) / 500f))
    SDL.BindGPUFragmentSamplers(renderPass, 0u, [|SDL.GPUTextureSamplerBinding(Sampler=sampler, Texture=texture)|], 1u)
    SDL.DrawGPUPrimitives(renderPass, 6u, 1u, 0u, 0u)
    SDL.EndGPURenderPass renderPass
    SDL.SubmitGPUCommandBuffer cmdBuff |> ignore