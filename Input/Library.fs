module Input.System
open System.Numerics
open Input.Query
open SDL3
open Microsoft.FSharp.Core.LanguagePrimitives

let handleInputState (entities: IInput) d =
    let mutable numkeys = 0
    let state = SDL.GetKeyboardState &numkeys
    let mutable velocity = Vector3(0f,0f,0f)
    let front, up = entities.PlayerFacing
    let right = Vector3.Normalize (Vector3.Cross (front, up))

    let forwardInput = 
        if state[EnumToValue SDL.Scancode.W] then 1f 
        elif state[EnumToValue SDL.Scancode.S] then -1f 
        else 0f

    let sideInput = 
        if state[EnumToValue SDL.Scancode.D] then 1f 
        elif state[EnumToValue SDL.Scancode.A] then -1f 
        else 0f
        
    velocity <- velocity + front * forwardInput
    velocity <- velocity + right * sideInput

    entities.PlayerVelocity <- velocity

let mutable private lastPosition = None
let private lookSensitivity = 0.2f
let handleMouseEvent (entities: IInput) (event: SDL.Event) =
    if EnumOfValue event.Type = SDL.EventType.MouseMotion then
        match lastPosition with
        | None -> 
            lastPosition <- Some (Vector2(event.Motion.X, event.Motion.Y))
        | Some pos ->
            let xOffset = (event.Motion.X - pos.X) * lookSensitivity
            let yOffset = (event.Motion.Y - pos.Y) * lookSensitivity
            lastPosition <- Some (Vector2(event.Motion.X, event.Motion.Y))
            entities.RotateCamera xOffset yOffset
