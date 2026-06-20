// VERTICAL SLICE - NOT FOR PRODUCTION
// Mechanic test-bench catalogue. Each Scenario is a scripted board that isolates one mechanic so it
// can be eyeballed live in BattleScene (and re-run headlessly). Switch with number keys 0-9; R restarts.
// Date: 2026-06-18

using System;
using System.Collections.Generic;
using IronHex.Foundation;

namespace IronHex.VS.Core
{
    /// <summary>One scripted test board: a named setup that isolates a mechanic for live feel-testing.</summary>
    public sealed class Scenario
    {
        public string Name { get; init; } = "";
        /// <summary>One line shown on load: what to do + what should happen.</summary>
        public string Hypothesis { get; init; } = "";
        public int BoardRadius { get; init; } = 3;
        public HexCoord[] LosBlockers { get; init; } = Array.Empty<HexCoord>();
        /// <summary>Pinned seed → fully reproducible (combat is deterministic; only AI errors use RNG).
        /// null = a fresh random seed each load (free-play sandbox).</summary>
        public ulong? FixedSeed { get; init; }
        /// <summary>Static test bench: enemies never act (frozen on their facings), the player has infinite
        /// AP, and the board loops forever (no rounds / no victory). Lets you fire many shot variants and
        /// reposition freely; R reloads a fresh copy. False = the real turn-based game (scenario 0).</summary>
        public bool Sandbox { get; init; }
        /// <summary>Factory — returns a FRESH unit array each load (structs, so no shared mutation).</summary>
        public Func<TankState[]> BuildUnits { get; init; } = () => Array.Empty<TankState>();
    }

    /// <summary>The bench catalogue. Index 0 is the random sandbox; 1+ are scripted single-mechanic boards.</summary>
    public static class ScenarioCatalog
    {
        // Axis indices (flat-top): 0=E, 1=SE, 2=SW, 3=W, 4=NW, 5=NE.
        private const int E = 0, SE = 1, SW = 2, W = 3, NW = 4, NE = 5;
        // Face selector for FaceFacing().
        private const int Front = 0, Side = 1, Rear = 2;

        /// <summary>Steps <paramref name="n"/> hexes along an axis from <paramref name="c"/> (collinearity-safe).</summary>
        private static HexCoord Step(HexCoord c, int axis, int n)
        {
            for (int i = 0; i < n; i++) c = HexGrid.Neighbor(c, axis);
            return c;
        }

        /// <summary>The facing a target must have to present <paramref name="face"/> to a shot arriving along
        /// <paramref name="axis"/>. Front = face toward the shooter; Rear = facing along the travel direction.</summary>
        private static int FaceFacing(int axis, int face) => face switch
        {
            Front => (axis + 3) % 6, // front plate toward the attacker
            Rear  => axis,           // hull points the way the round travels → rear toward attacker
            _     => (axis + 4) % 6, // an oblique side
        };

        /// <summary>Terse tank factory. ap = -1 → full AP (default). hp = null → full HP; pass
        /// VsConfig.HpDisabled for a knocked-out (capturable) unit. breach = breached-plate bitmask.
        /// In Sandbox scenarios enemies are frozen by the bench, not by AP.</summary>
        private static TankState Mk(int id, TankClass cls, Team team, HexCoord pos, int facing,
                                    int? hp = null, int ammo = -1, int ap = -1, int breach = 0)
            => new()
            {
                Id = id, Class = cls, Team = team, Position = pos, Facing = facing,
                Hp          = hp   ?? VsConfig.MaxHp[(int)cls],
                ApRemaining = ap   < 0 ? VsConfig.MaxAp[(int)cls] : ap,
                AmmoAp      = ammo < 0 ? VsConfig.AmmoCarryAp : ammo,
                BreachedPlatesMask = breach,
            };

