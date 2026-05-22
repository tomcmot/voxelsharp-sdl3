module Input.Query

open System.Numerics
type IInput =
    abstract PlayerVelocity: Vector3 with get,set
    abstract PlayerFacing: Vector3 * Vector3 with get
    abstract RotateCamera : float32 -> float32 -> unit