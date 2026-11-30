# State machines

Both FSMs run on the shared `StateMachine<TOwner>` (`Scripts/Core`). Each state owns its exits.

## Player

```mermaid
stateDiagram-v2
    [*] --> Idle
    Idle --> Run: move input
    Run --> Idle: no input
    Idle --> Jump: jump (buffered)
    Run --> Jump: jump (buffered)
    Idle --> Dash: dash (cooldown)
    Run --> Dash: dash (cooldown)
    Idle --> Fall: left ground / down+jump on one-way
    Run --> Fall: left ground / down+jump on one-way
    Jump --> Fall: vertical speed <= 0
    Jump --> Dash: air dash (1 per airtime)
    Jump --> AirAttack: attack / kick
    Fall --> AirAttack: attack / kick
    Jump --> DiveStomp: down + attack
    Fall --> DiveStomp: down + attack
    AirAttack --> Fall: done
    AirAttack --> Idle: landed
    DiveStomp --> Fall: hit (bounce)
    DiveStomp --> Idle: landed + recovery
    Fall --> Jump: jump within coyote time
    Fall --> Dash: air dash (1 per airtime)
    Fall --> Idle: landed, no input
    Fall --> Run: landed, moving
    Dash --> Jump: jump during ground dash
    Dash --> Idle: done, grounded
    Dash --> Run: done, grounded + moving
    Dash --> Fall: done, airborne
    Idle --> Attack: attack (buffered 0.15 s)
    Run --> Attack: attack
    Dash --> Attack: attack (dash-cancel)
    Idle --> Attack: kick (own button)
    Run --> Attack: kick
    Attack --> Attack: next step (combo window + buffered press)
    Attack --> Idle: done
    Attack --> Run: done, moving
    Attack --> Fall: done, airborne
```

`Attack` is one state for every ground attack: the three combo steps (shown as Attack1/2/3, re-entering starts the next step) and the standalone Kick (doesn't chain yet). `AirAttack` covers air punch, air uppercut (Up) and flying kick. `DiveStomp` is experimental. Hitstun joins with enemies.

## Enemy (grunt)

```mermaid
stateDiagram-v2
    [*] --> Approach
    Approach --> Telegraph: in range + off cooldown + got attack token
    Telegraph --> Attack: target beat reached (beat clock)
    Attack --> Approach: recovery done (token released)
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
