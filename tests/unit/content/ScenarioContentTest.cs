using System.Collections.Generic;
using GdUnit4;
using IronHex.Foundation;
using IronHex.VS.Core;
using IronHex.VS.Core.Content;
using static GdUnit4.Assertions;

namespace IronHex.Tests.Unit.Content
{
    /// <summary>
    /// Schema, builder and layered-terrain tests for the map/scenario content pipeline.
    ///
    /// Everything here uses INLINE documents — no file I/O, per tests/test-standards. The companion
    /// integration suite (ContentLibraryTest) is the one that reads the shipped assets/data files.
    /// </summary>
    [TestSuite]
    public class ScenarioContentTest
    {
        // ── Fixtures ──────────────────────────────────────────────────────────
        private const string MinimalMap = """
        { "schema_version": 1, "id": "probe", "name": "Probe",
          "shape": { "kind": "Radius", "radius": 3 } }
        """;

        private static MapDefinition Map(string json)
        {
            var m = ContentJson.TryParseMap(json, out var errs);
            AssertThat(m != null).OverrideFailureMessage($"fixture map should parse: {string.Join("; ", errs)}").IsTrue();
            return m!;
        }

        private static ScenarioDefinition Scenario(string json)
        {
            var s = ContentJson.TryParseScenario(json, out var errs);
            AssertThat(s != null).OverrideFailureMessage($"fixture scenario should parse: {string.Join("; ", errs)}").IsTrue();
            return s!;
        }

        /// <summary>A one-unit scenario on the given map id, so builder tests can vary just the placement.</summary>
        private static ScenarioDefinition OneUnit(string mapId, string at, TankClass cls = TankClass.Medium)
            => Scenario($$"""
            { "schema_version": 1, "id": "probe-scn", "name": "Probe", "map": "{{mapId}}", "seed": 7,
              "units": [ { "class": "{{cls}}", "team": "Player", "at": "{{at}}", "facing": 0 } ] }
            """);

        /// <summary>True if any warning/error line contains the fragment.</summary>
        private static bool Mentions(List<string> lines, string fragment)
        {
            foreach (string l in lines) if (l.Contains(fragment)) return true;
            return false;
        }

        // ══ Hex keys ═════════════════════════════════════════════════════════

        [TestCase]
        public void Test_HexKey_RoundTripsThroughHexCoord()
        {
            // Arrange
            var original = new HexCoord(-3, 5);

            // Act
            bool parsed = HexKey.TryParse(HexKey.Format(original), out var back);

            // Assert
            AssertThat(parsed).IsTrue();
            AssertThat(back == original).IsTrue();
        }

        [TestCase]
        public void Test_HexKey_ThreeComponentKey_IsRejected()
        {
            // s is DERIVED from q and r. Accepting "q,r,s" would let a hand-edited file carry an s that
            // contradicts them, and cube-coordinate maths would then silently disagree with the file.
            AssertThat(HexKey.TryParse("1,2,-3", out _)).IsFalse();
        }

        [TestCase]
        public void Test_HexKey_ToleratesWhitespace_ButNotGarbage()
        {
            AssertThat(HexKey.TryParse("  -1 , 2 ", out var c)).IsTrue();
            AssertThat(c == new HexCoord(-1, 2)).IsTrue();
            AssertThat(HexKey.TryParse("north", out _)).IsFalse();
            AssertThat(HexKey.TryParse("1", out _)).IsFalse();
        }

        // ══ Cover serialization ══════════════════════════════════════════════

        [TestCase]
        public void Test_CoverCell_PlainType_SerializesAsBareString()
        {
            // Arrange
            var map = Map("""
            { "schema_version": 1, "id": "probe", "shape": { "kind": "Radius", "radius": 1 },
              "cover": { "0,0": "Forest" } }
            """);

            // Act
            string json = ContentJson.ToJson(map);

            // Assert — the short form, so a diff of a hand-edited map stays readable.
            AssertThat(json.Contains("\"0,0\": \"Forest\"")).IsTrue();
        }

