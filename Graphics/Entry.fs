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
    let currentTime = SDL.GetTicksNS()
    let delta = float32 (currentTime - lastTime) / 1000f
    lastTime <- currentTime
    delta

let run {InputSystems=inputSystems; DeltaSystems=deltaSystems; CleanupSystems=cleanupSystems} =
    if SDL.Init SDL.InitFlags.Video |> not then
        failwith (sprintf "Failed to initialize SDL: %s" (SDL.GetError()))
    let mutable window = 0n
    let mutable renderer = 0n
    if SDL.CreateWindowAndRenderer ("Foxel#", 800, 600,  EnumOfValue 0UL, &window, &renderer) |> not then
        failwith (sprintf "Failed to create window and renderer: %s" (SDL.GetError()))
    SDL.SetRenderDrawColor (renderer, 255uy, 0uy, 0uy, 255uy) |> ignore
    let mutable loop = true
    while loop do
        let delta = tick()
        let mutable event = SDL.Event()
        while SDL.PollEvent &event do
            if EnumOfValue event.Type = SDL.EventType.Quit then
                loop <- false
            inputSystems event
        SDL.RenderClear renderer |> ignore
        SDL.RenderPresent renderer |> ignore
        deltaSystems delta
    cleanupSystems ()
    SDL.DestroyRenderer renderer
    SDL.DestroyWindow window
    SDL.Quit()