        public static readonly IReadOnlyList<Scenario> All = new[]
        {
            // ── 0 — Free play (the original sandbox) ──────────────────────────────
            new Scenario
            {
                Name        = "Free play 3v3",
                Hypothesis  = "Open symmetric brawl vs live AI, random seed. No script — just play.",
                BoardRadius = 3,
                LosBlockers = new[] { new HexCoord(0, 3, -3) },
                FixedSeed   = null,
                BuildUnits  = () => new[]
                {
                    Mk(0, TankClass.Light,  Team.Player, new HexCoord(0, -1,  1), 4),
                    Mk(1, TankClass.Medium, Team.Player, new HexCoord(0,  2, -2), 4),
                    Mk(2, TankClass.Heavy,  Team.Player, new HexCoord(2,  1, -3), 4),
                    Mk(3, TankClass.Light,  Team.AI,     new HexCoord(2, -3,  1), 1),
                    Mk(4, TankClass.Medium, Team.AI,     new HexCoord(0, -3,  3), 5),
                    Mk(5, TankClass.Heavy,  Team.AI,     new HexCoord(-2,-1,  3), 3),
                },
            },

            // ── 1 — Firing range: the Heavy gun across the RPS staircase ──────────
            // Player Heavy at centre; 6 inert dummies on the 6 spokes (dist 3), each a chosen class+face.
            // Hover any dummy to read pen/ricochet + damage band from the preview (free, no turn spent).
            new Scenario
            {
                Name        = "Firing range (Heavy gun)",
                Hypothesis  = "Hover each dummy to read the matrix: E=L front(+1) · SE=M side(+1) · SW=H front(RICOCHET) · W=H side(0) · NW=M rear(+2) · NE=L rear(detonates).",
                BoardRadius = 4,
                FixedSeed   = 0xF1_1E_0000_0001UL,
                Sandbox     = true,
                BuildUnits  = () =>
                {
                    var c = HexCoord.Zero;
                    return new[]
                    {
                        Mk(0, TankClass.Heavy,  Team.Player, c, E),
                        Mk(1, TankClass.Light,  Team.AI, Step(c, E,  3), FaceFacing(E,  Front)),
                        Mk(2, TankClass.Medium, Team.AI, Step(c, SE, 3), FaceFacing(SE, Side)),
                        Mk(3, TankClass.Heavy,  Team.AI, Step(c, SW, 3), FaceFacing(SW, Front)),
                        Mk(4, TankClass.Heavy,  Team.AI, Step(c, W,  3), FaceFacing(W,  Side)),
                        Mk(5, TankClass.Medium, Team.AI, Step(c, NW, 3), FaceFacing(NW, Rear)),
                        Mk(6, TankClass.Light,  Team.AI, Step(c, NE, 3), FaceFacing(NE, Rear)),
                    };
                },
            },

            // ── 2 — Over-penetration corridors (CD-COMBAT-OVERPEN) ────────────────
            // Three parallel east corridors, one player Heavy each, fired on turn 1:
            //  A: skewer — Heavy → live Light → it DETONATES and the shell still punches the Light behind it.
            //  B: exit plate — Heavy rear-kills an INTACT Medium but does NOT pass through (thick front lodges it).
            //  C: breach unlocks — same Medium with its FRONT (exit) plate pre-breached → shell passes (spent, carries 0).
            new Scenario
            {
                Name        = "Over-penetration corridors",
                Hypothesis  = "Fire Heavies #0/#3/#6 east: A=skewer thru Light (it detonates AND round continues) · B=intact Medium STOPS the round · C=breached-front Medium lets it pass (spent).",
                BoardRadius = 7,
                FixedSeed   = 0x09E2_0000_0002UL,
                Sandbox     = true,
                // NOTE: Id MUST equal array index — the sim (e.g. DetonateChain) keys units by index.
                BuildUnits  = () =>
                {
                    var hA = Step(HexCoord.Zero, W, 5);
                    var hB = Step(hA, SE, 3);
                    var hC = Step(hB, SE, 3);
                    return new[]
                    {
                        // A — skewer (shooter #0)
                        Mk(0, TankClass.Heavy, Team.Player, hA, E),
                        Mk(1, TankClass.Light, Team.AI, Step(hA, E, 3), FaceFacing(E, Front)),            // live rack → detonates
                        Mk(2, TankClass.Light, Team.AI, Step(hA, E, 5), FaceFacing(E, Side)),            // skewered (2 hexes back → clear of the #1 detonation splash)
                        // B — exit plate blocks an intact Medium (shooter #3)
                        Mk(3, TankClass.Heavy,  Team.Player, hB, E),
                        Mk(4, TankClass.Medium, Team.AI, Step(hB, E, 3), FaceFacing(E, Rear)),            // intact → stops the round
                        Mk(5, TankClass.Light,  Team.AI, Step(hB, E, 5), FaceFacing(E, Side)),            // stays safe (spaced out)
                        // C — breach opens the exit plate (shooter #6)
                        Mk(6, TankClass.Heavy,  Team.Player, hC, E),
                        Mk(7, TankClass.Medium, Team.AI, Step(hC, E, 3), FaceFacing(E, Rear),
                            breach: 1 << VsConfig.PlateFront),                                                   // exit plate pre-breached
                        Mk(8, TankClass.Light,  Team.AI, Step(hC, E, 5), FaceFacing(E, Side)),            // carried 0 → safe (spaced out)
                    };
                },
            },

            // ── 3 — Ricochet / corner bank-shot (CD-COMBAT-RICOCHET) ──────────────
            // The regression geometry: a Light fires WEST at a Heavy's flank → the round skids NE and
            // bank-shots a Light tucked off the firing axis.
            new Scenario
            {
                Name        = "Ricochet bank-shot",
                Hypothesis  = "Fire the Light (#0) WEST at the enemy Heavy's flank → the round ricochets NE and bank-shots the Light hiding off-axis (#2).",
                BoardRadius = 4,
                FixedSeed   = 0x21C0_0000_0003UL,
                Sandbox     = true,
                BuildUnits  = () => new[]
                {
                    Mk(0, TankClass.Light, Team.Player, new HexCoord(-1, -1, 2), 3),
                    Mk(1, TankClass.Heavy, Team.AI,     new HexCoord(-2, -1, 3), 1), // flank presented
                    Mk(2, TankClass.Light, Team.AI,     new HexCoord( 0, -3, 3), 1), // bank-shot victim (2 hexes NE — not adjacent to the Heavy)
                },
            },

            // ── 4 — Ammo detonation chain (CD-COMBAT-NO-CRIT §3.10) ───────────────
            // Fire the Heavy east into a low-HP enemy: it detonates and splashes the whole cluster
            // (ally included), chains through the Disabled live-rack Light into the tank beyond, but
            // STOPS at the Disabled empty-rack Light (firebreak).
            new Scenario
            {
                Name        = "Ammo detonation chain",
                Hypothesis  = "Fire the Heavy (#0) east at the 1-HP enemy → DETONATION: splashes all neighbours (your ally too), chains through the live Disabled Light, stops at the empty-rack Light.",
                BoardRadius = 5,
                FixedSeed   = 0xDE70_0000_0004UL,
                Sandbox     = true,
                BuildUnits  = () =>
                {
                    var t = HexCoord.Zero;
                    return new[]
                    {
                        Mk(0, TankClass.Heavy,  Team.Player, Step(t, W, 4), E),                         // shooter
                        Mk(1, TankClass.Heavy,  Team.AI, t, FaceFacing(E, Rear), hp: 1),          // detonator (live rack)
                        Mk(2, TankClass.Medium, Team.AI, Step(t, SE, 1), 0),                      // neighbour — takes splash
                        Mk(3, TankClass.Light,  Team.AI, Step(t, SW, 1), 0, hp: VsConfig.HpDisabled), // Disabled + live → CHAINS
                        Mk(4, TankClass.Light,  Team.AI, Step(t, NW, 1), 0, hp: VsConfig.HpDisabled, ammo: 0), // Disabled + EMPTY → firebreak
                        Mk(5, TankClass.Light,  Team.Player, Step(t, NE, 1), 0),                         // YOUR ally — not spared
                        Mk(6, TankClass.Medium, Team.AI, Step(Step(t, SW, 1), SW, 1), 0),         // only hit if #3 chains
                    };
                },
            },
        };
    }
}
