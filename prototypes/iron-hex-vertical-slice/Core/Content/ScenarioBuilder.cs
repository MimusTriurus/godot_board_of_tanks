// VERTICAL SLICE - NOT FOR PRODUCTION
// Map/scenario content pipeline — turns two authored documents into a live BattleState.
// Date: 2026-07-30
//
// This is the single seam between authored content and the simulation. It is also the single place
// that decides what a canon terrain type COLLAPSES TO in a sim that does not yet implement all of
// ADR-0010 — and it reports every such collapse instead of applying it silently, so an author is never
// left wondering why the trench they painted did nothing.

using System;
using System.Collections.Generic;
using IronHex.Foundation;

namespace IronHex.VS.Core.Content
{
    /// <summary>Outcome of a build: either a state, or the reasons there isn't one.</summary>
    public sealed class ScenarioBuildResult
    {
        /// <summary>The live battle, or null if <see cref="Errors"/> is non-empty.</summary>
        public BattleState? State { get; init; }

        /// <summary>Blocking problems. A non-empty list means <see cref="State"/> is null.</summary>
        public List<string> Errors { get; } = new();

        /// <summary>Non-blocking notes — chiefly terrain that was authored but is not simulated yet.
        /// The editor surfaces these next to the affected brush.</summary>
        public List<string> Warnings { get; } = new();

        /// <summary>The seed actually used, whether pinned by the scenario or drawn fresh. Worth keeping:
        /// a bug found on an unpinned board can be pinned afterwards by copying this back into the file.</summary>
        public ulong Seed { get; init; }

        public bool Ok => Errors.Count == 0 && State != null;
    }

    /// <summary>Builds a <see cref="BattleState"/> from a scenario plus the map it names.</summary>
    public static class ScenarioBuilder
    {
        /// <summary>RNG stream separation: the AI's Pcg32 is derived from the battle seed with this salt,
        /// mirroring the headless runner so a pinned seed reproduces the same AI errors.</summary>
        public const ulong AiSalt = 0xA1_0000_0000UL;

        /// <summary>
        /// Assembles the battle. <paramref name="seedOverride"/> beats the scenario's pinned seed (the
        /// editor's "reroll" button); when neither is present a fresh seed is drawn and reported back in
        /// <see cref="ScenarioBuildResult.Seed"/>.
        /// </summary>
        public static ScenarioBuildResult Build(ScenarioDefinition scenario, MapDefinition map, ulong? seedOverride = null)
        {
            if (scenario == null) throw new ArgumentNullException(nameof(scenario));
            if (map == null) throw new ArgumentNullException(nameof(map));

            var errors = new List<string>();
            var warnings = new List<string>();

            errors.AddRange(map.Validate());
            errors.AddRange(scenario.Validate());

            if (!string.Equals(scenario.Map, map.Id, StringComparison.Ordinal))
                errors.Add($"scenario '{scenario.Id}' names map '{scenario.Map}' but was handed '{map.Id}'.");

            var cells = map.TryEnumerateCells(errors);
            if (cells == null || errors.Count > 0)
                return Fail(errors, warnings);

            // ── Terrain layers ────────────────────────────────────────────────
            var foundation = new Dictionary<HexCoord, FoundationType>();
            foreach (var kv in map.Foundation) foundation[HexKey.Parse(kv.Key)] = kv.Value;

            var cover = new Dictionary<HexCoord, CoverCell>();
            foreach (var kv in map.Cover) cover[HexKey.Parse(kv.Key)] = kv.Value;

            ReportUnsimulated(map, cells, foundation, cover, warnings);

            var terrain = new TerrainBoard(cells, map.DefaultFoundation, foundation, cover);

            // ── Units ─────────────────────────────────────────────────────────
            var units = new TankState[scenario.Units.Count];
            for (int i = 0; i < scenario.Units.Count; i++)
            {
                var def = scenario.Units[i];
                var pos = HexKey.Parse(def.At);

                if (!cells.Contains(pos))
                {
                    errors.Add($"units[{i}] ({def.Class} {def.Team}) is at {def.At}, which is off the map.");
                    continue;
                }
                if (!terrain.IsPassable(pos, def.Class))
                {
                    errors.Add($"units[{i}] ({def.Class} {def.Team}) starts on impassable ground at {def.At} " +
                               $"({terrain.FoundationAt(pos)}/{terrain.CoverAt(pos).Type}).");
                    continue;
                }

                CheckDeployZone(map, def, i, pos, warnings);

                units[i] = ToTankState(i, def);
            }

            if (errors.Count > 0) return Fail(errors, warnings);

            ulong seed = seedOverride ?? scenario.Seed ?? FreshSeed();
            var state = new BattleState(units, terrain, new Pcg32(seed, 1UL));

            var result = new ScenarioBuildResult { State = state, Seed = seed };
            result.Warnings.AddRange(warnings);
            return result;
        }

