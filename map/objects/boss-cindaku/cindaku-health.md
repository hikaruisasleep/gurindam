---
type: object
cluster: boss-cindaku
universe: live
status: verified
verified_date: 2026-12-07
verified_ref: feat/enemy-ai-spawner-boss
entity: Assets/Scripts/Boss/Cindaku/CindakuHealth.cs
description: Cindaku HP controller with stagger-only damage, phase-notch clamping, multi-bar restore, and BossHealthBar
---

# Cindaku Health (`CindakuHealth`, `BossHealthBar`)

Implements `IDamageable` for Cindaku with descending phase notches (`65%`, `25%`, `5%`) that clamp and lock beatdown damage during `Staggered`, deterministic multi-bar health restore (`StartHealthRestore` / `TickHealthRestore`), and `BossHealthBar` UI auto-binding.

## Why this shape

`CindakuHealth` stays decoupled from `CindakuStateMachine`, `Rigidbody`, and coroutines through injected callbacks (`Initialize`) and events (`OnBlockedHit`, `OnDamageApplied`, `OnNotchReached`, `OnDeath`, `OnAnyBossHealthActivated`). This keeps damage gating pure and ensures `BossHealthBar` binds cleanly to late-spawned bosses.

## Shape

- `CindakuHealth`: sorts `phaseNotches` descending (`0.65f, 0.25f, 0.05f`). Non-parry hits when `!IsStaggered` deal 0 HP damage and fire `OnBlockedHit`. Staggered hits clamp at `maxHealth * phaseNotches[nextNotchIndex]`, set `IsNotchLocked = true`, and fire `OnNotchReached`.
- `StartHealthRestore(duration)` and `TickHealthRestore(dt)` lerp HP back to `maxHealth` during `PhaseTransition` (Phase 2 and Phase 3); `SkipToNotch` supports dev debug hotkeys.
- `BossHealthBar`: `[RequireComponent(typeof(Slider))]` that subscribes to `CindakuHealth.OnHealthChanged` and `CindakuHealth.OnAnyBossHealthActivated`.

Citations: `Assets/Scripts/Boss/Cindaku/CindakuHealth.cs:11-208`, `Assets/Scripts/Boss/Cindaku/BossHealthBar.cs:10-79`

## Connected to

- **owns:** none
- **owned-by:** Cindaku boss GameObject (`BossHealthBar` on boss HUD)
- **joins:** [damage-contract.md](../combat/damage-contract.md), [cindaku-state-machine.md](cindaku-state-machine.md), [cindaku-phases.md](cindaku-phases.md)
- **looks-like-but-is-not:** `Enemy` (calls `Destroy` on 0 HP with no stagger or notch gating)

## If you change this

- **Hits:** [cindaku-state-machine.md](cindaku-state-machine.md), [cindaku-phases.md](cindaku-phases.md), [damage-and-stagger.md](../../processes/damage-and-stagger.md)
- **Does not hit:** [player-health-death.md](../player/player-health-death.md), [enemy-spawner.md](../combat/enemy-spawner.md)

## Surfaces

| Surface | Role |
|---|---|
| `CindakuBoss`, `BossHealthBar` | Subscribe to `OnNotchReached`, `OnDeath`, `OnHealthChanged`, `OnBlockedHit`, `OnDamageApplied`, `OnAnyBossHealthActivated` |

## See

- Source: [CindakuHealth.cs](../../../Assets/Scripts/Boss/Cindaku/CindakuHealth.cs)
- Source: [BossHealthBar.cs](../../../Assets/Scripts/Boss/Cindaku/BossHealthBar.cs)
