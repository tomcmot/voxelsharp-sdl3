open Entry
open RenderSystem
open Physics

let renderable e = e
let physicsable e = e

[<EntryPoint>]
let main _ =
    let entities = []
    let systems gpu window = 
        let renderer, renderCleanup = Render gpu window
        {
            InputSystems = fun _ -> ()
            DeltaSystems = fun d -> 
                renderer (renderable entities) d
                physics (physicsable entities) d
            CleanupSystems = fun () -> 
                renderCleanup ()
        }
    run systems
    0
