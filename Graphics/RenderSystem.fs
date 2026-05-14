module RenderSystem

open System
open System.IO
open System.Numerics
open SDL3

open Vertex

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
        vertexBuffer <- createVertexBuffer gpu vertices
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
    SDL.BindGPUVertexBuffers (renderPass, 0u, binding, 1u)
    Camera.setCameraUniform cmdBuff (Matrix4x4.Identity * Matrix4x4.CreateRotationX((SDL.GetTicks() |> float32) / 500f))
    SDL.BindGPUFragmentSamplers(renderPass, 0u, [|SDL.GPUTextureSamplerBinding(Sampler=sampler, Texture=texture)|], 1u)
    SDL.DrawGPUPrimitives(renderPass, 6u, 1u, 0u, 0u)
    SDL.EndGPURenderPass renderPass
    SDL.SubmitGPUCommandBuffer cmdBuff |> ignore