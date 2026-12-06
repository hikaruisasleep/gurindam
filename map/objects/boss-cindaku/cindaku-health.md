---
type: object
cluster: boss-cindaku
universe: live
status: verified
verified_date: 2026-12-06
verified_ref: 7e42ff5
entity: Assets/Scripts/Boss/Cindaku/CindakuHealth.cs
description: Cindaku HP controller with stagger-only damage, phase-notch clamping, and BossHealthBar
---

# Cindaku Health (`CindakuHealth`, `BossHealthBar`)

Implements `IDamageable` for Cindaku with configurable descending phase notches (`65%`, `25%`, `5%`) that clamp beatdown damage during `Staggered` state, paired with `BossHealthBar` UI.

## Why this shape

Rejecting direct HP loss outside `Staggered` (unless `IsParryableWindowActive` triggers a parry-break) enforces the parry-and-punish loop, while notch clamping guarantees phase transitions cannot be skipped in one burst.

## Shape

- `CindakuHealth`: sorts `phaseNotches` descending (`0.65f, 0.25f, 0.05f`); non-parry hits when `!IsStaggered` deal 0 HP damage and apply `nonParryKnockbackMultiplier` (0.35); staggered hits clamp at `maxHealth * phaseNotches[nextNotchIndex]` and fire `OnNotchReached`.
- `RestoreFullHealth(duration)` lerps HP back to `maxHealth` between phases; `SkipToNotch` supports dev debug hotkeys.
- `BossHealthBar`: `[RequireComponent(typeof(Slider))]` subscribing to `CindakuHealth.OnHealthChanged`.

Citations: `Assets/Scripts/Boss/Cindaku/CindakuHealth.cs:10-150`, `Assets/Scripts/Boss/Cindaku/BossHealthBar.cs:10-51`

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
| `CindakuStateMachine`, `CindakuPhaseController`, `BossHealthBar` | Subscribe to `OnNotchReached`, `OnDeath`, `OnHealthChanged` |

## See

- Source: [CindakuHealth.cs](../../../Assets/Scripts/Boss/Cindaku/CindakuHealth.cs)
- Source: [BossHealthBar.cs](../../../Assets/Scripts/Boss/Cindaku/BossHealthBar.cs)
