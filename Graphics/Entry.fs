#nowarn "9"
module Entry

open SDL3
open Microsoft.FSharp.Core.LanguagePrimitives
open System.IO
open System
open System.Numerics
open System.Runtime.InteropServices

type Systems =
    {
        InputSystems: SDL.Event -> unit
        DeltaSystems: float32 -> unit
        CleanupSystems: unit -> unit
    }
[<Struct; StructLayout(LayoutKind.Sequential)>]
type Vertex =
    {
        Position: Vector3
        Color: Vector4
    }
let mutable private lastTime = 0UL

let private tick () =
    let currentTime = SDL.GetTicksNS()
    let delta = float32 (currentTime - lastTime) / 1000f
    lastTime <- currentTime
    delta

type ShaderCounts =
    {
        Samplers: uint32
        UniformBuffers: uint32
        StorageBuffers: uint32
        StorageTextures: uint32
    }
let shaderCounts (filename: string) =
    match filename with
    | "main-vert.spv" ->  
        {
            Samplers = 0u
            UniformBuffers = 0u
            StorageBuffers = 0u
            StorageTextures = 0u
        }
    | "main-frag.spv" ->  
        {
            Samplers = 0u
            UniformBuffers = 0u
            StorageBuffers = 0u
            StorageTextures = 0u
        }
    | _ -> failwith (sprintf "Unknown shader filename: %s" filename)
let loadShader gpu (filename:string) =
    let stage = 
        if filename.Contains "vert"
        then SDL.GPUShaderStage.Vertex
        else SDL.GPUShaderStage.Fragment
    let main =
        if filename.Contains "vert"
        then "VSMain"
        else "FSMain"
    let path = Path.Combine [|AppContext.BaseDirectory; "shaders"; filename|]
    let mutable size = 0un
    let code = SDL.LoadFile (path, &size)
    if code = 0n then
        failwith (sprintf "Failed to load shader: %s" (SDL.GetError()))
    let {Samplers=samplers; UniformBuffers=uniformBuffers; StorageBuffers=storageBuffers; StorageTextures=storageTextures} = shaderCounts filename
    let mutable shaderInfo = SDL.GPUShaderCreateInfo()
    shaderInfo.Stage <- stage
    shaderInfo.Code <- code
    shaderInfo.CodeSize <- size
    shaderInfo.Format <- SDL.GPUShaderFormat.SPIRV
    shaderInfo.Entrypoint <- main
    shaderInfo.NumSamplers <- samplers
    shaderInfo.NumUniformBuffers <- uniformBuffers
    shaderInfo.NumStorageBuffers <- storageBuffers
    shaderInfo.NumStorageTextures <- storageTextures

    let shader = SDL.CreateGPUShader(gpu, &shaderInfo)
    if shader = 0n then
        failwith (sprintf "Failed to create shader: %s" (SDL.GetError()))
    SDL.Free code
    shader

let debugBuffer (gpu: nativeint) (buffer: nativeint) (size: uint32) =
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
    printf "copying"
    SDL.CopyGPUBufferToBuffer(copyPass, &source, &dest, size, false)
    printf "copied\n"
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

let uploadDataToBuffer (gpu: nativeint) (buffer: nativeint) =
    let vertices = [|
        {Position = Vector3(0f, 0f, 0f); Color = Vector4(0f, 0f, 0f, 1f) }
        {Position = Vector3(1f, 1f, 0f); Color = Vector4(1f, 0f, 0f, 1f) }
        {Position = Vector3(0f, 1f, 0f); Color = Vector4(0f, 1f, 0f, 1f) }
    |]
    let transferInfo = SDL.GPUTransferBufferCreateInfo(
        Usage = SDL.GPUTransferBufferUsage.Upload,
        Size = uint32 (sizeof<Vertex> * 3)
    )
    let transferBuffer = SDL.CreateGPUTransferBuffer(gpu, &transferInfo)
    if transferBuffer = 0n then
        failwith (sprintf "Failed to create transfer buffer: %s" (SDL.GetError()))
    
    let cmdBuff = SDL.AcquireGPUCommandBuffer gpu
    if cmdBuff = 0n then
        failwith (sprintf "Failed to acquire GPU command buffer: %s" (SDL.GetError()))
    let copyPass = SDL.BeginGPUCopyPass cmdBuff

    let transferData = SDL.MapGPUTransferBuffer(gpu, transferBuffer, false)
    let ptr = NativeInterop.NativePtr.ofNativeInt<Vertex> transferData
    NativeInterop.NativePtr.set ptr 0 vertices.[0]
    NativeInterop.NativePtr.set ptr 1 vertices.[1]
    NativeInterop.NativePtr.set ptr 2 vertices.[2]
    SDL.UnmapGPUTransferBuffer(gpu, transferBuffer)
    let mutable source = SDL.GPUTransferBufferLocation(
        TransferBuffer = transferBuffer,
        Offset = 0u
    )
    let mutable dest = SDL.GPUBufferRegion(
        Buffer = buffer,
        Offset = 0u,
        Size = uint32 (sizeof<Vertex> * 3)
    )
    SDL.UploadToGPUBuffer(copyPass, &source, & dest, false)
    SDL.EndGPUCopyPass copyPass
    SDL.SubmitGPUCommandBuffer cmdBuff |> ignore
    SDL.ReleaseGPUTransferBuffer(gpu, transferBuffer)
    
    ()
