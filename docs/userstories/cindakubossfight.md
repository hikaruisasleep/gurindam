### Track A: Greybox Mechanics & State Logic (Vertical Slice First)

_Focus: Unity C# state machines, hitboxes/hurtboxes, timers, and spatial geometry using basic primitives and solid debug colors._

#### Milestone 1: The Core Stagger Loop

- **US-M1 (Hitbox Polarity & Parry-Break):** As a player, I want Cindaku's attacks to separate unparryable damage from parryable core-exposed strikes so I can trigger a stagger by parrying at the right time.
- **Deliverables:**
- Attack hitbox data structure with a boolean flag (`isParryable`).
- State transition (`NeutralAttackState` → `StaggeredState`) triggered only when the player's parry collider overlaps an active `isParryable = true` hitbox.
- Configurable stagger timer (`5.0s–8.0s`).

- **US-M2 (Stagger Movement & Wake-Up Repulse):** As a player, I want Cindaku to stay stationary and then retreat midway through stagger before pushing me back with a shockwave, so the punish window has clear pacing.
- **Deliverables:**
- Two-stage stagger logic: stationary (`0s–4s`, standard/boosted damage multiplier), then slow backward movement away from the player (`4s–8s`).
- Wake-up trigger at `T - 1.2s` that spawns an unparryable circular knockback hitbox (`Ancestral Repulse`) at `T = 0s` to return to neutral.

- **US-M3 (Phase HP Notches & Multi-Bar Transitions):** As a player, I want my stagger damage to stop at health notches so I cannot skip phases in one stagger, with Phase 2 and Phase 3 each starting on a full HP bar.
- **Deliverables:**
- HP controller with configurable threshold clamps (`65%`, `25%`, `5%`).
- Damage clamp logic during `StaggeredState` that triggers the `1.2s` wake-up repulse sequence as soon as a threshold notch is hit.
- Invulnerable `PhaseTransition` state after the `65%` (Phase 2) and `25%` (Phase 3) wake-up repulses that restores full HP and moves Cindaku to arena center; `5%` (Final Standoff) enters without healing.

#### Milestone 2: Isometric Spatial Zoning & Ranged Utility

- **US-M4 (Telegraph Hitbox Spawner):** As a player, I want unparryable attacks to project their exact hitbox shapes onto the floor before impact so I can dash out of danger zones.
- **Deliverables:**
- Reusable ground-telegraph controller supporting basic shapes (line, cone, crescent, circle) with an anticipation timer (`0.6s–1.0s`).
- Hitbox activation synced to the end of the anticipation timer.

- **US-M5 (Destructible Props & Ranged Interaction):** As a player, I want my charged ranged attack to break arena hazards and drop Cindaku from perches so the cooldown has tactical value beyond raw damage.
- **Deliverables:**
- **Censer Entity:** Spawns an expanding DoT trigger zone; destroyed on 1 hit from the player's charged ranged projectile or a mid-air parry.
- **Boundary Stone Entity:** Four static colliders; shatters if Cindaku hits one during a missed lunge (applying a `2.0s` stun), or drops a perched Cindaku into a parryable dive attack when hit by a charged ranged shot.

#### Milestone 3: Phase Movesets (Logic Only)

- **US-M6 (Phase 1 Attack Sequencer — 100%–65% HP):** As a player, I want Cindaku to run patterned melee lunges, projectile fans, and censer throws that lead into a parryable thrust.
- **Deliverables:**
- **Silek Harimau:** 2–3 chained directional crescent telegraphs with forward root motion or velocity.
- **Talisman Fan:** Spawns 5 projectile primitives that track player position for `1.5s`, lock trajectory, and fire straight.
- **Ancestral Thrust:** Straight-line lunge (`isParryable = true`) queued after a 3-hit combo or censer destruction.

- **US-M7 (Phase 2 Attack Sequencer — 65%–25% HP):** As a player, I want Cindaku to use arena-edge dashes, illusion clones, and perch attacks that resolve into high-stakes parry checks.
- **Deliverables:**
- Playable arena bounds shrink by ~15% when crossing `65%` HP.
- **Mist Stalk:** Perimeter spawn point locks a lane across the arena, snaps to a new angle 1–2 times (feint), and dashes across. Ends the 3rd dash at arena center with **Howl Pulse** (an expanding ring collider where only the outer ring edge has `isParryable = true`).
- **Phantom Pack:** Spawns 3 circling entities (2 fake, 1 real); hitting the real entity with a charged ranged shot despawns the fakes and triggers a parryable counter-lunge.

- **US-M8 (Phase 3 & Climax Sequencer — 25%–0% HP):** As a player, I want the final phase to overlap ground hazards with dash attacks, ending in a sudden-death parry check at 5% HP.
- **Deliverables:**
- **Duality Combo:** Runs ground-circle telegraphs and delayed (`0.3s`) linear dash hitboxes at the same time. Every 3rd dash is a parryable body dash that enforces a minimum dash distance (`10f`, dashing past closer players) and covers longer distances within `0.4s`.
- **Final Standoff (`5%` HP):** Arena bounds shrink to a tight central circle; hitting `5%` triggers an immediate radial knockback/blowback to prevent parry spawn-camping. Then Cindaku winds up a `2.0s` arena-covering slam with an active `isParryable = true` window right before impact (repeating cleanly if dodged, or entering an uncapped `8.0s` stagger when parried).

---

### Track B: Audiovisual Polish & Juice (Post-Vertical Slice)

_Focus: Replace greybox debug shapes, flat colors, and silent timers with Kerinci atmosphere, clear visual hierarchy, and combat feedback._

- **US-AV1 (Telegraph & Core Readability Shaders):** Replace flat debug shapes with isometric ground shaders: deep crimson/ash filling runes for unparryable zones, and an amber/cyan chest sigil shader plus lens flare glint for `isParryable` frames.
- **US-AV2 (Stagger & Wake-Up Feedback):** Add hitstop frames, directional camera shake, cracked chest sigil emissives, inward spirit-mist suction particles during the `1.2s` wake-up warning, and a distortion shockwave ring for _Ancestral Repulse_.
- **US-AV3 (Character Forms & Spectral Overlay):** Wire human _silat_ animations, weretiger transformation VFX, and the translucent spectral tiger mesh overlay for Phase 3's desynchronized attacks.
- **US-AV4 (Environment & Atmospheric Mist):** Build the animated perimeter fog wall, volumetric _kemenyan_ incense smoke rings, glowing pawprint decals on the real _Phantom Pack_ tiger, and fracture animations for the four Sacred Boundary Stones.
- **US-AV5 (Audio Telegraphing & Foley):** Layer distinct audio cues so players can react by ear: a sharp metallic chime on every parry glint, a rising wind-up before wake-up repulses, rustling leaves and tiger growls during _Mist Stalk_ feints, and heavy bass drops on beatdown finishers.