        /// <summary>Materialises one authored placement, resolving every "null = the class default".</summary>
        private static TankState ToTankState(int id, ScenarioUnit def)
        {
            int cls = (int)def.Class;
            var s = new TankState
            {
                Id          = id, // the INDEX is the Id — the sim keys units by index (see ScenarioUnit)
                Class       = def.Class,
                Team        = def.Team,
                Position    = HexKey.Parse(def.At),
                Facing      = def.Facing,
                Hp          = def.Hp ?? VsConfig.MaxHp[cls],
                MpRemaining = def.Mp ?? VsConfig.MaxMp[cls],
                AmmoAp      = def.Ammo?.Ap     ?? VsConfig.AmmoCarryAp,
                AmmoHeat    = def.Ammo?.Heat   ?? VsConfig.AmmoCarryHeat,
                AmmoHe      = def.Ammo?.He     ?? VsConfig.AmmoCarryHe,
                AmmoApfsds  = def.Ammo?.Apfsds ?? VsConfig.AmmoCarryApfsds,
            };

            if (def.Status is UnitStatus st)
            {
                s.FireTurns     = st.Fire;
                s.Suppressed    = st.Suppressed;
                s.TrackDamaged  = st.TrackDamaged;
                s.AmbushBlocked = st.AmbushBlocked;
            }

            if (def.Ambush is AmbushSetup amb)
            {
                s.AmbushSet  = true;
                s.AmbushAxis = amb.Axis;
                s.AmbushAmmo = amb.Ammo;
            }

            if (def.BreachedPlates != null)
                foreach (var plate in def.BreachedPlates)
                    s.BreachedPlatesMask |= 1 << (int)plate;

            return s;
        }

