module Entry

open SDL3
open Microsoft.FSharp.Core.LanguagePrimitives

type Systems =
    {
        InputSystems: SDL.Event -> unit
        DeltaSystems: float32 -> unit
        CleanupSystems: unit -> unit
    }

let mutable private lastTime = 0UL

let private tick () =
    let currentTime = SDL.GetTicks()
    let delta = float32 (currentTime - lastTime) / 1000f
    lastTime <- currentTime
    delta

let run init =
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
    SDL.SetHint(SDL.Hints.RenderVulkanDebug, "1") |> ignore
    let {InputSystems=inputSystems; DeltaSystems=deltaSystems; CleanupSystems=cleanupSystems} = init gpu window
    let mutable loop = true
    while loop do
        let delta = tick()
        printf "delta %f\n" delta
        let mutable event = SDL.Event()
        while SDL.PollEvent &event do
            if EnumOfValue event.Type = SDL.EventType.Quit then
                loop <- false
            inputSystems event
        deltaSystems delta
    cleanupSystems ()
    SDL.DestroyWindow window
    SDL.Quit()