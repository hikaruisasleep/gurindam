# Domain Rules, Cultural Integrity & Asset Policy

## Project Context

**The Origin of Gurindam** is a Unity 6.2 (`6000.2.10f1`) Universal Render Pipeline (URP) 3D action-roguelite hack-and-slash game.

- **Combat:** The Scholar uses the Arbiter's Brush for melee staff combos and Inscribed Gurindam for chanted text projectiles.
- **Progression:** On defeat, The Scholar dissolves into liquid ink and returns to the Sanctuary of the Pen. Heritage Points buy permanent upgrades.
- **Narrative:** The player recovers fragments of the Gurindam Dua Belas in a fantasy realm covered by a dark fog of forgetfulness.
- **Cultural grounding:** Malay cultural heritage, classical literature, and Nusantara mythology form the core identity. Featured figures and creatures include Raja Ali Haji, Putri Tujuh, Cindaku, Gajah Mina, Sang Kelembai, Toyol, Durjana, and Londo.

## Licensing & Asset Tracking

- Gameplay code, systems, and tools use GNU GPLv3 ([LICENSE](../LICENSE)).
- Narrative lore, 3D models, textures, audio, and character designs use CC BY-NC-SA 4.0 ([LICENSE-ASSETS](../LICENSE-ASSETS)).
- **Git LFS:** `.gitattributes` tracks `*.fbx`, `*.blend`, `*.psd`, and `*.png` through Git LFS. Follow this rule for binary assets.
- **Vendor content:** `Assets/ThirdParty/PolytopeStudio` and `Assets/ThirdParty/HovlStudio` are intentionally tracked. Never delete them during cleanup.

## Domain-Specific Requirements

Check these requirements on every gameplay, enemy, or progression change:

### Death and Respawn

- Reset all combat states cleanly.
- Cancel active projectile coroutines and tweens.
- Route defeat through `PlayerDeathHandler.cs`.
- Ensure respawn causes no missing-reference exceptions.

### Pause and Scene Transitions

- Make tweens, audio, and physics effects respect `Time.timeScale` or implement explicit pause/resume logic.
- Clean up transient gameplay state during scene transitions.

### Hitbox and Hurtbox Timing

- Ensure dodge and hit invulnerability frames prevent repeated damage from overlapping colliders.
- Keep collision handling aligned with intended combat timing.

### Heritage Progression

- Keep Heritage Points and unlocked abilities intact across save/load.
- Make upgrade transactions idempotent.
- Ensure interrupted saves cannot silently corrupt progression data.

### Cultural Integrity

- Keep Gurindam text and recitations faithful to Malay literary tradition.
- Represent historical figures respectfully.
- Keep mythological and folkloric material in its intended cultural context.
- Follow all asset and narrative license terms.
