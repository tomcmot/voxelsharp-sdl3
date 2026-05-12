module Shared.Chunk
open Block

type Chunk = BlockId array
type Direction =
    | PosX | PosY | PosZ
    | NegX | NegY | NegZ
let directions = [| PosX; PosY; PosZ; NegX; NegY; NegZ|]
let ChunkDim = 16
let ChunkSize = ChunkDim * ChunkDim * ChunkDim

let inline idx i =
    struct(i &&& 0xF, i >>> 4 &&& 0xF,i >>> 8 &&& 0xF)
let inline undx (struct(x,y,z)) =
    z <<< 8 ||| (y <<< 4) ||| x
let Generate (blocks: BlockSource) f =
    match f blocks with
    | Ok b -> 
        Array.init ChunkSize (idx >> b)
    | Error  e -> failwith e

let exampleGenerator (blocks: BlockSource) =
    let blockIndexes = findAll [|"core:air";  "core:dirt"; "core:grass"; "core:lamp"|] blocks
    if blockIndexes.Count = 4 then
        Ok (fun (struct(x,y,z)) ->
            if y < 3 then blockIndexes |> Map.find "core:dirt"
            elif y = 4 then blockIndexes |> Map.find "core:grass"
            elif x = z && x = 8 then blockIndexes |> Map.find "core:lamp"
            else blockIndexes |> Map.find "core:air")
    else
        Error (sprintf "Could not find all blocks; found %A\n" blockIndexes)

let positionAt (struct(x,y,z)) = function
    | PosX -> struct(x+1,y,z)
    | PosY -> struct(x,y+1,z)
    | PosZ -> struct(x,y,z+1)
    | NegX -> struct(x-1,y,z)
    | NegY -> struct(x,y-1,z)
    | NegZ -> struct(x,y,z-1)

let getNeighborAt (chunk: Chunk) pos dir =
    let safeGet pos =
        let struct(x,y,z) = pos
        if x < 0 || y < 0 || z < 0 || x >= ChunkDim || y >= ChunkDim || z >= ChunkDim
        then 0
        else chunk[undx pos]
    safeGet (positionAt pos dir)


let getVoxel (chunk:Chunk) pos =
    chunk[undx pos]
let setVoxel (chunk:Chunk) id pos =
    chunk[undx pos] <- id