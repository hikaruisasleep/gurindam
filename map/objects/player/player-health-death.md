---
type: object
cluster: player
universe: live
status: verified
verified_date: 2026-12-07
verified_ref: refactor/cindaku-boss
entity: Assets/Scripts/Player/PlayerHealth.cs
description: Player HP, hit i-frames, blink feedback, death slow-mo freeze, and HUD health bar
---

# Player Health & Death (`PlayerHealth`, `PlayerDeathHandler`, `PlayerHealthBar`)

Owns player HP, hit invincibility frames (`iframeDuration`), renderer blink, enemy contact damage (`PlayerHealth`), slow-motion death freeze (`PlayerDeathHandler`), and UI slider binding (`PlayerHealthBar`).

## Why this shape

Routing defeat through `PlayerDeathHandler` keeps `Time.timeScale` slowdown (`Time.unscaledDeltaTime`) and the Game Over UI overlay separate from `PlayerHealth`. `PlayerHealthBar` subscribes to `Player.onHealthChanged` so HUD code does not couple directly to `PlayerHealth`.

## Shape

- `PlayerHealth`: implements `IDamageable`; ignores hits during `iframeTimer > 0`, `isDashInvincibleCheck()`, or `PlayerBlowback.IsInvulnerable`. Routes non-lethal `knockbackForce > 0` through `onBlowbackRequested` (falling back to `rb.AddForce` when unbound) and invokes `onHealthChanged`, `onTakeDamage`, and `onDeath` (which resets blowback and disables controls). Reads `Enemy.contactDamage` on `OnCollisionEnter`/`Stay` and `OnTriggerEnter`/`Stay`.
- `PlayerDeathHandler`: resets `Time.timeScale = 1f` in `Start()`. `OnPlayerDeath()` lerps `Time.timeScale` to `0f` over `slowDownDuration` using `Time.unscaledDeltaTime`, then enables `deathUIOverlay`.
- `PlayerHealthBar`: calls `FindFirstObjectByType<Player>()` in `Start()` and sets `Slider.value = currentHealth / maxHealth`.

Citations: `Assets/Scripts/Player/PlayerHealth.cs:8-128`, `Assets/Scripts/PlayerDeathHandler.cs:4-78`, `Assets/Scripts/PlayerHealthBar.cs:5-52`

## Connected to

- **owns:** none
- **owned-by:** [player-facade.md](player-facade.md) (`PlayerHealth` lives on Player; `PlayerDeathHandler` and `PlayerHealthBar` live on scene/UI)
- **joins:** [damage-contract.md](../combat/damage-contract.md), [enemy.md](../combat/enemy.md) (`DamageFeedbackEffects` subscribes to `Player.onTakeDamage`), [menus.md](../progression-flow/menus.md) (`Time.timeScale` interaction)
- **looks-like-but-is-not:** `Player.TakeDamage` (delegates here)

## If you change this

- **Hits:** [player-facade.md](player-facade.md), [damage-and-stagger.md](../../processes/damage-and-stagger.md), [scene-transition.md](../../processes/scene-transition.md) (`Time.timeScale` reset)
- **Does not hit:** [cindaku-phases.md](../boss-cindaku/cindaku-phases.md), [save-system.md](../progression-flow/save-system.md)

## Surfaces

| Surface | Role |
|---|---|
| `Game UI.prefab` / scene HUD | Hosts `PlayerHealthBar` and `deathUIOverlay` |
| `PlayerRefactorTests.cs` | EditMode tests for `PlayerHealth` damage, i-frames, dash invincibility, and death |

## See

- Source: [PlayerHealth.cs](../../../Assets/Scripts/Player/PlayerHealth.cs)
- Source: [PlayerDeathHandler.cs](../../../Assets/Scripts/PlayerDeathHandler.cs)
- Source: [PlayerHealthBar.cs](../../../Assets/Scripts/PlayerHealthBar.cs)
- Tests: [PlayerRefactorTests.cs](../../../Assets/Editor/Tests/PlayerRefactorTests.cs)
