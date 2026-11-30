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
    Fall --> Jump: jump within coyote time
    Fall --> Dash: air dash (1 per airtime)
    Fall --> Idle: landed, no input
    Fall --> Run: landed, moving
    Dash --> Jump: jump during ground dash
    Dash --> Idle: done, grounded
    Dash --> Run: done, grounded + moving
    Dash --> Fall: done, airborne
```

Attack, AirAttack and Hitstun join on Day 2–3.

## Enemy

Day 3: Approach → Telegraph → Attack, plus Stagger, KnockedDown, Dead.