        [TestCase]
        public void Test_CoverCell_Trench_KeepsItsFacingThroughARoundTrip()
        {
            // Arrange — a trench's open side and turret arc depend on the facing, so it must survive save/load.
            var map = Map("""
            { "schema_version": 1, "id": "probe", "shape": { "kind": "Radius", "radius": 1 },
              "cover": { "0,0": { "type": "Trench", "facing": 4 } } }
            """);

            // Act
            var reloaded = Map(ContentJson.ToJson(map));

            // Assert
            AssertThat(reloaded.CoverAt(HexCoord.Zero) == new CoverCell(CoverType.Trench, 4)).IsTrue();
        }

        [TestCase]
        public void Test_CoverCell_ObjectFormWithoutFacing_CollapsesToTheShortForm()
        {
            // Arrange — an author may write the long form; saving normalises it so files stay byte-stable.
            var map = Map("""
            { "schema_version": 1, "id": "probe", "shape": { "kind": "Radius", "radius": 1 },
              "cover": { "0,0": { "type": "Minefield" } } }
            """);

            // Act
            string json = ContentJson.ToJson(map);

            // Assert
            AssertThat(json.Contains("\"0,0\": \"Minefield\"")).IsTrue();
            AssertThat(json.Contains("\"type\"")).IsFalse();
        }

        [TestCase]
        public void Test_SparseLayers_AbsentHexTakesTheDefault()
        {
            // Arrange — the whole point of the sparse encoding: only the touched hexes appear in the file.
            var map = Map("""
            { "schema_version": 1, "id": "probe", "shape": { "kind": "Radius", "radius": 2 },
              "default_foundation": "Sand", "foundation": { "0,0": "Hill" } }
            """);

            // Act + Assert
            AssertThat(map.FoundationAt(HexCoord.Zero).ToString()).IsEqual(FoundationType.Hill.ToString());
            AssertThat(map.FoundationAt(new HexCoord(2, 0)).ToString()).IsEqual(FoundationType.Sand.ToString());
            AssertThat(map.CoverAt(new HexCoord(2, 0)).Type.ToString()).IsEqual(CoverType.None.ToString());
        }

        // ══ Schema validation ════════════════════════════════════════════════

        [TestCase]
        public void Test_MapSchema_TrenchWithoutFacing_IsRejected()
        {
            var map = ContentJson.TryParseMap("""
            { "schema_version": 1, "id": "probe", "shape": { "kind": "Radius", "radius": 1 },
              "cover": { "0,0": "Trench" } }
            """, out var errors);

            AssertThat(map == null).IsTrue();
            AssertThat(Mentions(errors, "requires a facing")).IsTrue();
        }

        [TestCase]
        public void Test_MapSchema_FacingOnNonDirectionalCover_IsRejected()
        {
            var map = ContentJson.TryParseMap("""
            { "schema_version": 1, "id": "probe", "shape": { "kind": "Radius", "radius": 1 },
              "cover": { "0,0": { "type": "Forest", "facing": 2 } } }
            """, out var errors);

            AssertThat(map == null).IsTrue();
            AssertThat(Mentions(errors, "has no facing")).IsTrue();
        }

        [TestCase]
        public void Test_MapSchema_TerrainOutsideTheFootprint_IsRejected()
        {
            // A hex painted off the board is a silent no-op at runtime — catching it at load is the point.
            var map = ContentJson.TryParseMap("""
            { "schema_version": 1, "id": "probe", "shape": { "kind": "Radius", "radius": 1 },
              "cover": { "9,9": "Forest" } }
            """, out var errors);

            AssertThat(map == null).IsTrue();
            AssertThat(Mentions(errors, "outside the map footprint")).IsTrue();
        }

        [TestCase]
        public void Test_MapSchema_UnknownSchemaVersion_IsRejected()
        {
            var map = ContentJson.TryParseMap("""
            { "schema_version": 99, "id": "probe", "shape": { "kind": "Radius", "radius": 1 } }
            """, out var errors);

            AssertThat(map == null).IsTrue();
            AssertThat(Mentions(errors, "schema_version 99")).IsTrue();
        }

