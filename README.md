# Bridge Builder Remake

A Unity bridge-building prototype where players place nodes, connect them with road or steel segments, and switch into a physics simulation to test whether the bridge holds together.

## Getting Started
1. Clone the repository somewhere on your disk
2. Open Unity Hub
3. Go to Projects (Left side of screen)
4. Press Add -> Add project from disk
5. Locate the cloned repository and open the root folder
6. Open SEC-Bridge-Building-Game from the projects list (Unity will generate the necessary files)
7. In Unity's file explorer, navigate to Assets/Scenes
8. Open SampleScene.Unity
9. You're ready to go

## Project Status

This project is currently a work in progress. The core building and simulation loop exists, while several gameplay and polish features are still planned.

Implemented:

- Grid-based point placement
- Road and steel bridge segment placement
- Bar length validation
- Preview bar while building
- Anchor points for fixed supports
- Runtime physics simulation using `Rigidbody2D` and `DistanceJoint2D`
- Temporary simulation copy so the editable bridge can be restored afterward
- Optional load-test force applied to nearby road pieces

Planned or unfinished:

- Delete mode
- Bridge pieces breaking reliably under load
- Vehicle crossing test
- Stress visual feedback
- UI buttons instead of only keybinds
- Menus, levels, environment art, and polish

See [TODO.md](TODO.md) for the current task list.

## Unity Version

This project was created with:

```text
Unity 6000.3.10f1
```

## Controls

| Input | Action |
|---|---|
| `1` | Select road build mode |
| `2` | Select steel build mode |
| `3` | Select delete mode, currently unfinished |
| Left Click | Select/create points and connect bars |
| Right Click | Cancel the current point selection |
| Space | Start or stop bridge simulation |

## How Building Works

1. The player clicks on the build panel.
2. The mouse position is snapped to the grid.
3. A `Point` is created if one does not already exist at that grid position.
4. Clicking one point selects it as the start of a bar.
5. Clicking another point attempts to create a road or steel `Bar` between them.
6. The bar is only created if it does not duplicate an existing connection and is within the prefab's maximum length.
7. While a point is selected, a preview bar shows where the next connection would go.

## How Simulation Works

When simulation starts, the editable bridge is not simulated directly. Instead:

1. `BridgeSimulator` collects all valid `Point` and `Bar` objects from `BridgeBuilder`.
2. The editable bridge renderers and colliders are hidden.
3. Each `Point` is copied into a runtime `SimulationNode`.
4. Each `Bar` is copied into a runtime `SimulationLink`.
5. `SimulationNode` objects receive `Rigidbody2D` and `CircleCollider2D` components.
6. Anchor points become static rigidbodies, while normal points become dynamic rigidbodies.
7. `SimulationLink` creates `DistanceJoint2D` constraints between nodes.
8. When simulation stops, all runtime objects are destroyed and the editable bridge is restored.

## Script Overview

| Script | Purpose |
|---|---|
| `Bar.cs` | Represents a buildable road or steel segment between two points. Handles visual stretching and preview material feedback. |
| `BridgeBuilder.cs` | Handles build-mode input, grid snapping, point creation, bar creation, preview bars, and simulation toggling. |
| `BridgeSimulator.cs` | Builds and destroys the temporary runtime physics version of the bridge. Also hides/restores the editable bridge. |
| `GridOverlay.cs` | Keeps the grid plane aligned with and scaled to the orthographic camera view. |
| `Point.cs` | Represents a bridge node. Stores anchor state and registered connected bars. |
| `SimulationLink.cs` | Runtime physics version of a bar. Creates a `DistanceJoint2D` and keeps visuals aligned between moving nodes. |
| `SimulationNode.cs` | Runtime physics version of a point. Configures rigidbody and collider behavior for simulation. |

## Repository Docs

- [Pseudo.md](Pseudo.md) contains pseudocode for all scripts in `Assets/Scripts`.
- [TODO.md](TODO.md) tracks known bugs, planned features, visuals, and polish tasks.
- `BridgeGameUML.drawio` and `BridgeGameUML.pdf` contain the project UML diagram.

## Project Structure

```text
Assets/
  Scripts/
    Bar.cs
    BridgeBuilder.cs
    BridgeSimulator.cs
    GridOverlay.cs
    Point.cs
    SimulationLink.cs
    SimulationNode.cs
Packages/
ProjectSettings/
Pseudo.md
TODO.md
BridgeGameUML.drawio
```

## Development Notes

- The build system uses 3D raycasts for selecting points and the build panel.
- The simulation uses Unity 2D physics.
- Build-mode bridge objects are hidden during simulation to avoid overlapping visuals and colliders.
- `DeletePointOrConnection` currently exists as a placeholder in `BridgeBuilder.cs`.
- `BridgeSimulator` supports fallback runtime objects if simulation prefabs are not assigned.

## Known Issues

Current known issues are tracked in [TODO.md](TODO.md). The main ones are:

- Selecting a node in build mode can make the preview appear in the center of the screen.
- Bridge pieces do not currently break under load as expected.
