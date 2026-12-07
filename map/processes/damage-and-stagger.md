---
type: process
status: verified
verified_date: 2026-12-07
verified_ref: refactor/cindaku-boss
consumes: [../objects/combat/hurtbox.md, ../objects/boss-cindaku/boss-attack-hitbox.md]
produces: [../objects/boss-cindaku/cindaku-state-machine.md, ../objects/player/player-health-death.md]
description: End-to-end hit resolution, Cindaku parry-break stagger, notch clamping, and player death
---

# Damage and Stagger

Routes melee/ranged `Hurtbox` hits, `BossAttackHitbox` polarity checks, and enemy contact damage through `IDamageable` to either Cindaku's parry-stagger-notch loop or the player's i-frame/death sequence.

## Input → Movement → Output

An overlapping trigger or collision (`Hurtbox`, `BossAttackHitbox`, or `Enemy` contact) constructs a `DamageInfo` payload (with `isRanged` set for ranged `Hurtbox` projectiles) or triggers a parry check. `BossAttackHitbox` routes parryable overlaps to `CindakuBoss.HandleParryTriggered()`, while `CindakuHealth` and `PlayerHealth` gate damage by stagger state, phase notches, or i-frames. The step ends in updated HP/UI events, a `PhaseTransition`, `Ancestral Repulse` wake-up, or `PlayerDeathHandler.OnPlayerDeath()`.

## Why this shape

Separating `IDamageable` from `BossAttackHitbox.TryParry()` lets player `Hurtbox` prefabs both deal damage and parry-break Cindaku without special-casing boss logic inside `PlayerMeleeCombat` or `Hurtbox`.

## Steps

1. Player spawns `Hurtbox` (`Assets/Scripts/Player/PlayerMeleeCombat.cs:89` or `Assets/Scripts/Player/PlayerRangedCombat.cs:218`).
2. On trigger overlap:
   - Against `Enemy` or staggered `CindakuHealth`, `Hurtbox.OnTriggerEnter` sends `DamageInfo` once per target (`Assets/Scripts/Hurtbox.cs:47-73`).
   - Against a parryable `BossAttackHitbox`, `BossAttackHitbox.OnTriggerEnter` detects `Hurtbox` and calls `TryParry()` → `onParriedCallback` (`Assets/Scripts/Boss/Cindaku/BossAttackHitbox.cs:108-112`).
3. `CindakuBoss.HandleParryTriggered()` cancels active attacks/telegraphs and calls `CindakuStateMachine.TriggerParryStagger()`, running 4s stationary + retreat, firing `OnWakeUpWarning` at `T - 1.2s`, and raising `OnWakeUpRepulseReady` at `T = 0` (`Assets/Scripts/Boss/Cindaku/CindakuStateMachine.cs:71-141`, `Assets/Scripts/Boss/Cindaku/CindakuBoss.cs:358-375`).
4. `CindakuHealth.TakeDamage` blocks non-parry damage when `!IsStaggered` (firing `OnBlockedHit`) and clamps/locks staggered damage at the next phase notch (`65%`, `25%`, `5%`), firing `OnNotchReached` (`Assets/Scripts/Boss/Cindaku/CindakuHealth.cs:67-121`). At the `5%` notch, `CindakuBoss` triggers `ApplyFinalStandoffEntryKnockback()` → `Player.TriggerBlowback(...)` to clear the player before Final Standoff begins. For `Phantom Pack`, `CindakuPhantom` filters hits by `DamageInfo.isRanged`.
5. Against the player, `PlayerHealth.TakeDamage` ignores hits during `iframeTimer > 0`, `isDashInvincibleCheck()`, or `PlayerBlowback.IsInvulnerable`; routes non-lethal `finalDamage > 0 || knockbackForce > 0` to `PlayerBlowback.EvaluateDamageHit` (major hits `>= 20` or accumulated minor hits within `4.5s` trigger 3-stage `Launch → Grounded → Getup` with `0.15s` Dash Ukemi tech, while single minor hits apply horizontal `MinorKnockback`); and fires `onDeath` → `PlayerDeathHandler.OnPlayerDeath()` (`Assets/Scripts/Player/PlayerHealth.cs`, `Assets/Scripts/Player/PlayerBlowback.cs`, `Assets/Scripts/PlayerDeathHandler.cs`).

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