        [TestCase]
        public void Test_ScenarioSchema_TwoUnitsOnOneHex_IsRejected()
        {
            var sc = ContentJson.TryParseScenario("""
            { "schema_version": 1, "id": "x", "name": "x", "map": "probe",
              "units": [ { "class": "Light", "team": "Player", "at": "0,0", "facing": 0 },
                         { "class": "Heavy", "team": "AI",     "at": "0,0", "facing": 0 } ] }
            """, out var errors);

            AssertThat(sc == null).IsTrue();
            AssertThat(Mentions(errors, "already occupied")).IsTrue();
        }

        [TestCase]
        public void Test_ScenarioSchema_FacingOutsideZeroToFive_IsRejected()
        {
            var sc = ContentJson.TryParseScenario("""
            { "schema_version": 1, "id": "x", "name": "x", "map": "probe",
              "units": [ { "class": "Light", "team": "Player", "at": "0,0", "facing": 7 } ] }
            """, out var errors);

            AssertThat(sc == null).IsTrue();
            AssertThat(Mentions(errors, "out of range")).IsTrue();
        }

        // ══ Builder ══════════════════════════════════════════════════════════

        [TestCase]
        public void Test_Builder_UnitIdEqualsItsArrayIndex()
        {
            // The sim keys units by array index (DetonateChain, the splash walk). The schema has no id
            // field precisely so this cannot drift; assert the builder honours it.
            var map = Map(MinimalMap);
            var sc = Scenario("""
            { "schema_version": 1, "id": "x", "name": "x", "map": "probe", "seed": 7,
              "units": [ { "class": "Light",  "team": "Player", "at": "0,0",  "facing": 0 },
                         { "class": "Medium", "team": "AI",     "at": "2,0",  "facing": 3 },
                         { "class": "Heavy",  "team": "AI",     "at": "0,2",  "facing": 4 } ] }
            """);

            var result = ScenarioBuilder.Build(sc, map);

            AssertThat(result.Ok).OverrideFailureMessage(string.Join("; ", result.Errors)).IsTrue();
            for (int i = 0; i < result.State!.Units.Length; i++)
                AssertInt(result.State.Units[i].Id).IsEqual(i);
        }

        [TestCase]
        public void Test_Builder_OmittedFields_ResolveToTheClassDefaults()
        {
            // Arrange — a placement that specifies nothing but class/team/position/facing.
            var result = ScenarioBuilder.Build(OneUnit("probe", "0,0", TankClass.Heavy), Map(MinimalMap));

            // Assert
            AssertThat(result.Ok).IsTrue();
            var u = result.State!.Units[0];
            AssertInt(u.Hp).IsEqual(VsConfig.MaxHp[(int)TankClass.Heavy]);
            AssertInt(u.MpRemaining).IsEqual(VsConfig.MaxMp[(int)TankClass.Heavy]);
            AssertInt(u.AmmoAp).IsEqual(VsConfig.AmmoCarryAp);
            AssertInt(u.AmmoApfsds).IsEqual(VsConfig.AmmoCarryApfsds);
            AssertInt(u.BreachedPlatesMask).IsEqual(0);
        }

