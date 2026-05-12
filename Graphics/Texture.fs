module Texture

open SDL3

let loadTexture path gpu  =
    let cmdbuff = SDL.AcquireGPUCommandBuffer gpu
    let copyPass = SDL.BeginGPUCopyPass cmdbuff
    let texture, _, _ = Image.LoadGPUTexture (gpu, copyPass, path)
    SDL.EndGPUCopyPass copyPass
    SDL.SubmitGPUCommandBuffer cmdbuff |> ignore
    if texture = 0n then
        failwith (sprintf "Failed to load texture: %s" (SDL.GetError()))
    
    texture

let makeSampler gpu =
    let info = SDL.GPUSamplerCreateInfo(
        MinFilter = SDL.GPUFilter.Nearest,
        MagFilter = SDL.GPUFilter.Nearest,
        MipmapMode = SDL.GPUSamplerMipmapMode.Nearest,
        AddressModeU = SDL.GPUSamplerAddressMode.Repeat,
        AddressModeV = SDL.GPUSamplerAddressMode.Repeat,
        AddressModeW = SDL.GPUSamplerAddressMode.Repeat
    )
    SDL.CreateGPUSampler (gpu, &info)