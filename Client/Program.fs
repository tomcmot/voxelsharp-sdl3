open Entry
open RenderSystem
open Physics
open Shared.Block
open Shared.Chunk
let renderable e = e
let physicsable e = e

type Entities =
    {
        blocks: BlockSource
        chunks: Chunk
    }

[<EntryPoint>]
let main _ =
    let blocks = LoadBlockRegistry ()
    let entities = 
        {
            blocks = blocks
            chunks = Generate blocks exampleGenerator
        }
    let systems gpu window = 
        {
            InputSystems = fun _ -> ()
            DeltaSystems = fun d -> 
                render (gpu, window) entities.chunks entities.blocks d
                physics (physicsable entities) d
            CleanupSystems = fun () -> 
                ()
        }
    run systems
    0