        [TestCase]
        public void Test_Builder_ExplicitOverrides_ReachTheTankState()
        {
            var sc = Scenario("""
            { "schema_version": 1, "id": "x", "name": "x", "map": "probe", "seed": 7,
              "units": [ { "class": "Medium", "team": "AI", "at": "1,0", "facing": 2,
                           "hp": 1, "mp": 0,
                           "ammo": { "ap": 0, "heat": 0, "he": 0, "apfsds": 0 },
                           "status": { "fire": 2, "suppressed": true, "track_damaged": true, "ambush_blocked": true },
                           "breached_plates": [ "Front", "Rear" ] } ] }
            """);

            var result = ScenarioBuilder.Build(sc, Map(MinimalMap));

            AssertThat(result.Ok).OverrideFailureMessage(string.Join("; ", result.Errors)).IsTrue();
            var u = result.State!.Units[0];
            AssertInt(u.Hp).IsEqual(1);
            AssertInt(u.MpRemaining).IsEqual(0);
            AssertThat(u.RackEmpty).OverrideFailureMessage("all four ammo types set to 0 must read as an empty rack").IsTrue();
            AssertInt(u.FireTurns).IsEqual(2);
            AssertThat(u.Suppressed).IsTrue();
            AssertThat(u.TrackDamaged).IsTrue();
            AssertThat(u.AmbushBlocked).IsTrue();
            AssertInt(u.BreachedPlatesMask).IsEqual((1 << VsConfig.PlateFront) | (1 << VsConfig.PlateRear));
        }

        [TestCase]
        public void Test_Builder_UnitOffTheMap_IsAnError()
        {
            var result = ScenarioBuilder.Build(OneUnit("probe", "9,0"), Map(MinimalMap));

            AssertThat(result.Ok).IsFalse();
            AssertThat(result.State == null).IsTrue();
            AssertThat(Mentions(result.Errors, "off the map")).IsTrue();
        }

        [TestCase]
        public void Test_Builder_UnitStartingOnDeepWater_IsAnError()
        {
            // Arrange — a placement no amount of MP could ever legally reach.
            var map = Map("""
            { "schema_version": 1, "id": "probe", "shape": { "kind": "Radius", "radius": 3 },
              "foundation": { "0,0": "DeepWater" } }
            """);

            var result = ScenarioBuilder.Build(OneUnit("probe", "0,0"), map);

            AssertThat(result.Ok).IsFalse();
            AssertThat(Mentions(result.Errors, "impassable ground")).IsTrue();
        }

        [TestCase]
        public void Test_Builder_ScenarioNamingADifferentMap_IsAnError()
        {
            // Guards the loader wiring: handing the right scenario the wrong map would otherwise produce a
            // plausible-looking battle on the wrong ground.
            var otherMap = Map("""
            { "schema_version": 1, "id": "elsewhere", "shape": { "kind": "Radius", "radius": 3 } }
            """);

            var result = ScenarioBuilder.Build(OneUnit("probe", "0,0"), otherMap);

            AssertThat(result.Ok).IsFalse();
            AssertThat(Mentions(result.Errors, "was handed")).IsTrue();
        }

        [TestCase]
        public void Test_Builder_PinnedSeed_ProducesTheSameRngStreamEveryBuild()
        {
            var map = Map(MinimalMap);

            var a = ScenarioBuilder.Build(OneUnit("probe", "0,0"), map);
            var b = ScenarioBuilder.Build(OneUnit("probe", "0,0"), map);

            AssertThat(a.Ok && b.Ok).IsTrue();
            AssertThat(a.Seed == b.Seed).IsTrue();
            for (int i = 0; i < 8; i++)
                AssertThat(a.State!.Rng.NextUInt() == b.State!.Rng.NextUInt())
                    .OverrideFailureMessage($"draw {i} diverged on a pinned seed").IsTrue();
        }

        [TestCase]
        public void Test_Builder_SeedOverride_BeatsThePinnedSeed()
        {
            // The editor's "reroll" must be able to shake a bench scenario off its pinned seed.
            var result = ScenarioBuilder.Build(OneUnit("probe", "0,0"), Map(MinimalMap), seedOverride: 12345UL);

            AssertThat(result.Ok).IsTrue();
            AssertThat(result.Seed == 12345UL).IsTrue();
        }

