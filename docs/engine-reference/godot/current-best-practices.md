# Godot — Current Best Practices

Last verified: 2026-05-30 (C# section added) | Engine: Godot 4.6

Practices that are **new or changed** since the model's training data (~4.3).
This supplements (not replaces) the agent's built-in knowledge.

## C# (.NET 8+) — Godot 4.6 Idioms

This project uses **C# as its primary language**. These practices are specific to Godot 4's C# binding as of 4.4–4.6.

### Partial classes required for Godot tool integration
All node scripts that use `[Export]` attributes or `[Signal]` delegates **must** be declared `partial`:
```csharp
public partial class CombatSystem : Node
{
    [Export] public int BaseArmor { get; set; }
    [Signal] public delegate void HpChangedEventHandler(int newHp);
}
```

### Signal delegates — naming convention
Signal delegates use `EventHandler` suffix to match Godot's generator output:
```csharp
[Signal] public delegate void TurnStartedEventHandler(int tankId);
[Signal] public delegate void CritRolledEventHandler(int result, TankState state);
```

### StringName for animation and animation-player references (4.6 change)
`AnimationPlayer.CurrentAnimation`, `AssignedAnimation`, `Autoplay` and `GetQueue()` now return/accept `StringName`, not `string`. Use `StringName` caches to avoid allocations:
```csharp
private static readonly StringName IdleAnim = new("Idle");
private static readonly StringName AttackAnim = new("Attack");
animPlayer.CurrentAnimation = IdleAnim;  // NOT "Idle"
```

### Export attributes on properties, not fields
Godot 4.6 C# best practice is to use auto-properties with `[Export]`:
```csharp
[Export] public int MaxHp { get; set; } = 5;        // correct
[Export] public int MaxHp;                            // works, but properties preferred
```

### Avoid `GetNode<T>()` in hot paths — use `@onready` equivalent
Cache node references in `_Ready()` or use `[ExportNode]` / typed node references:
```csharp
private HexGrid _grid;
public override void _Ready() => _grid = GetNode<HexGrid>("HexGrid");
```

### `Resource.Duplicate()` vs `DuplicateDeep()` (4.5 change)
`Duplicate()` with `true` no longer copies external resources. For full deep copies (e.g., cloning a tank stat block), use `DuplicateDeep()`:
```csharp
// Pre-4.5 mental model (wrong in 4.5+):
var copy = (TankStats)original.Duplicate(true);
// Correct for nested resource trees:
var copy = (TankStats)original.DuplicateDeep();
```

### FileAccess.Store*() check return value (4.4 change)
All 14 `Store*` methods now return `bool` (write success). Wrap in error checks for save-file code:
```csharp
if (!file.StoreString(serializedData))
    GD.PushError("Failed to write save file");
```

### .NET version requirements
- **Godot 4.4+**: .NET 8 minimum. Ensure `<TargetFramework>net8.0</TargetFramework>` in `.csproj`.
- **Android targets**: .NET 9 required for 16KB page support (Google Play mandate for Android 15+).

---

## GDScript (4.5+)

- **Variadic arguments**: Functions can accept arbitrary parameter counts
  ```gdscript
  func log_values(prefix: String, values: Variant...) -> void:
      for v in values:
          print(prefix, ": ", v)
  ```

- **Abstract classes and methods**: Use `@abstract` to enforce inheritance
  ```gdscript
  @abstract
  class_name BaseEnemy extends CharacterBody3D

  @abstract
  func get_attack_pattern() -> Array[Attack]:
      pass  # Subclasses MUST override
  ```

- **Script backtracing**: Detailed call stacks available even in Release builds

## Physics (4.6)

- **Jolt Physics is the default 3D engine** for new projects
  - Better determinism and stability than GodotPhysics3D
  - Some HingeJoint3D properties (`damp`) only work with GodotPhysics
  - Switch: Project Settings → Physics → 3D → Physics Engine
  - 2D physics unchanged (still Godot Physics 2D)

## Rendering (4.6)

- **D3D12 is the default backend on Windows** (was Vulkan) — for better driver compatibility
- **Glow now processes before tonemapping** with screen blending mode — existing glow setups may look different
- **SSR overhauled** — significant improvement in realism, stability, and performance
- **AgX tonemapper** — new white point and contrast controls

## Rendering (4.5)

- **Shader Baker**: Pre-compile shaders to eliminate startup hitching
- **SMAA 1x**: New AA option — sharper than FXAA, cheaper than TAA
- **Stencil buffer**: Available for advanced masking/portal effects
- **Bent normal maps**: Directional occlusion in normal map textures
- **Specular occlusion**: Ambient occlusion now affects reflections

## Accessibility (4.5+)

- **Screen reader support**: Control nodes integrate with accessibility tools via AccessKit
- **Live translation preview**: Test GUI layouts in different languages directly in-editor
- **FoldableContainer**: New accordion-style UI node for collapsible sections
- **Recursive Control disable**: Disable mouse/focus interactions for entire node hierarchies with a single property

## Animation (4.5+)

- **BoneConstraint3D**: Bind bones to other bones with modifiers
  - AimModifier3D, CopyTransformModifier3D, ConvertTransformModifier3D

## Animation (4.6)

- **IK system fully restored**: Complete inverse kinematics reintroduced for 3D
  - Available modifiers: CCDIK, FABRIK, Jacobian IK, Spline IK, TwoBoneIK
  - Applied via `SkeletonModifier3D` nodes

## Resources (4.5+)

- **`duplicate_deep()`**: Explicit deep duplication for nested resource trees
  - Old `duplicate()` behavior retained for backward compatibility
  - Use `duplicate_deep()` when you need per-instance copies of nested resources

## Navigation (4.5+)

- **Dedicated 2D navigation server**: No longer proxied through 3D NavigationServer
  - Reduces export binary size for 2D-only games

## UI (4.6)

- **Dual-focus system**: Mouse/touch focus is now separate from keyboard/gamepad focus
  - Visual feedback differs depending on input method
  - Consider this when designing custom focus behavior

## Editor Workflow (4.6)

- Flexible dock drag-and-drop with blue outline preview (including bottom panel)
- Most panels support floating windows (except Debugger)
- New keyboard shortcuts: Alt+O (Output), Alt+S (Shader)
- Export variable auto-generation: drag resource from FileSystem into script editor
- Live preview in Quick Open dialog when "Live Preview" enabled
- New "Select Mode" (v key) prevents accidental transforms; old mode renamed "Transform Mode" (q key)

## Tooling

- **ripgrep has no `gdscript` type**: `*.gd` is registered under `gap` (GAP programming language).
  `rg --type gdscript` is a hard error — the search never executes.
  Always use `rg --glob "*.gd"` (shell) or `glob: "*.gd"` (Grep tool) to filter GDScript files.

## Platform (4.5+)

- **visionOS export**: First new platform since open-sourcing (windowed app mode)
- **SDL3 gamepad driver**: Better cross-platform gamepad support
- **Android**: Edge-to-edge display, camera feed access, 16KB page support (Android 15+)
- **Linux**: Wayland subwindow support for multi-window capability
