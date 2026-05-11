module Texture

open SDL3

let loadTexture path renderer =
    let texture = Image.LoadTexture (renderer, path)
    if texture = 0n then
        failwith (sprintf "Failed to load texture: %s" (SDL.GetError()))
    texture

