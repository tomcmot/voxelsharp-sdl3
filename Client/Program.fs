open System.Numerics
open Entities
open Entry
open RenderSystem
open Physics.System
open Shared.Block
open Shared.Chunk
[<EntryPoint>]
let main _ =
    let blocks = LoadBlockRegistry ()
    let entities = 
        {
            blocks = blocks
            chunks = Generate blocks exampleGenerator
            player = 0
            facing = [| Vector3(0f,0f,1f)|]
            positions = [|Vector3.Zero|]
            velocities = [|Vector3.Zero|]
        }
    let systems gpu window = 
        {
            InputSystems = fun e -> 
                Input.System.handleMouseEvent entities e
            DeltaSystems = fun d -> 
                Input.System.handleInputState entities d
                physics entities d
                render (gpu, window) entities d
            CleanupSystems = fun () -> 
                ()
        }
    run systems
    0