        [TestCase]
        public void Test_Builder_UnsimulatedTerrain_IsWarnedAboutButStillBuilds()
        {
            // The load-bearing behaviour of the whole content pipeline: an author may paint the full canon
            // palette long before the sim implements it, and must be TOLD which brushes did nothing rather
            // than left guessing. It is a warning, never an error — the map still loads.
            var map = Map("""
            { "schema_version": 1, "id": "probe", "shape": { "kind": "Radius", "radius": 3 },
              "cover": { "1,0": { "type": "Trench", "facing": 0 }, "0,1": "Smoke" },
              "objects": [ { "kind": "Dam", "at": "2,0" } ] }
            """);

            var result = ScenarioBuilder.Build(OneUnit("probe", "0,0"), map);

            AssertThat(result.Ok).OverrideFailureMessage("unsimulated terrain must not block the build").IsTrue();
            AssertThat(Mentions(result.Warnings, "Trench")).IsTrue();
            AssertThat(Mentions(result.Warnings, "Smoke")).IsTrue();
            AssertThat(Mentions(result.Warnings, "Dam")).IsTrue();
        }

        [TestCase]
        public void Test_Builder_PlacementOutsideTheDeployZone_IsAWarningNotAnError()
        {
            // Bench scenarios deliberately ignore deploy zones; the editor still wants to point it out.
            var map = Map("""
            { "schema_version": 1, "id": "probe", "shape": { "kind": "Radius", "radius": 3 },
              "deploy_zones": { "Player": [ "0,3" ] } }
            """);

            var result = ScenarioBuilder.Build(OneUnit("probe", "0,0"), map);

            AssertThat(result.Ok).IsTrue();
            AssertThat(Mentions(result.Warnings, "deploy zone")).IsTrue();
        }

        // ══ Layered terrain semantics ════════════════════════════════════════

        /// <summary>A layered board of the given radius with sparse overrides.</summary>
        private static TerrainBoard Board(int radius, FoundationType def,
                                          Dictionary<HexCoord, FoundationType>? foundation = null,
                                          Dictionary<HexCoord, CoverCell>? cover = null)
            => new(HexGrid.Disk(HexCoord.Zero, radius), def,
                   foundation ?? new Dictionary<HexCoord, FoundationType>(),
                   cover ?? new Dictionary<HexCoord, CoverCell>());

        [TestCase]
        public void Test_Terrain_DragFoundation_CostsOneForALightAndTwoForTheOthers()
        {
            // The Light-scout discount IS the class movement identity (terrain.md 2026-07-12) — the whole
            // reason MoveCost had to become class-aware.
            var board = Board(2, FoundationType.Sand);
            var hex = new HexCoord(1, 0);

            AssertInt(board.MoveCost(hex, TankClass.Light)).IsEqual(1);
            AssertInt(board.MoveCost(hex, TankClass.Medium)).IsEqual(2);
            AssertInt(board.MoveCost(hex, TankClass.Heavy)).IsEqual(2);
        }

        [TestCase]
        public void Test_Terrain_SolidGround_CostsOneForEveryClass()
        {
            var board = Board(2, FoundationType.Solid);
            var hex = new HexCoord(1, 0);

            AssertInt(board.MoveCost(hex, TankClass.Light)).IsEqual(1);
            AssertInt(board.MoveCost(hex, TankClass.Heavy)).IsEqual(1);
        }

        [TestCase]
        public void Test_Terrain_DeepWaterAndDitch_AreImpassableToEveryClass()
        {
            var board = Board(2, FoundationType.Solid,
                foundation: new() { [new HexCoord(1, 0)] = FoundationType.DeepWater },
                cover:      new() { [new HexCoord(0, 1)] = new CoverCell(CoverType.AntiTankDitch) });

            AssertThat(board.IsPassable(new HexCoord(1, 0), TankClass.Light)).IsFalse();
            AssertThat(board.IsPassable(new HexCoord(1, 0), TankClass.Heavy)).IsFalse();
            AssertThat(board.IsPassable(new HexCoord(0, 1), TankClass.Light)).IsFalse();
        }

