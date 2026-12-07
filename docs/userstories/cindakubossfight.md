### Track A: Greybox Mechanics & State Logic (Vertical Slice First)

_Focus: Pure Unity C# state machines, hitboxes/hurtboxes, timers, and spatial geometry using basic primitives and solid debug colors._

#### Milestone 1: The Core Stagger Loop

- **US-M1 (Hitbox Polarity & Parry-Break):** As a player, I want Cindaku's attacks to strictly distinguish between unparryable damage and parryable core-exposed strikes so I can trigger a stagger state by parrying at the right moment.
- **Deliverables:**
- Attack hitbox data structure with a boolean flag (`isParryable`).
- State machine transition (`NeutralAttackState` → `StaggeredState`) triggered exclusively when the player's parry collider overlaps an active `isParryable = true` hitbox.
- Configurable stagger timer (`5.0s–8.0s`).

- **US-M2 (Stagger Movement & Wake-Up Repulse):** As a player, I want Cindaku to shift from a stationary state to a slow retreat midway through the stagger, then force me out with a shockwave at the end so the beatdown has clear pacing and a disengage check.
- **Deliverables:**
- Two-stage stagger logic: stationary (`0s–4s`, standard/boosted damage multiplier) transitioning to slow backward translation away from the player (`4s–8s`).
- Wake-up timer trigger at `T - 1.2s` that spawns an unparryable circular knockback hitbox (`Ancestral Repulse`) at `T = 0s` to reset neutral.

- **US-M3 (Phase HP Notches & Multi-Bar Transitions):** As a player, I want my beatdown damage to stop at specific health thresholds so I cannot accidentally skip entire boss phases in one stagger, with Phase 2 and Phase 3 each starting on a restored full HP bar.
- **Deliverables:**
- HP controller with configurable threshold clamps (`65%`, `25%`, `5%`).
- Damage clamp logic during `StaggeredState` that immediately forces the `1.2s` wake-up repulse sequence as soon as a threshold notch is reached.
- Invulnerable `PhaseTransition` state after the `65%` (Phase 2) and `25%` (Phase 3) wake-up repulses that restores full HP and repositions Cindaku to arena center; `5%` (Final Standoff) enters without healing.

#### Milestone 2: Isometric Spatial Zoning & Ranged Utility

- **US-M4 (Telegraph Hitbox Spawner):** As a player, I want unparryable attacks to project their exact hitbox shapes onto the floor before dealing damage so I can dash out of danger zones cleanly.
- **Deliverables:**
- Reusable ground-telegraph controller supporting basic shapes (line, cone, crescent, circle) with an anticipation timer (`0.6s–1.0s`).
- Hitbox activation synced strictly to the end of the anticipation timer.

- **US-M5 (Destructible Props & Ranged Interaction):** As a player, I want my charged ranged attack to destroy arena hazards and knock Cindaku off elevated perches so my cooldown has tactical value outside of raw damage.
- **Deliverables:**
- **Censer Entity:** Spawns an expanding DoT trigger zone; destroyed upon taking 1 hit from the player's charged ranged projectile or mid-air parry.
- **Boundary Stone Entity:** Four static colliders; shatters if Cindaku collides with one during a missed lunge (applying a `2.0s` stun), or drops a perched Cindaku into a parryable dive attack when hit by a charged ranged shot.

#### Milestone 3: Phase Movesets (Logic Only)

- **US-M6 (Phase 1 Attack Sequencer — 100%–65% HP):** As a player, I want Cindaku to run patterned melee lunges, projectile spreads, and censer throws that funnel into a parryable thrust.
- **Deliverables:**
- **Silek Harimau:** 2–3 chained directional crescent telegraphs with forward root motion/velocity.
- **Talisman Fan:** Spawns 5 projectile primitives that track player position for `1.5s`, lock trajectory, and fire straight.
- **Ancestral Thrust:** Straight-line lunge (`isParryable = true`) queued after a 3-hit combo or censer destruction.

- **US-M7 (Phase 2 Attack Sequencer — 65%–25% HP):** As a player, I want Cindaku to use arena-edge dashes, illusion clones, and perch attacks that resolve into high-stakes parry checks.
- **Deliverables:**
- Playable arena bounds shrink by ~15% upon crossing `65%` HP.
- **Mist Stalk:** Perimeter spawn point locks a lane across the arena, snaps to a new angle 1–2 times (feint), then dashes across; ends the 3rd dash in center arena with **Howl Pulse** (an expanding ring collider where only the outer ring edge has `isParryable = true`).
- **Phantom Pack:** Spawns 3 circling entities (2 fake, 1 real); hitting the real entity with a charged ranged shot despawns the fakes and triggers a parryable counter-lunge.

- **US-M8 (Phase 3 & Climax Sequencer — 25%–0% HP):** As a player, I want the final phase to overlap ground hazards with dash attacks, ending in a sudden-death parry check at 5% HP.
- **Deliverables:**
- **Duality Combo:** Concurrent execution of ground-circle telegraphs and delayed (`0.3s`) linear dash hitboxes; every 3rd dash is a parryable body dash that enforces a minimum dash distance (`10f`, dashing past closer players) and covers longer distances within the same fixed duration (`0.4s`).
- **Final Standoff (`5%` HP):** Arena bounds shrink to a tight central circle; hitting the `5%` threshold triggers an immediate radial knockback/blowback to prevent parry spawn-camping, then Cindaku winds up a `2.0s` arena-covering slam with an active `isParryable = true` window right before impact (repeating cleanly if dodged, or leading into an uncapped `8.0s` stagger when parried).

---

### Track B: Audiovisual Polish & Juice (Post-Vertical Slice)

_Focus: Replacing greybox debug shapes, flat colors, and silent timers with authentic Kerinci atmosphere, clear visual hierarchy, and combat feedback._

- **US-AV1 (Telegraph & Core Readability Shaders):** Replace flat debug shapes with custom isometric ground shaders—deep crimson/ash filling runes for unparryable zones, and a high-contrast amber/cyan chest sigil shader + lens flare glint for `isParryable` frames.
- **US-AV2 (Stagger & Wake-Up Feedback):** Add hitstop frames, directional camera shake, cracked chest sigil emissives, inward spirit-mist suction particles during the `1.2s` wake-up warning, and a distortion shockwave ring for _Ancestral Repulse_.
- **US-AV3 (Character Forms & Spectral Overlay):** Hook up human _silat_ animations, weretiger transformation VFX, and the translucent spectral tiger mesh overlay for Phase 3's desynchronized attacks.
- **US-AV4 (Environment & Atmospheric Mist):** Build the animated perimeter fog wall, volumetric _kemenyan_ incense smoke rings, glowing pawprint decals on the real _Phantom Pack_ tiger, and fracture/shatter animations for the four Sacred Boundary Stones.
- **US-AV5 (Audio Telegraphing & Foley):** Layer distinct sound cues so players can react by ear—a sharp metallic chime on every parry glint, a rising pitch wind-up before wake-up repulses, rustling leaves/tiger growls during _Mist Stalk_ feints, and heavy bass drops on beatdown finishers.
