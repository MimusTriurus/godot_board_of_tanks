using System.Collections.Generic;
using System.IO;
using GdUnit4;
using IronHex.Foundation;
using IronHex.VS.Core;
using IronHex.VS.Core.Content;
using static GdUnit4.Assertions;

namespace IronHex.Tests.Integration.Content
{
    /// <summary>
    /// Validates the SHIPPED content under assets/data — every map and scenario file actually parses,
    /// validates, resolves its map reference, and builds a battle.
    ///
    /// This is an integration suite, not a unit suite, precisely because it touches the filesystem: the
    /// artifact under test IS the set of files on disk. Schema and builder behaviour is unit-tested with
    /// inline documents in ScenarioContentTest.
    ///
    /// It also pins the JSON port against ScenarioCatalog field-by-field. The hardcoded catalogue is kept
    /// alive as the baseline: while both exist, a typo in either is caught here.
    /// </summary>
    [TestSuite]
    public class ContentLibraryTest
    {
        /// <summary>Maps the JSON files onto the catalogue by index. Order is the catalogue's.</summary>
        private static readonly string[] PortedScenarioIds =
        {
            "free-play-3v3",
            "firing-range-heavy",
            "apfsds-pass-through",
            "ricochet-bank-shot",
            "detonation-chain",
        };

        /// <summary>Walks up from the test assembly to the repo root (the directory holding project.godot).
        /// Beats a relative path: the test host's working directory is not the repo root.</summary>
        private static string RepoRoot()
        {
            var dir = new DirectoryInfo(System.AppContext.BaseDirectory);
            while (dir != null && !File.Exists(Path.Combine(dir.FullName, "project.godot")))
                dir = dir.Parent;
            AssertThat(dir != null).OverrideFailureMessage("could not locate the repo root (no project.godot above the test assembly)").IsTrue();
            return dir!.FullName;
        }

        private static string ContentDir(string leaf) => Path.Combine(RepoRoot(), "assets", "data", leaf);

        private static Dictionary<string, MapDefinition> LoadMaps()
        {
            var maps = new Dictionary<string, MapDefinition>();
            foreach (string path in Directory.GetFiles(ContentDir("maps"), "*.json"))
            {
                var map = ContentJson.TryParseMap(File.ReadAllText(path), out var errors);
                AssertThat(map != null)
                    .OverrideFailureMessage($"{Path.GetFileName(path)} failed to load: {string.Join("; ", errors)}").IsTrue();
                maps[map!.Id] = map;
            }
            return maps;
        }

        private static Dictionary<string, ScenarioDefinition> LoadScenarios()
        {
            var scenarios = new Dictionary<string, ScenarioDefinition>();
            foreach (string path in Directory.GetFiles(ContentDir("scenarios"), "*.json"))
            {
                var sc = ContentJson.TryParseScenario(File.ReadAllText(path), out var errors);
                AssertThat(sc != null)
                    .OverrideFailureMessage($"{Path.GetFileName(path)} failed to load: {string.Join("; ", errors)}").IsTrue();
                scenarios[sc!.Id] = sc;
            }
            return scenarios;
        }

        [TestCase]
        public void Test_EveryShippedMap_LoadsAndItsIdMatchesItsFilename()
        {
            // The loader indexes maps by id, so an id that disagrees with the filename makes a map
            // impossible to find by the name an author sees in the browser.
            foreach (string path in Directory.GetFiles(ContentDir("maps"), "*.json"))
            {
                var map = ContentJson.TryParseMap(File.ReadAllText(path), out var errors);
                AssertThat(map != null).OverrideFailureMessage($"{Path.GetFileName(path)}: {string.Join("; ", errors)}").IsTrue();
                AssertThat(map!.Id).IsEqual(Path.GetFileNameWithoutExtension(path));
            }
        }

        [TestCase]
        public void Test_EveryShippedScenario_LoadsAndResolvesItsMap()
        {
            var maps = LoadMaps();

            foreach (string path in Directory.GetFiles(ContentDir("scenarios"), "*.json"))
            {
                var sc = ContentJson.TryParseScenario(File.ReadAllText(path), out var errors);
                AssertThat(sc != null).OverrideFailureMessage($"{Path.GetFileName(path)}: {string.Join("; ", errors)}").IsTrue();
                AssertThat(sc!.Id).IsEqual(Path.GetFileNameWithoutExtension(path));
                AssertThat(maps.ContainsKey(sc.Map))
                    .OverrideFailureMessage($"{sc.Id} references map '{sc.Map}', which does not exist").IsTrue();
            }
        }

        [TestCase]
        public void Test_EveryShippedScenario_BuildsWithoutErrors()
        {
            var maps = LoadMaps();

            foreach (var sc in LoadScenarios().Values)
            {
                var result = ScenarioBuilder.Build(sc, maps[sc.Map]);
                AssertThat(result.Ok)
                    .OverrideFailureMessage($"{sc.Id} failed to build: {string.Join("; ", result.Errors)}").IsTrue();
                AssertInt(result.State!.Units.Length).IsEqual(sc.Units.Count);
            }
        }