        [TestCase]
        public void Test_Terrain_LosBlockingCover_IsDerivedFromTheCoverLayer()
        {
            var board = Board(2, FoundationType.Solid, cover: new()
            {
                [new HexCoord(1, 0)]  = new CoverCell(CoverType.Smoke),
                [new HexCoord(0, 1)]  = new CoverCell(CoverType.BurningForest),
                [new HexCoord(-1, 0)] = new CoverCell(CoverType.Forest), // canon: forest does NOT block LOS
            });

            AssertThat(board.BlocksLos(new HexCoord(1, 0))).IsTrue();
            AssertThat(board.BlocksLos(new HexCoord(0, 1))).IsTrue();
            AssertThat(board.BlocksLos(new HexCoord(-1, 0)))
                .OverrideFailureMessage("Forest is an HE/HEAT screen, not an LOS blocker").IsFalse();
        }

        [TestCase]
        public void Test_LegacyBoard_IsUnaffectedByTheLayeredModel()
        {
            // Regression guard: every hand-built bench board and combat test uses the flat constructor and
            // must keep behaving exactly as before the two-layer model landed.
            var board = new TerrainBoard(HexGrid.Disk(HexCoord.Zero, 2), new[] { new HexCoord(1, 0) });

            AssertThat(board.IsLayered).IsFalse();
            AssertInt(board.MoveCost(new HexCoord(0, 1), TankClass.Heavy)).IsEqual(1);
            AssertThat(board.BlocksLos(new HexCoord(1, 0))).IsTrue();
            AssertThat(board.IsPassable(new HexCoord(0, 1), TankClass.Heavy)).IsTrue();
        }

        // ══ Layered terrain through the orchestrator ═════════════════════════

        private static TurnOrchestrator Stage(TerrainBoard terrain, TankState unit, out BattleState state)
        {
            state = new BattleState(new[] { unit }, terrain, new Pcg32(1UL, 1UL));
            var orch = new TurnOrchestrator(state, new CombatResolver());
            orch.RunPhase1SideOrder();
            return orch;
        }

        private static TankState Tank(TankClass cls, HexCoord pos)
            => new()
            {
                Id = 0, Class = cls, Team = Team.Player, Position = pos, Facing = 0,
                Hp = VsConfig.MaxHp[(int)cls], MpRemaining = VsConfig.MaxMp[(int)cls],
                AmmoAp = VsConfig.AmmoCarryAp,
            };

        [TestCase]
        public void Test_Move_HeavyEntersDragGround_ViaTheDifficultEntryGuarantee()
        {
            // A 1-MP Heavy cannot afford a 2-MP sand hex, and rule 6 is the only reason it is reachable at
            // all. Without the class-aware cost this test would pass for the wrong reason (cost 1).
            var board = Board(2, FoundationType.Solid,
                foundation: new() { [new HexCoord(1, 0)] = FoundationType.Sand });
            var orch = Stage(board, Tank(TankClass.Heavy, HexCoord.Zero), out var state);

            var (res, _) = orch.SubmitAction(new GameAction
            { Type = ActionType.Move, ActorId = 0, TargetHex = new HexCoord(1, 0) });

            AssertThat(res.ToString()).IsEqual(ActionResult.Ok.ToString());
            AssertThat(state.Units[0].Position == new HexCoord(1, 0)).IsTrue();
            AssertInt(state.Units[0].MpRemaining).OverrideFailureMessage("difficult entry ends the move at 0 MP").IsEqual(0);
        }

        [TestCase]
        public void Test_Move_DeepWater_IsRefusedEvenWithAFullBudget()
        {
            // Rule 6 covers COST, never passability — a full-budget Light must still be turned away.
            var board = Board(2, FoundationType.Solid,
                foundation: new() { [new HexCoord(1, 0)] = FoundationType.DeepWater });
            var orch = Stage(board, Tank(TankClass.Light, HexCoord.Zero), out var state);

            var (res, _) = orch.SubmitAction(new GameAction
            { Type = ActionType.Move, ActorId = 0, TargetHex = new HexCoord(1, 0) });

            AssertThat(res.ToString()).IsEqual(ActionResult.Impassable.ToString());
            AssertThat(state.Units[0].Position == HexCoord.Zero).IsTrue();
            AssertInt(state.Units[0].MpRemaining).IsEqual(VsConfig.MaxMp[(int)TankClass.Light]);
        }

