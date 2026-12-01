# State machines

Both FSMs run on the shared `StateMachine<TOwner>` (`Scripts/Core`). Each state owns its exits.

## Player

```mermaid
stateDiagram-v2
    [*] --> Idle
    Idle --> Walk: move input
    Idle --> Run: double-tapped direction
    Walk --> Run: double-tap
    Run --> Walk: direction released / reversed
    Walk --> Idle: no input
    Run --> Idle: no input
    Idle --> Jump: jump (buffered)
    Walk --> Jump: jump
    Run --> Jump: jump
    Idle --> Fall: left ground / down+jump on one-way
    Walk --> Fall: left ground
    Run --> Fall: left ground
    Jump --> Fall: vertical speed <= 0
    Fall --> Jump: jump within coyote time
    Fall --> Idle: landed
    Idle --> Attack: attack / kick (buffered)
    Walk --> Attack: attack / kick
    Run --> Attack: attack / kick
    Attack --> Attack: next combo step
    Attack --> Idle: done
    Jump --> AirAttack: attack / kick
    Fall --> AirAttack: attack / kick
    Jump --> DiveStomp: down + attack
    Fall --> DiveStomp: down + attack
    AirAttack --> Fall: done
    AirAttack --> Idle: landed
    DiveStomp --> Fall: hit (bounce)
    DiveStomp --> Idle: landed + recovery
    Idle --> Parry: parry (Shift)
    Walk --> Parry: parry
    Parry --> Idle: swing done
    Idle --> Block: block held (K)
    Walk --> Block: block held
    Block --> Idle: released
    Attack --> Hitstun: attack parried by enemy
    Idle --> Hitstun: hit by enemy
    Walk --> Hitstun: hit
    Attack --> Hitstun: hit
    Hitstun --> Idle: stun over
```

`Attack` is one state for every ground attack: the three combo steps (shown as Attack1/2/3, re-entering starts the next step) and the standalone Kick (doesn't chain yet). `AirAttack` covers air punch, air uppercut (Up) and flying kick. `DiveStomp` is experimental. Hitstun joins with enemies.

## Enemy (grunt)

```mermaid
stateDiagram-v2
    [*] --> Patrol
    Patrol --> Approach: player within sight range, or hit (shows !)
    Approach --> Patrol: player out of sight for loseTime (shows ?)
    Approach --> Telegraph: in range + off cooldown + got attack token
    Telegraph --> Attack: target beat reached (beat clock)
    Attack --> Approach: recovery done (token released)
    Approach --> Parry: TryParry (placeholder: reactive chance)
    Approach --> Block: TryBlock
    Telegraph --> Parry: TryParry
    Telegraph --> Block: TryBlock
    Parry --> Approach: swing done
    Block --> Approach: block time over
    Attack --> Stagger: strike parried by player
    Approach --> Stagger: hit
    Telegraph --> Stagger: hit (interrupts wind-up)
    Attack --> Stagger: hit
    Stagger --> Approach: stagger time over
    Approach --> KnockedDown: launched (knockback.y >= threshold) or hit airborne
    Stagger --> KnockedDown: launched
    KnockedDown --> KnockedDown: juggled
    KnockedDown --> Approach: landed + get-up time
    Approach --> Dead: health 0
    Stagger --> Dead: health 0
    KnockedDown --> Dead: health 0
    Dead --> [*]: deactivated (respawner/pool reuses it)
```

Player side: any enemy hit → `Hitstun` (knockback, no control), then i-frames.
