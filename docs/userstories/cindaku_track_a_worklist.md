# Cindaku Boss Fight — Track A Worklist (Greybox Mechanics & State Logic)

Source: [cindakubossfight.md](file:///d:/Unity/Projects/Gurindam/docs/userstories/cindakubossfight.md)

## Scope & Existing Codebase Context

Track A focuses on pure Unity C# state machines, hitboxes/hurtboxes, timers, and spatial geometry using basic primitives and solid debug colors.

Existing gameplay scripts in `Assets/Scripts/` that Track A will integrate with or extend:
- `IDamageable.cs` (`Assets/Scripts/Interfaces/IDamageable.cs`) — damage contract
- `Hurtbox.cs` (`Assets/Scripts/Hurtbox.cs`) — hurtbox collision handling
- `Player.cs` (`Assets/Scripts/Player.cs`) — player combat, parry, and charged ranged attack integration
- `Enemy.cs` (`Assets/Scripts/Enemy.cs`) — base enemy behavior / reference patterns

---

## Milestone 1: The Core Stagger Loop

### 1. Hitbox Polarity & Parry-Break (US-M1)
- [ ] Define an attack hitbox data structure (e.g., `BossHitboxData` / `AttackHitbox`) with an `isParryable` boolean flag, damage, knockback, and active duration.
- [ ] Implement a boss hitbox component that exposes `isParryable` to colliding player parry/hurtbox checks.
- [ ] Ensure player parry collider overlap with an `isParryable = true` hitbox triggers the boss state transition `NeutralAttackState` → `StaggeredState`.
- [ ] **Player Parry System (Prerequisite):** Add a parry input/state, active parry window timer, and parry trigger collider on `Player` that detects `BossAttackHitbox` and calls `TryParry()`.
- [ ] Ensure `isParryable = false` hitboxes bypass parry and deal normal damage/knockback.
- [ ] Add a configurable stagger duration timer (`5.0s–8.0s`).

### 2. Stagger Movement & Wake-Up Repulse (US-M2)
- [ ] Implement two-stage movement inside `StaggeredState`:
  - Stage 1 (`0s–4s`): Stationary, applying standard/boosted incoming damage multiplier.
  - Stage 2 (`4s–8s`): Slow backward translation away from the player.
- [ ] Add a wake-up warning trigger at `T - 1.2s` remaining on the stagger timer.
- [ ] At `T = 0s`, spawn an unparryable circular knockback hitbox (`Ancestral Repulse`) to push the player out and transition back to neutral.

### 3. Phase HP Notches (US-M3)
- [ ] Implement a boss HP controller (implementing `IDamageable` or wrapping `Hurtbox`) with configurable phase threshold notches (e.g., `65%`, `25%`, `5%`).
- [ ] Add damage clamping during `StaggeredState` so incoming damage cannot reduce HP past the next active threshold notch.
- [ ] Immediately trigger the `1.2s` wake-up repulse sequence as soon as a threshold notch is reached.

---

## Milestone 2: Isometric Spatial Zoning & Ranged Utility

### 4. Telegraph Hitbox Spawner (US-M4)
- [ ] Build a reusable ground-telegraph controller supporting basic greybox shapes:
  - Line
  - Cone
  - Crescent
  - Circle
- [ ] Add a configurable anticipation timer (`0.6s–1.0s`) with visual fill/progress using solid debug colors.
- [ ] Sync hitbox activation strictly to the end of the anticipation timer, then clean up/disable the telegraph.

### 5. Destructible Props & Ranged Interaction (US-M5) — *Discarded (Out of Scope)*
- [ ] **Censer Entity:**
  - [ ] Create Censer prefab/script that spawns an expanding DoT trigger zone.
  - [ ] Destroy Censer upon taking 1 hit from the player's charged ranged projectile or a mid-air parry.
  - [ ] Emit an event/callback when destroyed (used by Phase 1 sequencer to queue `Ancestral Thrust`).
- [ ] **Boundary Stone Entity:**
  - [ ] Place 4 static Boundary Stone colliders around the arena.
  - [ ] Shatter a stone if Cindaku collides with it during a missed lunge, applying a `2.0s` stun to Cindaku.
  - [ ] If hit by a player's charged ranged shot while Cindaku is perched on it, drop Cindaku into a parryable dive attack.

---

## Milestone 3: Phase Movesets (Logic Only)

### 6. Phase 1 Attack Sequencer — 100%–65% HP (US-M6)
- [ ] Implement Phase 1 state/sequencer loop:
  - [ ] **Silek Harimau:** 2–3 chained directional crescent telegraphs with forward root motion/velocity.
  - [ ] **Talisman Fan:** Spawn 5 projectile primitives that track player position for `1.5s`, lock trajectory, and fire straight.
  - [ ] **Ancestral Thrust:** Straight-line lunge (`isParryable = true`) queued after a 3-hit combo or upon Censer destruction.

### 7. Phase 2 Attack Sequencer — 65%–25% HP (US-M7)
- [ ] Implement ~15% playable arena bounds shrink upon crossing `65%` HP.
- [ ] Implement Phase 2 attacks:
  - [ ] **Mist Stalk:** Perimeter spawn point locks a lane across the arena, snaps to a new angle 1–2 times (feint), then dashes across; ends the 3rd dash in center arena with **Howl Pulse** (an expanding ring collider where only the outer ring edge has `isParryable = true`).
  - [ ] **Phantom Pack:** Spawn 3 circling entities (2 fake, 1 real); hitting the real entity with a charged shot despawns the fakes and triggers a parryable counter-lunge.

### 8. Phase 3 & Climax Sequencer — 25%–0% HP (US-M8)
- [ ] Implement **Duality Combo:** Concurrent execution of ground-circle telegraphs and delayed (`0.3s`) linear dash hitboxes.
- [ ] Implement **Final Standoff (`5%` HP):**
  - [ ] Shrink arena bounds to a tight central circle.
  - [ ] Wind up a `2.0s` arena-covering slam with an active `isParryable = true` window right before impact.
  - [ ] Successful parry transitions into an uncapped `8.0s` stagger.

---

## Suggested Implementation Order (Dependencies)
1. **Hitbox Polarity (`isParryable`) + Telegraph Spawner** — foundational for all attacks.
2. **Boss HP Controller (Notches) + `StaggeredState` (2-stage movement & `Ancestral Repulse`)** — completes Milestone 1.
3. **Destructible Props (`Censer`, `Boundary Stone`)** — completes Milestone 2.
4. **Phase 1 → Phase 2 → Phase 3 Sequencers** — builds on Milestones 1 & 2.
