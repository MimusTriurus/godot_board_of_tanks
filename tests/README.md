# Test Infrastructure — Iron Hex

**Engine**: Godot 4.6
**Language**: C# (.NET 9)
**Test Framework**: GdUnit4 (Godot-native C# test framework)
**CI**: `.github/workflows/tests.yml` — runs on every push to `main` and every PR
**Setup date**: 2026-05-31

---

## Installing GdUnit4

GdUnit4 must be installed before tests can run:

1. Open Godot → **AssetLib** → search `GdUnit4` → **Download & Install**
2. Enable the plugin: **Project → Project Settings → Plugins → GdUnit4 ✓**
3. Restart the editor
4. Verify: `res://addons/gdunit4/` exists in the project

---

## Directory Layout

```
tests/
  unit/           # Isolated unit tests — formulas, state machines, pure C# logic
  integration/    # Cross-system tests — save/load round-trips, multi-system flows
  smoke/          # Critical path checklist for /smoke-check gate (manual)
  evidence/       # Screenshot logs and manual test sign-off records
  gdunit4_runner.gd  # Headless CI entry point (do not modify)
```

---

## Running Tests

### In the Editor (interactive)

Open the **GdUnit4 panel** (bottom dock) → click **Run All**.

### Headless (CI / command line)

```
godot --headless --script tests/gdunit4_runner.gd
```

### Run a specific system's tests

```
godot --headless --script tests/gdunit4_runner.gd -- --test-suite=tests/unit/combat/
```

---

## Running the C# determinism test on this machine (Godot 4.5.2)

The C# solution (`IronHex.sln`) and the first test (`tests/unit/foundation/Pcg32DeterminismTest.cs`)
already exist and **build clean**. GdUnit4's C# tests run via `dotnet test`, which launches a Godot
runtime resolved from the `GODOT_BIN` environment variable.

> **Prerequisite:** install the GdUnit4 **AssetLib** addon once (see *Installing GdUnit4* above) — the
> editor panel and the test adapter expect `res://addons/gdunit4/` to be present.

**PowerShell:**
```powershell
$env:GODOT_BIN = "D:\Soft\Godot_v4.5.2-stable_mono_win64\Godot_v4.5.2-stable_mono_win64.exe"
dotnet test IronHex.sln
```

**Build only (no Godot needed — verifies code + csproj compile):**
```powershell
dotnet build IronHex.sln
```

> **Note — engine version:** the project is *pinned* to Godot 4.6 (see `CLAUDE.md`), but the scaffold
> targets **net8.0 / `Godot.NET.Sdk` 4.5.0 / `GodotSharp` 4.5.0** to match the installed 4.5.2 editor.
> This mismatch is tracked tech debt: when the engine is upgraded to 4.6, bump the TFM to `net9.0`,
> `Godot.NET.Sdk` to `4.6.0`, and `GodotSharp` to `4.6.x` (each `.csproj` carries a `TODO` marking the spot).

**GdUnit4Net package versions used:** `gdUnit4.api` 5.0.0 · `gdUnit4.test.adapter` 3.0.0 ·
`Microsoft.NET.Test.Sdk` 17.14.1 · `GodotSharp` 4.5.0.

## Test Naming Conventions

| Item | Convention | Example |
|---|---|---|
| **Test file** | `[system]_[feature]_test.cs` | `CombatDamageTest.cs` |
| **Test class** | `[System][Feature]Test` | `CombatDamageTest` |
| **Test method** | `Test_[Scenario]_[ExpectedOutcome]()` | `Test_SideShot_DealsCorrectDamage()` |
| **Test directory** | `tests/[type]/[system]/` | `tests/unit/combat/` |

---

## Story Type → Test Evidence Requirements

| Story Type | Required Evidence | Gate |
|---|---|---|
| **Logic** (formulas, AI, state machines) | Automated unit test — must pass in CI | **BLOCKING** |
| **Integration** (multi-system flows) | Integration test OR documented playtest report | **BLOCKING** |
| **Visual/Feel** (animation, VFX, impact feel) | Screenshot + lead sign-off in `tests/evidence/` | Advisory |
| **UI** (menus, HUD, screens) | Manual walkthrough doc OR interaction test | Advisory |
| **Config/Data** (balance tuning) | Smoke check pass | Advisory |

**Required coverage**: 80% for gameplay logic systems (combat resolution, initiative,
garage supply economy, all edge cases documented in GDDs). UI and visual systems are
excluded from the coverage requirement.

---

## What NOT to Automate

- Visual fidelity (shader output, VFX appearance, animation curves)
- "Feel" qualities (input responsiveness, perceived weight)
- Platform-specific rendering (test on target hardware, not headlessly)
- Full gameplay sessions (covered by playtesting, not automation)

---

## GdUnit4 C# Test Example

```csharp
using GdUnit4;
using static GdUnit4.Assertions;

[TestSuite]
public class CombatDamageTest
{
    [TestCase]
    public void Test_ApPenetration_FrontArmor_NoLoss()
    {
        // Arrange
        var resolver = new CombatResolver();
        var shot = new ShotRequest { AmmoType = AmmoType.Ap, HitFace = ArmorFace.Front };
        var target = new UnitState { ArmorFront = 10 };
        
        // Act
        var result = resolver.ResolveShot(shot, target);
        
        // Assert
        AssertThat(result.DamageDealt).IsEqual(0); // AP bounces off front armor
        AssertThat(result.Terminal).IsEqual(TerminalStep.Ricocheted);
    }
}
```

---

## CI Notes

- Tests run on **every push to `main`** and **every pull request** targeting `main`
- A failed test suite **blocks merging** — never disable or skip failing tests
- Test results are uploaded as GitHub Actions artifacts after each run
- Target test run time: < 2 minutes for the full unit suite

---

## Next Steps

1. **Install GdUnit4** via AssetLib (see above)
2. Write the first test: `tests/unit/combat/CombatDamageTest.cs`
3. Run `/qa-plan sprint` before the first sprint to classify stories and assign test evidence
4. Run `/smoke-check` before every QA hand-off (reads `tests/smoke/critical-paths.md`)
