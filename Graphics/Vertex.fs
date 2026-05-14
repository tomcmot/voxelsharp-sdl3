#nowarn "9"
module Vertex
open System
open System.Numerics
open System.Runtime.InteropServices
open SDL3
[<Struct; StructLayout(LayoutKind.Sequential)>]
type Vertex =
    {
        Position: Vector3
        Normal: Vector3
        UV: Vector2
    }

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

let private uploadDataToBuffer<'a when 'a:unmanaged> (gpu: nativeint) (buffer: nativeint) (data: 'a array) =
    let transferInfo = SDL.GPUTransferBufferCreateInfo(
        Usage = SDL.GPUTransferBufferUsage.Upload,
        Size = uint32 (sizeof<'a> * data.Length)
    )
    let transferBuffer = SDL.CreateGPUTransferBuffer(gpu, &transferInfo)
    if transferBuffer = 0n then
        failwith (sprintf "Failed to create transfer buffer: %s" (SDL.GetError()))
    
    let cmdBuff = SDL.AcquireGPUCommandBuffer gpu
    if cmdBuff = 0n then
        failwith (sprintf "Failed to acquire GPU command buffer: %s" (SDL.GetError()))
    let copyPass = SDL.BeginGPUCopyPass cmdBuff

    let transferData = SDL.MapGPUTransferBuffer(gpu, transferBuffer, false)
    let dataSpan = Span<'a>(NativeInterop.NativePtr.toVoidPtr (NativeInterop.NativePtr.ofNativeInt<Vertex> transferData), data.Length)
    data.CopyTo dataSpan
    SDL.UnmapGPUTransferBuffer(gpu, transferBuffer)
    let source = SDL.GPUTransferBufferLocation(
        TransferBuffer = transferBuffer,
        Offset = 0u
    )
    let dest = SDL.GPUBufferRegion(
        Buffer = buffer,
        Offset = 0u,
        Size = uint32 (sizeof<'a> * data.Length)
    )
    SDL.UploadToGPUBuffer(copyPass, &source, & dest, false)
    SDL.EndGPUCopyPass copyPass
    SDL.SubmitGPUCommandBuffer cmdBuff |> ignore
    SDL.ReleaseGPUTransferBuffer(gpu, transferBuffer)
    
    ()

let createVertexBuffer gpu (vertices:Vertex array) =
    let bufferInfo = SDL.GPUBufferCreateInfo(
        Size = uint (sizeof<Vertex> * vertices.Length),
        Usage = SDL.GPUBufferUsageFlags.Vertex
    )
    let vertexBuffer = SDL.CreateGPUBuffer(gpu, &bufferInfo)
    SDL.SetGPUBufferName (gpu, vertexBuffer, "Vertexes!")
    uploadDataToBuffer gpu vertexBuffer vertices
    vertexBuffer

let createIndexBuffer gpu (indexes: uint array) =
    let bufferInfo = SDL.GPUBufferCreateInfo(
        Size = uint (sizeof<uint> * indexes.Length),
        Usage = SDL.GPUBufferUsageFlags.Index
    )
    let indexBuffer = SDL.CreateGPUBuffer (gpu, &bufferInfo)
    uploadDataToBuffer gpu indexBuffer indexes
    indexBuffer