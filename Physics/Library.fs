module Physics.System
open Physics.Query

let physics (entities:IPhysics) (d: float32) = 
    for i = 0 to entities.Positions.Length - 1 do
        entities.Positions[i] <- entities.Positions[i] + entities.Velocities[i] * d
        printf "entity: %i; position: %A\n" i entities.Positions[i]
