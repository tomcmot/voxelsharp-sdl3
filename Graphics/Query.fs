module Graphics.Query
open System.Numerics
open Shared.Block
open Shared.Chunk
type IRender =
    abstract PlayerPosition:Vector3
    abstract Chunk: Chunk
    abstract Blocks: BlockSource 