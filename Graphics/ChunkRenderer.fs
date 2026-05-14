module ChunkRenderer
open System.Numerics
open Shared.Block
open Shared.Chunk
open Vertex

let getVertexCount (mesh: float32[]): uint =
    uint mesh.Length / 8u

type GreedyRect = 
    {
        A: int
        B: int
        W: int
        H: int
        BlockId: BlockId
    }

let voxelForDir (chunk: Chunk) (blocks: BlockSource) (dir : Direction) a b slice =
    let showVoxel x y z =
        if (get (getNeighborAt chunk struct(x, y, z) dir) blocks).solid |> not
        then getVoxel chunk struct(x, y, z)
        else 0
    match dir with
    | PosX | NegX -> 
        showVoxel slice a b
    | PosY | NegY -> 
        showVoxel a slice b
    | PosZ | NegZ -> 
        showVoxel a b slice
let buildMaskForSlice chunk blocks dir slice =
    Array2D.init 16 16 (fun a b -> voxelForDir chunk blocks dir a b slice)

let greedyRectForSlice (blocks: BlockSource) (mask : BlockId [,]) =
    let validRow face i j w =
        let mutable valid = true
        let mutable j' = j
        while valid && j' < j + w do
            if mask[i, j'] <> face then
                valid <- false
            j' <- j' + 1
        valid
            
    let clearPositions i j h w =
        for x = i to i + h - 1 do
            for y = j to j + w - 1 do
                mask[x,y] <- 0

    let mutable rects = []
    for i = 0 to 15 do
        for j = 0 to 15 do
            let face = mask[i,j]
            if not <| (get face blocks).solid then
                let mutable w = 1
                while j+w < 16 && mask[i,j+w] = face  do
                    w <- w + 1
                let mutable h = 1
                while  i + h < 16  && validRow face (i+h) j w do
                    h <- h + 1

                clearPositions i j h w
                rects <- 
                    {
                        A = i
                        B = j
                        H = h
                        W = w
                        BlockId = face
                    } :: rects
    rects
let emitTriangles (offset:Vector3) (dir: Direction) slice (rect: GreedyRect) =
    let h = float32 rect.H
    let w = float32 rect.W
    let {A=a; B=b} = rect
    let t0, tw, th =
            0f, w, h
    match dir with
    | PosX ->
        let x = float32 slice + offset.X
        let y = float32 a + offset.Y
        let z = float32 b + offset.Z
        let x1 = x+1f
        let y1 = y+h
        let z1 = z+w
        [|
        {Position=Vector3(x1, y, z);  Normal=Vector3(1f, 0f, 0f); UV=Vector2(t0, t0)}
        {Position=Vector3(x1, y, z1); Normal=Vector3(1f, 0f, 0f); UV=Vector2(tw, t0)}
        {Position=Vector3(x1, y1, z1);Normal=Vector3(1f, 0f, 0f); UV=Vector2(tw, th)}
        {Position=Vector3(x1, y1, z); Normal=Vector3(1f, 0f, 0f); UV=Vector2(t0, th)}
        |]
    | PosY -> 
        let x = float32 a + offset.X
        let y = float32 slice + offset.Y
        let z = float32 b + offset.Z
        let x1 = x+h
        let y1 = y+1f
        let z1 = z+w
        [|
        {Position=Vector3(x, y1, z);  Normal=Vector3(0f, 1f, 0f); UV=Vector2(t0, t0)}
        {Position=Vector3(x1, y1, z); Normal=Vector3(0f, 1f, 0f); UV=Vector2(tw, t0)}
        {Position=Vector3(x1, y1, z1);Normal=Vector3(0f, 1f, 0f); UV=Vector2(tw, th)}
        {Position=Vector3(x, y1, z1); Normal=Vector3(0f, 1f, 0f); UV=Vector2(t0, th)}
        |]
    | PosZ ->
        let x = float32 a + offset.X
        let y = float32 b + offset.Y
        let z = float32 slice + offset.Z
        let x1 = x+h
        let y1 = y+w
        let z1 = z+1f
    
        [|
        {Position=Vector3(x, y, z1); Normal=Vector3(0f, 0f, 1f); UV=Vector2(t0, t0)}
        {Position=Vector3(x1, y, z1); Normal=Vector3(0f, 0f, 1f); UV=Vector2(th, t0)}
        {Position=Vector3(x1, y1, z1); Normal=Vector3(0f, 0f, 1f); UV=Vector2(th, tw)}
        {Position=Vector3(x, y1, z1); Normal=Vector3(0f, 0f, 1f); UV=Vector2(t0, tw)}
        |]
    | NegX -> 
        let x = float32 slice + offset.X
        let y = float32 a + offset.Y
        let z = float32 b + offset.Z
        let y1 = y + h 
        let z1 = z+w
        [|
        // Triangle 1: (x,y1,z1), (x,y1,z), (x,y,z)
        // Position // Normal    //texture coord
        {Position=Vector3(x, y1, z1); Normal=Vector3(-1f, 0f, 0f); UV=Vector2(t0, t0)}
        {Position=Vector3(x, y1, z); Normal=Vector3(-1f, 0f, 0f); UV=Vector2(tw, t0)}
        {Position=Vector3(x, y, z); Normal=Vector3(-1f, 0f, 0f); UV=Vector2(tw, th)}
        {Position=Vector3(x, y, z1); Normal=Vector3(-1f, 0f, 0f); UV=Vector2(t0, th)}
        |]
    | NegY -> 
        let x = float32 a + offset.X
        let y = float32 slice + offset.Y
        let z = float32 b + offset.Z
        let x1 = x+h
        let z1 = z+w
        [|
        // Triangle 1: (x1,y,z1), (x,y,z1), (x,y,z)
        // Position // Normal    //texture coord
        {Position=Vector3(x1, y, z1); Normal=Vector3(0f, -1f, 0f); UV=Vector2(t0, t0)}
        {Position=Vector3(x, y, z1); Normal=Vector3(0f, -1f, 0f); UV=Vector2(tw, t0)}
        {Position=Vector3(x, y, z); Normal=Vector3(0f, -1f, 0f); UV=Vector2(tw, th)}
        {Position=Vector3(x1, y, z); Normal=Vector3(0f, -1f, 0f); UV=Vector2(t0, th)}
        |]
    | NegZ -> 
        let x = float32 a + offset.X
        let y = float32 b + offset.Y
        let z = float32 slice + offset.Z
        let x1 = x+h
        let y1 = y+w
        [|
        // Triangle 1: (x1,y1,z), (x,y1,z), (x,y,z)
        // Position // Normal    //texture coord
        {Position=Vector3(x1, y1, z); Normal=Vector3(0f, 0f, -1f); UV=Vector2(t0, t0)}
        {Position=Vector3(x, y1, z); Normal=Vector3(0f, 0f, -1f); UV=Vector2(th, t0)}
        {Position=Vector3(x, y, z); Normal=Vector3(0f, 0f, -1f); UV=Vector2(th, tw)}
        {Position=Vector3(x1, y, z); Normal=Vector3(0f, 0f, -1f); UV=Vector2(t0, tw)}
        |]

let generateMeshGreedy offset (chunk: Chunk) (blocks:BlockSource)=
    let verts = ResizeArray<Vertex> 100
    let indexs = ResizeArray<uint> 100
    for dir in  directions do
        for i = 0 to 15 do
            let mask = buildMaskForSlice chunk blocks dir i
            let rects = greedyRectForSlice blocks mask
            for r = 0 to rects.Length - 1 do
                let triangles = emitTriangles offset dir i rects[r]
                let indexes = [|
                    0u + uint verts.Count
                    1u + uint verts.Count
                    2u + uint verts.Count
                    0u + uint verts.Count
                    2u + uint verts.Count
                    3u + uint verts.Count
                |]
                verts.AddRange(triangles)
                indexs.AddRange(indexes)
    verts.ToArray (), indexs.ToArray()

let getLightPositions (coords:Vector3) (chunk: Chunk) (blocks:BlockSource) =
    seq {
        for i = 0 to chunk.Length - 1 do
            if Option.isSome (get chunk[i] blocks).light  then
                let struct(x,y,z) = idx i
                yield Vector3(float32 x, float32 y, float32 z) + coords
    }
