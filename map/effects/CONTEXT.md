# effects - Change-Impact Index

"If you are changing X, open these cards before editing."

## Codebase Change Routing

| If you are changing | Open these cards first | Usually does NOT hit |
|---|---|---|
| `IDamageable` / `DamageInfo` | [damage-contract](../objects/combat/damage-contract.md), [damage-and-stagger](../processes/damage-and-stagger.md) | `SaveSystem`, `EnemySpawner`, menus |
| `Player` update order or facade API | [player-facade](../objects/player/player-facade.md), [player-health-death](../objects/player/player-health-death.md) | `EnemySpawner`, `SaveSystem` |
| Player movement / dash / suspension | [player-locomotion](../objects/player/player-locomotion.md), [player-facade](../objects/player/player-facade.md) | `CindakuHealth`, `SaveSystem` |
| Player melee / ranged / auto-target | [player-combat](../objects/player/player-combat.md), [hurtbox](../objects/combat/hurtbox.md) | `SaveSystem`, `MainMenuManager` |
| Player HP, i-frames, or death freeze | [player-health-death](../objects/player/player-health-death.md), [scene-transition](../processes/scene-transition.md) | `CindakuPhaseController`, `SaveProfileStorage` |
| `Hurtbox` stats or collision | [hurtbox](../objects/combat/hurtbox.md), [boss-attack-hitbox](../objects/boss-cindaku/boss-attack-hitbox.md), [damage-and-stagger](../processes/damage-and-stagger.md) | `EnemySpawner`, `SaveSystem` |
| `Enemy` AI or `DamageFeedbackEffects` | [enemy](../objects/combat/enemy.md), [player-health-death](../objects/player/player-health-death.md) | `CindakuStateMachine`, `SaveSystem` |
| `EnemySpawner` waves or patterns | [enemy-spawner](../objects/combat/enemy-spawner.md), [scene-navigation](../objects/progression-flow/scene-navigation.md), [enemy-wave-spawning](../processes/enemy-wave-spawning.md) | `CindakuSpawner`, `SaveSystem` |
| Cindaku stagger / parry-break / phases | [cindaku-state-machine](../objects/boss-cindaku/cindaku-state-machine.md), [cindaku-health](../objects/boss-cindaku/cindaku-health.md), [cindaku-phases](../objects/boss-cindaku/cindaku-phases.md) | `EnemySpawner`, `SaveSystem` |
| Cindaku hitboxes / telegraphs / spawner | [boss-attack-hitbox](../objects/boss-cindaku/boss-attack-hitbox.md), [cindaku-spawner](../objects/boss-cindaku/cindaku-spawner.md) | `Enemy`, `MainMenuManager` |
| `SaveManager` / `SaveProfileData` / `Storage` | [save-system](../objects/progression-flow/save-system.md), [save-load-profile](../processes/save-load-profile.md) | `Player`, `Enemy`, `Cindaku` |
| `SceneDoor` / `SceneTeleporter` / Menus / Scenes | [scene-navigation](../objects/progression-flow/scene-navigation.md), [menus](../objects/progression-flow/menus.md), [scenes-and-build](../objects/progression-flow/scenes-and-build.md), [scene-transition](../processes/scene-transition.md) | `Hurtbox`, `CindakuHealth` |

## Outside-Code Consumers (Invisible to C# Grep)

- **Unity Scenes & Prefabs (`Assets/Scenes/**`, `Assets/Prefabs/**`):** Serialize `MonoBehaviour` script GUIDs, `[SerializeField]` field names, `UnityEvent` method names (e.g. `doButtonPlay`, `Unlock`, `OnPlayerDeath`), and scene name strings (`targetSceneName`). Renaming any serialized field without `[FormerlySerializedAs]` or renaming Inspector-bound public methods silently breaks scene/prefab wiring.
- **Unity Build Settings (`ProjectSettings/EditorBuildSettings.asset`):** Controls which scenes `SceneManager.LoadScene` can load in player builds.
