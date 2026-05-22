module Entities
open System.Numerics
open Shared.Block
open Shared.Chunk

type Entities =
    {
        blocks: BlockSource
        chunks: Chunk
        player: int
        facing: Vector3 array
        positions: Vector3 array
        velocities: Vector3 array
    }
    interface Graphics.Query.IRender with
        member this.PlayerPosition = this.positions[this.player]
        member this.Blocks = this.blocks
        member this.Chunk = this.chunks
    interface Physics.Query.IPhysics with
        member this.Positions = this.positions
        member this.Velocities = this.velocities
    interface Input.Query.IInput with
        member this.PlayerVelocity
                    with get (): Vector3 = this.velocities[this.player]
                     and set (value: Vector3) = this.velocities[this.player] <- value
        member this.RotateCamera (x: float32) (y: float32): unit = 
                this.facing[this.player] <- Camera.Rotate (x, y)
        member this.PlayerFacing =
            this.facing[this.player], Vector3.UnitY