# Domain Rules, Cultural Integrity & Asset Policy

## Project Context

**The Origin of Gurindam** is a Unity 6.2 (`6000.2.10f1`) Universal Render Pipeline (URP) 3D action-roguelite hack-and-slash game.

- **Combat:** The Scholar uses the Arbiter's Brush for melee staff combos and Inscribed Gurindam for chanted text projectiles.
- **Progression:** Defeat dissolves the protagonist into liquid ink, returning them to the Sanctuary of the Pen. Heritage Points fund permanent upgrades.
- **Narrative:** Recover fragments of the Gurindam Dua Belas while exploring a fantasy realm shrouded in the dark fog of forgetfulness.
- **Cultural grounding:** Malay cultural heritage, classical literature, and Nusantara mythology are fundamental to the game's identity. Featured figures and creatures include Raja Ali Haji, Putri Tujuh, Cindaku, Gajah Mina, Sang Kelembai, Toyol, Durjana, and Londo.

## Licensing & Asset Tracking

- Gameplay code, systems, and tooling: GNU GPLv3 ([LICENSE](../LICENSE)).
- Narrative lore, 3D models, textures, audio, and character designs: CC BY-NC-SA 4.0 ([LICENSE-ASSETS](../LICENSE-ASSETS)).
- **Git LFS:** `*.fbx`, `*.blend`, `*.psd`, and `*.png` are tracked through Git LFS. Follow `.gitattributes`.
- **Vendor content:** `Assets/ThirdParty/PolytopeStudio` and `Assets/ThirdParty/HovlStudio` are intentionally tracked. Never delete these as part of routine cleanup.

## Domain-Specific Requirements

Every gameplay, enemy, or progression change must consider the following.

### Death and Respawn

- Combat states must reset correctly.
- Active projectile coroutines and tweens must be cancelled.
- Defeat must route through `PlayerDeathHandler.cs`.
- Respawn must not produce missing-reference exceptions.

### Pause and Scene Transitions

- Tweens, audio, and physics effects must respect `Time.timeScale` or implement explicit pause/resume behavior.
- Scene transitions must clean up transient gameplay state.

### Hitbox and Hurtbox Timing

- Dodge and hit invulnerability frames must prevent repeated damage from overlapping colliders.
- Collision handling must respect the intended combat timing.

### Heritage Progression

- Heritage Points and unlocked abilities must survive save/load.
- Upgrade transactions must be idempotent.
- Interrupted saves must not silently corrupt progression.

### Cultural Integrity

- Gurindam text and recitations must remain faithful to Malay literary tradition.
- Historical figures must be represented respectfully.
- Mythological and folkloric material must retain its intended cultural context.
- Asset and narrative licensing must be respected.
