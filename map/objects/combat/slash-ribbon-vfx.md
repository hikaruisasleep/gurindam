---
type: object
cluster: combat
universe: live
status: verified
verified_date: 2026-12-08
verified_ref: 58c1ec4
entity: Assets/Scripts/VFX/SlashVFXPool.cs
description: Pooled 3D calligraphic ribbon slash VFX pipeline (pool, controller, URP shader, Blender meshes)
---

# Slash Ribbon VFX (`SlashVFXPool`, `SlashRibbonController`)

Pre-warmed, zero-allocation world-space 3D ribbon slash VFX pipeline for the Scholar's Arbiter's Brush melee combos.

## Why this shape

Separating `SlashVFXPool` (fixed-array pre-warmed slots per `SlashType`) from `SlashRibbonController` (`MaterialPropertyBlock` `_Progress` / `_HdrMultiplier` driver) lets overlapping rapid combo swings animate independently with zero runtime `Instantiate`/`Destroy` or heap allocations while keeping SRP Batcher compatibility.

## Shape

- `SlashVFXPool`: pre-warms `PoolEntry[]` (`Horizontal`, `Diagonal`, `Finisher`) into fixed `poolsByType` arrays at `Awake()`, spawns detached or anchored instances via `SpawnSlash(...)` with round-robin fallback, stops all on `StopAllActive()`, and cleans up detached world instances in `OnDestroy()`.
- `SlashRibbonController`: caches `MeshRenderer` and `MaterialPropertyBlock` in `Awake()`, drives `_Progress` and `_HdrMultiplier` against `progressCurve` scaled by `playbackSpeed` (`BoonStatModifiers.GetAttackSpeedMultiplier()`), triggers optional `InkSparks` `ParticleSystem`, and reparents back to `homeParent` on `StopImmediate()`.
- `SlashRibbon.shader` (`Gurindam/VFX/SlashRibbon`): URP `UniversalForward` transparent unlit pass (`CBUFFER_START(UnityPerMaterial)`) driving head wipe-in, noise-eroded tail dissipation, hard-edge alpha cutoff, and HDR gold rim bloom (`_RimColor`) from `T_SlashRibbon_Mask.png`.

Citations: `Assets/Scripts/VFX/SlashVFXPool.cs:1-225`, `Assets/Scripts/VFX/SlashRibbonController.cs:1-186`, `Assets/Shaders/VFX/SlashRibbon.shader:1-116`

## Connected to

- **owned-by:** [player-combat.md](../player/player-combat.md) (`PlayerMeleeCombat` spawns combo slashes via `SlashVFXPool`)
- **joins:** [player-facade.md](../player/player-facade.md) (`Player.HandleDeath` calls `meleeCombat?.StopActiveSlashVfx()`)
- **looks-like-but-is-not:** [hurtbox.md](hurtbox.md) (`Hurtbox` delivers melee damage/collision; `SlashRibbonController` is visual-only)

## If you change this

- **Hits:** [player-combat.md](../player/player-combat.md), [player-facade.md](../player/player-facade.md)
- **Does not hit:** [damage-contract.md](damage-contract.md), [enemy.md](enemy.md), [save-system.md](../progression-flow/save-system.md)

## Surfaces

| Surface | Role |
|---|---|
| `Player.prefab` (`SlashVFXPool` child) | Pre-warms 4 instances each of `VFX_SlashRibbon_Horizontal`, `Diagonal`, `Finisher` |
| `M_SlashRibbon_Base.mat` | Calligraphic ink `_CoreColor` + HDR gold `_RimColor` using `T_SlashRibbon_Mask.png` |
| `Assets/Art/VFX/Meshes/SlashRibbon_*.fbx` | Camera-pitched Blender ribbon strips with straightened `[0, 1]` UVs |
| `SlashRibbonVfxEditorTools.cs` | `Gurindam/VFX/*` menu validation, importer enforcement, and scene preview |

## See

- Source: [SlashVFXPool.cs](../../../Assets/Scripts/VFX/SlashVFXPool.cs)
- Source: [SlashRibbonController.cs](../../../Assets/Scripts/VFX/SlashRibbonController.cs)
- Shader: [SlashRibbon.shader](../../../Assets/Shaders/VFX/SlashRibbon.shader)
- Tests: [SlashRibbonVfxTests.cs](../../../Assets/Editor/Tests/SlashRibbonVfxTests.cs)