        [TestCase]
        public void Test_Move_Forest_ChargesAfterTheEntry_SoTheEntryItselfIsAlwaysAffordable()
        {
            // Ordering is the whole rule (terrain.md 2026-07-12): a Light with 3 MP pays 1 to enter the
            // forest and only THEN loses 1 more — landing on 1, not being refused for lacking 2 up front.
            var board = Board(2, FoundationType.Solid,
                cover: new() { [new HexCoord(1, 0)] = new CoverCell(CoverType.Forest) });
            var orch = Stage(board, Tank(TankClass.Light, HexCoord.Zero), out var state);

            var (res, _) = orch.SubmitAction(new GameAction
            { Type = ActionType.Move, ActorId = 0, TargetHex = new HexCoord(1, 0) });

            AssertThat(res.ToString()).IsEqual(ActionResult.Ok.ToString());
            AssertInt(state.Units[0].MpRemaining)
                .OverrideFailureMessage("3 MP - 1 entry - 1 difficult-ground penalty = 1").IsEqual(1);
        }

        [TestCase]
        public void Test_Move_ForestPenalty_FloorsAtZero_AndNeverTouchesTheActionToken()
        {
            // A Heavy spends its only MP entering, then eats the penalty against an empty budget. It must
            // floor at 0 rather than go negative — and it is still holding its token, so it is still lethal.
            var board = Board(2, FoundationType.Solid,
                cover: new() { [new HexCoord(1, 0)] = new CoverCell(CoverType.Forest) });
            var orch = Stage(board, Tank(TankClass.Heavy, HexCoord.Zero), out var state);

            orch.SubmitAction(new GameAction { Type = ActionType.Move, ActorId = 0, TargetHex = new HexCoord(1, 0) });

            AssertInt(state.Units[0].MpRemaining).IsEqual(0);
            AssertThat(state.Units[0].HasActionToken)
                .OverrideFailureMessage("terrain must never spend the Action Token").IsTrue();
        }

        [TestCase]
        public void Test_Move_Minefield_DamagesTheEnteringTank_AndIsConsumed()
        {
            // Deterministic, no roll. And the mine must be REMOVED — otherwise the same hex re-detonates
            // on every later entry, which is the obvious way to get this wrong.
            var mine = new HexCoord(1, 0);
            var board = Board(2, FoundationType.Solid,
                cover: new() { [mine] = new CoverCell(CoverType.Minefield) });
            var orch = Stage(board, Tank(TankClass.Medium, HexCoord.Zero), out var state);
            int hpBefore = state.Units[0].Hp;

            orch.SubmitAction(new GameAction { Type = ActionType.Move, ActorId = 0, TargetHex = mine });

            AssertInt(state.Units[0].Hp).IsEqual(hpBefore - VsConfig.MineDamage);
            AssertThat(board.CoverAt(mine).Type.ToString())
                .OverrideFailureMessage("the mine must be consumed - the hex becomes open ground").IsEqual(CoverType.None.ToString());
            AssertThat(board.BlocksLos(mine)).IsFalse();
        }

        [TestCase]
        public void Test_LegalActions_ExcludeImpassableNeighbours()
        {
            // The move highlight in the UI is driven off this list; offering deep water would let a player
            // click a move the orchestrator then refuses.
            var board = Board(2, FoundationType.Solid,
                foundation: new() { [new HexCoord(1, 0)] = FoundationType.DeepWater });
            var orch = Stage(board, Tank(TankClass.Light, HexCoord.Zero), out _);

            var legal = orch.EnumerateLegalActions(0);

            foreach (var a in legal)
                AssertThat(a.Type == ActionType.Move && a.TargetHex == new HexCoord(1, 0))
                    .OverrideFailureMessage("deep water was offered as a legal move").IsFalse();
        }
    }
}
