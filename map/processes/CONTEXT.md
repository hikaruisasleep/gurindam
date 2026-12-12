# processes - Verified Runtime Movements

Open [_index.md](_index.md) to select a process card:

- [damage-and-stagger.md](damage-and-stagger.md) — `Hurtbox` / `BossAttackHitbox` → `IDamageable` / parry-break → Cindaku stagger & notch clamp / player death
- [enemy-wave-spawning.md](enemy-wave-spawning.md) — Room entry → Inspector-configured `EnemySpawner` waves → `onAllWavesCompleted`
- [save-load-profile.md](save-load-profile.md) — Profile create/load/save → `SaveManager` → atomic `SaveProfileStorage` JSON
- [scene-transition.md](scene-transition.md) — Menus / `SceneDoor` / `SceneTeleporter` / `PauseMenuManager` → `SceneManager.LoadScene` & `Time.timeScale`