        /// <summary>
        /// Flags every authored terrain feature the spike does not actually resolve. Each entry names the
        /// hexes and says what the sim WILL do instead, so the gap is a known substitution rather than a
        /// silent no-op.
        /// </summary>
        private static void ReportUnsimulated(
            MapDefinition map,
            HashSet<HexCoord> cells,
            Dictionary<HexCoord, FoundationType> foundation,
            Dictionary<HexCoord, CoverCell> cover,
            List<string> warnings)
        {
            var byType = new Dictionary<CoverType, List<HexCoord>>();
            foreach (var kv in cover)
            {
                if (!byType.TryGetValue(kv.Value.Type, out var list))
                    byType[kv.Value.Type] = list = new List<HexCoord>();
                list.Add(kv.Key);
            }

            void Note(CoverType type, string what)
            {
                if (byType.TryGetValue(type, out var list) && list.Count > 0)
                    warnings.Add($"{type} x{list.Count} ({Sample(list)}): {what}");
            }

            Note(CoverType.Trench,
                 "the +1 ArmorRank gate, hull-lock, 3-direction turret arc and directional entry are NOT simulated. " +
                 "Occupants fight as if in the open; the hex costs and blocks nothing.");
            Note(CoverType.BurningForest,
                 "blocks LOS, but the fire does NOT spread, does NOT burn down to Ash, and does NOT apply the Fire " +
                 "status to a unit ending its turn there.");
            Note(CoverType.Smoke,
                 "blocks LOS, but never dissipates — it will still be there on the last round.");
            Note(CoverType.Building,
                 "blocks LOS and stops ricochets and pass-through rounds. Deferred post-MVP cover: it cannot be " +
                 "destroyed, so do not author content that depends on blowing it open.");
            Note(CoverType.AntiTankDitch,
                 "impassable by movement, and a push into one is folded into the wall-pin case. The canon " +
                 "stuck-for-2-turns rule is NOT simulated.");

            foreach (var obj in map.Objects)
                warnings.Add($"{obj.Kind} at {obj.At}: NOT simulated — no flood front, and the object cannot be destroyed.");

            // Roads are simulated as plain 1-MP ground; see the UNRESOLVED note in VsConfig.
            var roads = new List<HexCoord>();
            foreach (var kv in foundation) if (kv.Value == FoundationType.Road) roads.Add(kv.Key);
            if (map.DefaultFoundation == FoundationType.Road)
                warnings.Add("default_foundation is Road: the Light's '+1 extra MP on Road' bonus is NOT applied " +
                             "(terrain.md is ambiguous — see the UNRESOLVED note in VsConfig). Roads cost 1 for every class.");
            else if (roads.Count > 0)
                warnings.Add($"Road x{roads.Count} ({Sample(roads)}): the Light's '+1 extra MP on Road' bonus is NOT " +
                             "applied (terrain.md is ambiguous — see the UNRESOLVED note in VsConfig). Costs 1 for every class.");

            // A board with no passable ground at all is not an error the unit checks would catch if the
            // scenario happens to be empty of units, so say it here.
            bool anyPassable = false;
            foreach (var c in cells)
            {
                var f = foundation.TryGetValue(c, out var ff) ? ff : map.DefaultFoundation;
                if (f != FoundationType.DeepWater) { anyPassable = true; break; }
            }
            if (!anyPassable) warnings.Add("no hex on this map is passable — every foundation is Deep water.");
        }

        private static void CheckDeployZone(MapDefinition map, ScenarioUnit def, int index, HexCoord pos, List<string> warnings)
        {
            string team = def.Team.ToString();
            if (!map.DeployZones.TryGetValue(team, out var zone) || zone.Count == 0)
                return; // no zone authored for this side — placement is free

            foreach (string key in zone)
                if (HexKey.TryParse(key, out var z) && z == pos) return;

            warnings.Add($"units[{index}] ({def.Class} {def.Team}) at {def.At} is outside the '{team}' deploy zone.");
        }

        /// <summary>Renders at most three coordinates, so a 40-hex forest does not produce a 40-item warning.</summary>
        private static string Sample(List<HexCoord> hexes)
        {
            var parts = new List<string>();
            for (int i = 0; i < hexes.Count && i < 3; i++) parts.Add(HexKey.Format(hexes[i]));
            if (hexes.Count > 3) parts.Add("...");
            return string.Join(" ", parts);
        }

        /// <summary>A fresh seed for an unpinned scenario. Deliberately the ONLY nondeterminism in the
        /// pipeline, and it is reported back so any run can be re-pinned.</summary>
        private static ulong FreshSeed()
        {
            Span<byte> bytes = stackalloc byte[8];
            System.Security.Cryptography.RandomNumberGenerator.Fill(bytes);
            return BitConverter.ToUInt64(bytes);
        }

        private static ScenarioBuildResult Fail(List<string> errors, List<string> warnings)
        {
            var r = new ScenarioBuildResult();
            r.Errors.AddRange(errors);
            r.Warnings.AddRange(warnings);
            return r;
        }
    }
}
