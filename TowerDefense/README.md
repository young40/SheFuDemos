# TowerDefense (Godot / Shefu)

Godot C# port of [TowerDefense-GameFramework-Demo](https://github.com/DrFlower/TowerDefense-GameFramework-Demo),
built on the [Shefu](./Shefu) framework (Godot port of Unity GameFramework).

**Goals, scope, and acceptance criteria:** see [`docs/REQUIREMENTS.md`](docs/REQUIREMENTS.md).

## Structure

```
TowerDefense/
├── project.godot
├── docs/                  # REQUIREMENTS.md — goals & scope
├── Shefu/                 # L1 Core + L2 Runtime (git submodule, `runtime` branch)
├── GameMain/              # L3 game code (port of Unity Assets/GameMain)
│   ├── Scripts/
│   ├── Scenes/
│   ├── UI/
│   ├── Entities/
│   ├── Item/
│   ├── Configs/
│   ├── DataTables/
│   ├── Music/ Sounds/
│   └── Textures/
└── GameFrameworkVersion.dat
```

## Run

1. Open `project.godot` in **Godot 4.8-rc1 Mono** (same engine as the other demos;
   see `docs/REQUIREMENTS.md` D-A9).
2. Build C# (Godot editor Build, or `godot --headless --build`).
3. Play (F5).

## Port credits

本次移植由 **MiMo Desktop** 与 **Loomy** 协作完成。Loomy 完成的工作更多，因为分配给它的额度更多。

## Port notes

- Source demo: Unity 2019.4 + GameFramework + Unity Tower Defense Template.
- Shefu is the Godot L1/L2 framework; this repo is L3 game content.
- Art/audio from the Unity demo is not bundled; placeholder geometry is used until assets are converted.
- Hot-update: Shefu Updatable mode (Plan A) is wired end-to-end. Text resources (DataTables/Configs/Localization) hot-update per-resource into a `user://` override; enable with `-- --hot-update` (editor/F5 runs stay on Package mode with no network). Binary art/audio ships through the PCK shard channel instead. Tooling: `tools/build_update_server.py` (version lists + gzip packages + local HTTP serve + selftest), verified by `tools/hot_update_e2e.sh`.
