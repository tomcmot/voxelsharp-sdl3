module Shared.Block
open System
open System.IO
open Thoth.Json.Net

type BlockId = int

type Block = 
    {
        id: string
        display: string
        texture: string option
        solid: bool
        light: int option
    }

type BlockSource = private Source of Block array

let LoadBlockRegistry () : BlockSource =
    let blockfile = Path.Combine [|AppContext.BaseDirectory; "blocks.json"|]
    let contents = File.ReadAllText blockfile
    match Decode.Auto.fromString<Block list> contents with
        | Ok blocks -> 
            Source (Array.ofList ({id="core:void";display= "Void"; texture= None; solid=false; light=None}::blocks))
        | Error e -> failwith e

let get index (Source blocks) = blocks[index]
let map f (Source blocks) = Source (Array.map f blocks)

let tryFind id (Source blocks) = blocks |> Array.tryFind (fun b -> b.id = id)

let findAll (ids: string seq) (Source blocks) = 
    blocks 
    |> Array.mapi (fun i b -> b.id, i) 
    |> Array.filter (fun (b, _) -> ids |> Seq.contains b) 
    |> Map.ofArray