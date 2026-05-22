module Physics.Query

open System.Numerics

type IPhysics =
    abstract Positions: Vector3 array
    abstract Velocities: Vector3 array