let run {InputSystems=inputSystems; DeltaSystems=deltaSystems; CleanupSystems=cleanupSystems} =
    printf "sizeof Vertex: %d\n" (Marshal.OffsetOf<Vertex>"Color@")
    if SDL.Init SDL.InitFlags.Video |> not then
        failwith (sprintf "Failed to initialize SDL: %s" (SDL.GetError()))

    let window = SDL.CreateWindow("Foxel#", 800, 600,  SDL.WindowFlags.Vulkan)
    if window = 0n then
        failwith (sprintf "Failed to create window: %s" (SDL.GetError()))
    let gpu = SDL.CreateGPUDevice(SDL.GPUShaderFormat.SPIRV, true, null)
    if gpu = 0n then
        failwith (sprintf "Failed to create GPU device: %s" (SDL.GetError()))
    if SDL.ClaimWindowForGPUDevice (gpu,window) |> not then
        failwith (sprintf "Failed to claim window for GPU device: %s" (SDL.GetError()))
    
    let vertexShader = loadShader gpu "main-vert.spv"
    let fragmentShader = loadShader gpu "main-frag.spv"

    let mutable bufferDescriptions = [|
        SDL.GPUVertexBufferDescription(
            Slot = 0u,
            InputRate = SDL.GPUVertexInputRate.Vertex,
            Pitch = (sizeof<Vertex> |> uint32)
        )
    |]
    let mutable attributeDescriptions = [|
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
            Format= SDL.GPUVertexElementFormat.Float4
        )
    |]

    let pipeline = 
        use adescPtr = fixed attributeDescriptions
        use bdescPtr = fixed bufferDescriptions
        let c = [|
            SDL.GPUColorTargetDescription(Format=SDL.GetGPUSwapchainTextureFormat (gpu, window))
        |]
        use cdescPtr = fixed c
        let mutable pipelineInfo = SDL.GPUGraphicsPipelineCreateInfo(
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
        SDL.CreateGPUGraphicsPipeline(gpu, &pipelineInfo)
    
    if pipeline = 0n then
        failwith (sprintf "Failed to create graphics pipeline: %s" (SDL.GetError()))
    SDL.ReleaseGPUShader (gpu, vertexShader)
    SDL.ReleaseGPUShader (gpu, fragmentShader)
    
    let vertexBuffer = 
        let mutable bufferInfo = SDL.GPUBufferCreateInfo(
            Size = uint (sizeof<Vertex> * 3),
            Usage = SDL.GPUBufferUsageFlags.Vertex
        )
        SDL.CreateGPUBuffer(gpu, &bufferInfo)
    uploadDataToBuffer gpu vertexBuffer
    debugBuffer gpu vertexBuffer (uint32 (sizeof<Vertex> * 3))
    let mutable loop = true
    while loop do
        let delta = tick()
        let mutable event = SDL.Event()
        while SDL.PollEvent &event do
            if EnumOfValue event.Type = SDL.EventType.Quit then
                loop <- false
            inputSystems event
        let cmdBuff = SDL.AcquireGPUCommandBuffer gpu
        if cmdBuff = 0n then
            failwith (sprintf "Failed to acquire GPU command buffer: %s" (SDL.GetError()))
        let mutable swapTexture = 0n
        let mutable swapWidth = 0u
        let mutable swapHeight = 0u
        if SDL.WaitAndAcquireGPUSwapchainTexture (cmdBuff, window, &swapTexture, &swapWidth, &swapHeight) |> not then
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
        let mutable binding = 
            [|
                SDL.GPUBufferBinding(
                    Buffer=vertexBuffer,
                    Offset=0u
                )
            |]
        SDL.BindGPUVertexBuffers (renderPass, 0u, binding, 1u)
        SDL.DrawGPUPrimitives(renderPass, 3u, 1u, 0u, 0u)
        deltaSystems delta
        SDL.EndGPURenderPass renderPass
        SDL.SubmitGPUCommandBuffer cmdBuff |> ignore
    cleanupSystems ()
    SDL.DestroyWindow window
    SDL.Quit()