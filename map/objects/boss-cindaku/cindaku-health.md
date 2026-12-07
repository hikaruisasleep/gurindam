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

Implements `IDamageable` for Cindaku with configurable descending phase notches (`65%`, `25%`, `5%`) that clamp and notch-lock beatdown damage during `Staggered` state, deterministic multi-bar health restoration (`StartHealthRestore` / `TickHealthRestore`), and `BossHealthBar` UI auto-binding.

## Why this shape

Decoupling `CindakuHealth` from `CindakuStateMachine`, `Rigidbody`, and coroutines via injected callbacks (`Initialize`) and events (`OnBlockedHit`, `OnDamageApplied`, `OnNotchReached`, `OnDeath`, `OnAnyBossHealthActivated`) keeps damage gating pure and ensures `BossHealthBar` binds reliably to late-spawned bosses.

## Shape

- `CindakuHealth`: sorts `phaseNotches` descending (`0.65f, 0.25f, 0.05f`); non-parry hits when `!IsStaggered` deal 0 HP damage and fire `OnBlockedHit`; staggered hits clamp at `maxHealth * phaseNotches[nextNotchIndex]`, set `IsNotchLocked = true`, and fire `OnNotchReached`.
- `StartHealthRestore(duration)` / `TickHealthRestore(dt)` deterministically lerp HP back to `maxHealth` during `PhaseTransition` (Phase 2 & Phase 3); `SkipToNotch` supports dev debug hotkeys.
- `BossHealthBar`: `[RequireComponent(typeof(Slider))]` subscribing to `CindakuHealth.OnHealthChanged` and `CindakuHealth.OnAnyBossHealthActivated`.

Citations: `Assets/Scripts/Boss/Cindaku/CindakuHealth.cs:11-208`, `Assets/Scripts/Boss/Cindaku/BossHealthBar.cs:10-79`

## Connected to

- **owns:** none
- **owned-by:** Cindaku boss GameObject (`BossHealthBar` on boss HUD)
- **joins:** [damage-contract.md](../combat/damage-contract.md), [cindaku-state-machine.md](cindaku-state-machine.md), [cindaku-phases.md](cindaku-phases.md)
- **looks-like-but-is-not:** `Enemy` (uses `Destroy` on 0 HP with no stagger/notch gating)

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
