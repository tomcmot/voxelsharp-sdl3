#nowarn "9"
module Camera
open System
open System.Numerics
open System.Runtime.InteropServices

open SDL3

type Camera =
    {
        mutable position: Vector3
        mutable direction: Vector3
        mutable front: Vector3
        up: Vector3
        mutable yaw: float32
        mutable pitch: float32
        mutable zoom: float32
    }
    member this.View player =
            Matrix4x4.CreateLookAt (player+this.position, player+this.position + this.front, this.up)
    member this.Projection 
        with get () =
            Matrix4x4.CreatePerspectiveFieldOfView (Single.DegreesToRadians this.zoom, 800f/600f, 0.1f, 200f)

let camera =
      {
        position = Vector3 (0f, 0f, -5f)
        direction = Vector3(0f, 0f, 1f)
        front = Vector3(0f,0f,1f)
        up = Vector3(0f,1f,0f)
        yaw = -90f
        pitch = 0f
        zoom = 45f
      }

[<Struct; StructLayout(LayoutKind.Sequential)>]
type CameraBuffer =
    {
        ViewProj: Matrix4x4
        Model: Matrix4x4
    }

let setCameraUniform cmd player model =
    let mutable buffer =
        {
            ViewProj=camera.View player * camera.Projection
            Model=model
        }
    let ptr = NativeInterop.NativePtr.toNativeInt &&buffer 
    SDL.PushGPUVertexUniformData(cmd, 0u, ptr, uint sizeof<CameraBuffer>)

let Rotate (xOffset, yOffset) =
    camera.yaw <- camera.yaw + xOffset
    camera.pitch <- Math.Clamp(camera.pitch - yOffset, -89f, 89f)
    let yaw = Single.DegreesToRadians camera.yaw
    let pitch = Single.DegreesToRadians camera.pitch
    let direction = Vector3(
            cos yaw * cos pitch,
            sin pitch,
            sin yaw * cos pitch
        )
    camera.direction <- direction
    camera.front <- Vector3.Normalize direction
    camera.front