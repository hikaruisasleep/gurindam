---
type: process
status: verified
verified_date: 2026-12-06
verified_ref: 7e42ff5
consumes: [../objects/combat/hurtbox.md, ../objects/boss-cindaku/boss-attack-hitbox.md]
produces: [../objects/boss-cindaku/cindaku-state-machine.md, ../objects/player/player-health-death.md]
description: End-to-end hit resolution, Cindaku parry-break stagger, notch clamping, and player death
---

# Damage and Stagger

Routes melee/ranged `Hurtbox` hits, `BossAttackHitbox` polarity checks, and enemy contact damage through `IDamageable` to either Cindaku's parry-stagger-notch loop or the player's i-frame/death sequence.

## Input → Movement → Output

An overlapping trigger or collision (`Hurtbox`, `BossAttackHitbox`, or `Enemy` contact) constructs a `DamageInfo` payload or triggers a parry check. `BossAttackHitbox` routes parryable overlaps to `CindakuStateMachine.TriggerParryStagger()`, while `CindakuHealth` and `PlayerHealth` gate damage by stagger state, phase notches, or i-frames. The step ends in updated HP/UI events, a phase transition, `Ancestral Repulse` wake-up, or `PlayerDeathHandler.OnPlayerDeath()`.

## Why this shape

Separating `IDamageable` from `BossAttackHitbox.TryParry()` lets player `Hurtbox` prefabs both deal damage and parry-break Cindaku without special-casing boss logic inside `PlayerMeleeCombat` or `Hurtbox`.

## Steps

1. Player spawns `Hurtbox` (`Assets/Scripts/Player/PlayerMeleeCombat.cs:89` or `Assets/Scripts/Player/PlayerRangedCombat.cs:218`).
2. On trigger overlap:
   - Against `Enemy` or staggered `CindakuHealth`, `Hurtbox.OnTriggerEnter` sends `DamageInfo` once per target (`Assets/Scripts/Hurtbox.cs:47-73`).
   - Against a parryable `BossAttackHitbox`, `BossAttackHitbox.OnTriggerEnter` detects `Hurtbox` and calls `TryParry()` → `onParriedCallback` (`Assets/Scripts/Boss/Cindaku/BossAttackHitbox.cs:108-112`).
3. `CindakuStateMachine.TriggerParryStagger()` enters `Staggered`, runs 4s stationary + retreat, fires `OnWakeUpWarning` at `T - 1.2s`, and spawns unparryable `Ancestral Repulse` at `T = 0` (`Assets/Scripts/Boss/Cindaku/CindakuStateMachine.cs:124-150`).
4. `CindakuHealth.TakeDamage` blocks non-parry damage when `!IsStaggered` and clamps staggered damage at the next phase notch (`65%`, `25%`, `5%`), firing `OnNotchReached` (`Assets/Scripts/Boss/Cindaku/CindakuHealth.cs:48-99`).
5. Against the player, `PlayerHealth.TakeDamage` ignores hits during `iframeTimer > 0` or `isDashInvincibleCheck()`, applies knockback, and fires `onDeath` → `PlayerDeathHandler.OnPlayerDeath()` (`Assets/Scripts/Player/PlayerHealth.cs:83-115`, `Assets/Scripts/PlayerDeathHandler.cs:31-77`).

## If you change this

- **Hits:** `Hurtbox`, `BossAttackHitbox`, `CindakuHealth`, `CindakuStateMachine`, `PlayerHealth`
- **Does not hit:** `EnemySpawner`, `SaveManager`, `MainMenuManager`

## Surfaces

| Surface | Role |
|---|---|
| `PlayerHealthBar`, `BossHealthBar`, `DamageFeedbackEffects` | React to `onHealthChanged`, `OnHealthChanged`, `onTakeDamage` |

## See

- Objects: [damage-contract.md](../objects/combat/damage-contract.md), [hurtbox.md](../objects/combat/hurtbox.md), [boss-attack-hitbox.md](../objects/boss-cindaku/boss-attack-hitbox.md), [cindaku-state-machine.md](../objects/boss-cindaku/cindaku-state-machine.md), [cindaku-health.md](../objects/boss-cindaku/cindaku-health.md), [player-health-death.md](../objects/player/player-health-death.md)
- Source: [Hurtbox.cs](../../Assets/Scripts/Hurtbox.cs)
