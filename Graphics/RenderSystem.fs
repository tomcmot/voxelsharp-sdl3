module RenderSystem

open System
open System.IO
open System.Numerics
open SDL3

open Vertex

let mutable private pipeline = 0n
let mutable private vertexBuffer = 0n
let mutable private indexBuffer = 0n
let mutable private indexCount = 0u
let mutable private sampler = 0n
let mutable private texture = 0n
let render (gpu, window) (entities:Graphics.Query.IRender) d =
    //#region initialize
    if vertexBuffer = 0n then
        let vertices = [|
            {Position = Vector3(0f, 0f, 0f); Normal= Vector3.Zero; UV = Vector2(1f, 0f)}
            {Position = Vector3(1f, 1f, 0f); Normal= Vector3.Zero; UV = Vector2(0f, 1f) }
            {Position = Vector3(0f, 1f, 0f); Normal= Vector3.Zero; UV = Vector2(0f, 0f) }
            {Position = Vector3(1f, 0f, 0f); Normal= Vector3.Zero; UV = Vector2(1f, 1f) }
        |]
        let indexes = [|0u;1u;2u;0u;3u;1u;|]
        // let vertices, indexes = ChunkRenderer.generateMeshGreedy Vector3.Zero entities.Chunk entities.Blocks 
        vertexBuffer <- createVertexBuffer gpu vertices
        indexBuffer <- createIndexBuffer gpu indexes
        indexCount <- uint indexes.Length
    if pipeline = 0n then
        pipeline <- Shader.SetupPipeline gpu window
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
    let ibinding = SDL.GPUBufferBinding (Buffer=indexBuffer, Offset=0u)
    SDL.BindGPUVertexBuffers (renderPass, 0u, binding, 1u)
    SDL.BindGPUIndexBuffer (renderPass, &ibinding, SDL.GPUIndexElementSize.IndexElementSize32Bit)
    Camera.setCameraUniform cmdBuff entities.PlayerPosition Matrix4x4.Identity
    SDL.BindGPUFragmentSamplers(renderPass, 0u, [|SDL.GPUTextureSamplerBinding(Sampler=sampler, Texture=texture)|], 1u)
    SDL.DrawGPUIndexedPrimitives(renderPass, indexCount, 1u, 0u, 0, 0u)
    SDL.EndGPURenderPass renderPass
    SDL.SubmitGPUCommandBuffer cmdBuff |> ignore