        [TestCase]
        public void Test_EveryShippedFile_RoundTripsByteStable()
        {
            // Save must be idempotent, or every editor save would churn the file and every diff would be
            // noise. Serializing a freshly-parsed document twice has to yield identical text.
            foreach (var map in LoadMaps().Values)
            {
                string once = ContentJson.ToJson(map);
                string twice = ContentJson.ToJson(ContentJson.TryParseMap(once, out _)!);
                AssertThat(twice).OverrideFailureMessage($"map {map.Id} is not round-trip stable").IsEqual(once);
            }

            foreach (var sc in LoadScenarios().Values)
            {
                string once = ContentJson.ToJson(sc);
                string twice = ContentJson.ToJson(ContentJson.TryParseScenario(once, out _)!);
                AssertThat(twice).OverrideFailureMessage($"scenario {sc.Id} is not round-trip stable").IsEqual(once);
            }
        }

        [TestCase]
        public void Test_PortedScenarios_MatchTheHardcodedCatalogueFieldForField()
        {
            // The catalogue is the baseline the port must reproduce exactly: a single wrong facing would
            // silently turn a bench that demonstrates a ricochet into one that demonstrates a penetration.
            var maps = LoadMaps();
            var scenarios = LoadScenarios();

            AssertInt(PortedScenarioIds.Length)
                .OverrideFailureMessage("a scenario was added to the catalogue without a JSON port")
                .IsEqual(ScenarioCatalog.All.Count);

            for (int i = 0; i < PortedScenarioIds.Length; i++)
            {
                var cat = ScenarioCatalog.All[i];
                var sc = scenarios[PortedScenarioIds[i]];
                var map = maps[sc.Map];
                string tag = PortedScenarioIds[i];

                AssertThat(map.Shape.Radius == cat.BoardRadius)
                    .OverrideFailureMessage($"{tag}: radius {map.Shape.Radius} != catalogue {cat.BoardRadius}").IsTrue();
                AssertThat(sc.Sandbox == cat.Sandbox).OverrideFailureMessage($"{tag}: sandbox flag differs").IsTrue();
                AssertThat(sc.Seed == cat.FixedSeed).OverrideFailureMessage($"{tag}: seed differs").IsTrue();

                AssertLosBlockersMatch(tag, map, cat);
                AssertUnitsMatch(tag, sc, cat, maps[sc.Map]);
            }
        }

        private static void AssertLosBlockersMatch(string tag, MapDefinition map, Scenario cat)
        {
            var terrain = ScenarioBuilder.Build(
                new ScenarioDefinition
                {
                    Id = "probe", Name = "probe", Map = map.Id, Seed = 1UL,
                    Units = { new ScenarioUnit { Class = TankClass.Light, Team = Team.Player, At = "0,0", Facing = 0 } },
                }, map).State!.Terrain;

            foreach (var blocker in cat.LosBlockers)
                AssertThat(terrain.BlocksLos(blocker))
                    .OverrideFailureMessage($"{tag}: catalogue blocks LOS at {blocker}, the map does not").IsTrue();

            int jsonBlockers = 0;
            foreach (var kv in map.Cover)
                if (kv.Value.Type is CoverType.Building or CoverType.Smoke or CoverType.BurningForest) jsonBlockers++;
            AssertInt(jsonBlockers)
                .OverrideFailureMessage($"{tag}: map has {jsonBlockers} LOS blockers, catalogue has {cat.LosBlockers.Length}")
                .IsEqual(cat.LosBlockers.Length);
        }

        private static void AssertUnitsMatch(string tag, ScenarioDefinition sc, Scenario cat, MapDefinition map)
        {
            var built = ScenarioBuilder.Build(sc, map);
            AssertThat(built.Ok).OverrideFailureMessage($"{tag}: {string.Join("; ", built.Errors)}").IsTrue();

            var expected = cat.BuildUnits();
            AssertInt(built.State!.Units.Length)
                .OverrideFailureMessage($"{tag}: unit count differs").IsEqual(expected.Length);

            for (int u = 0; u < expected.Length; u++)
            {
                var e = expected[u];
                var a = built.State.Units[u];
                string at = $"{tag}[{u}]";

                AssertInt(a.Id).OverrideFailureMessage($"{at}: Id must equal the array index").IsEqual(u);
                AssertThat(a.Class.ToString()).OverrideFailureMessage($"{at}: class").IsEqual(e.Class.ToString());
                AssertThat(a.Team.ToString()).OverrideFailureMessage($"{at}: team").IsEqual(e.Team.ToString());
                AssertThat(a.Position == e.Position).OverrideFailureMessage($"{at}: position {a.Position} != {e.Position}").IsTrue();
                AssertInt(a.Facing).OverrideFailureMessage($"{at}: facing").IsEqual(e.Facing);
                AssertInt(a.Hp).OverrideFailureMessage($"{at}: hp").IsEqual(e.Hp);
                AssertInt(a.MpRemaining).OverrideFailureMessage($"{at}: mp").IsEqual(e.MpRemaining);
                AssertInt(a.AmmoAp).OverrideFailureMessage($"{at}: ammo.ap").IsEqual(e.AmmoAp);
                AssertInt(a.AmmoHeat).OverrideFailureMessage($"{at}: ammo.heat").IsEqual(e.AmmoHeat);
                AssertInt(a.AmmoHe).OverrideFailureMessage($"{at}: ammo.he").IsEqual(e.AmmoHe);
                AssertInt(a.AmmoApfsds).OverrideFailureMessage($"{at}: ammo.apfsds").IsEqual(e.AmmoApfsds);
                AssertInt(a.BreachedPlatesMask).OverrideFailureMessage($"{at}: breached plates").IsEqual(e.BreachedPlatesMask);
            }
        }
    }
}
