module Shared.Entity
open System.Collections.Generic
type EntitySource<'T>() =
    let mutable maxId = 0u
    let mutable openIds = [] 
    let entities = Dictionary<uint, 'T>()
    member _.Add (entity: 'T) =
        let id =
            match openIds with
            | id :: rest ->
                openIds <- rest
                id
            | [] ->
                maxId <- maxId + 1u
                maxId
        entities.Add(id, entity)
        id
    member _.Remove (id: uint) =
        if entities.Remove(id) then
            openIds <- id :: openIds
    member _.Get (id: uint) =
        match entities.TryGetValue(id) with
        | true, entity -> Some entity
        | false, _ -> None