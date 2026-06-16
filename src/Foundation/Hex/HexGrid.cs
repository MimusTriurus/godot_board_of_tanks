// VERTICAL SLICE - NOT FOR PRODUCTION (hex math functions extracted here ARE production-quality
// Foundation code — they will be kept; the VS is validating that these operations are sufficient)
// Validation Question: Does axis-locked deterministic combat + AI beam search fit the design?
// Date: 2026-06-01

using System;
using System.Collections.Generic;

namespace IronHex.Foundation
{
    /// <summary>
    /// Static utility class for cube-coordinate hex grid operations.
    /// All operations are pure math — no Godot API, no allocations on hot paths.
    /// Coordinate system: flat-top hexagons, cube coords (q, r, s) with q+r+s=0.
    /// </summary>
    public static class HexGrid
    {
        // ── 6 canonical direction vectors (flat-top, cube coords) ─────────────────
        // Axis 0 = East, 1 = SE, 2 = SW, 3 = West, 4 = NW, 5 = NE
        private static readonly HexCoord[] Directions = new HexCoord[6]
        {
            new HexCoord( 1,  0, -1), // 0 East
            new HexCoord( 0,  1, -1), // 1 SE
            new HexCoord(-1,  1,  0), // 2 SW
            new HexCoord(-1,  0,  1), // 3 West
            new HexCoord( 0, -1,  1), // 4 NW
            new HexCoord( 1, -1,  0), // 5 NE
        };

        /// <summary>Wraps an axis index into 0–5 (handles negatives). NOTE: must be % 6, not &amp; 5 —
        /// a bitmask only works for 2ⁿ−1 and would corrupt axes 2 (SW) and 3 (W).</summary>
        private static int WrapAxis(int axis) => ((axis % 6) + 6) % 6;

        /// <summary>Returns the direction vector for the given axis (0–5).</summary>
        public static HexCoord Direction(int axis) => Directions[WrapAxis(axis)];

        /// <summary>Returns the hex adjacent to <paramref name="c"/> in the given axis direction.</summary>
        public static HexCoord Neighbor(HexCoord c, int axis) => c + Directions[WrapAxis(axis)];

        /// <summary>Manhattan hex distance (cube-coordinate chebyshev).</summary>
        public static int Distance(HexCoord a, HexCoord b)
        {
            int dq = a.Q - b.Q, dr = a.R - b.R, ds = a.S - b.S;
            return (Math.Abs(dq) + Math.Abs(dr) + Math.Abs(ds)) / 2;
        }

        /// <summary>
        /// Returns the fire axis (0–5) if <paramref name="to"/> lies on an axis ray
        /// from <paramref name="from"/>, or <c>null</c> if they are not collinear on a hex axis.
        /// The returned axis is the direction FROM <paramref name="from"/> TOWARD <paramref name="to"/>.
        /// </summary>
        public static int? AxisBetween(HexCoord from, HexCoord to)
        {
            int dq = to.Q - from.Q;
            int dr = to.R - from.R;
            int ds = to.S - from.S;
            if (dq == 0 && dr == 0) return null; // same cell

            for (int i = 0; i < 6; i++)
            {
                HexCoord d = Directions[i];
                // delta must be a positive multiple k of d (k > 0 = same direction)
                int k;
                if (d.Q != 0)      k = dq / d.Q;
                else if (d.R != 0) k = dr / d.R;
                else               k = ds / d.S;
                if (k <= 0) continue;
                if (dq == k * d.Q && dr == k * d.R && ds == k * d.S) return i;
            }
            return null;
        }

        /// <summary>
        /// Determines which armor face of a unit facing <paramref name="targetFacing"/> is struck
        /// when attacked along <paramref name="attackAxis"/> (axis from attacker toward target).
        /// </summary>
        /// <returns>
        /// 0 = Front, 1 = Side, 2 = Rear.
        /// (Roof = 3, reserved for SPG/high-ground — not computed here.)
        /// </returns>
        public static int ArmorFace(int attackAxis, int targetFacing)
        {
            // The shot arrives from attackAxis direction.
            // The face it strikes is the one pointing *toward* the attacker,
            // i.e., opposite to the attack direction: (attackAxis + 3) % 6.
            int hitFaceDir = (attackAxis + 3) % 6;
            // How far is that face from the front (targetFacing)?
            int diff = (hitFaceDir - targetFacing + 6) % 6;
            return diff switch
            {
                0         => 0, // Front
                1 or 5    => 1, // Side
                2 or 4    => 1, // Side (oblique rear — treated as Side for VS)
                3         => 2, // Rear
                _         => 1,
            };
        }

        /// <summary>
        /// Determines which physical armor PLATE is struck — a finer split than <see cref="ArmorFace"/>:
        /// the two flanks are distinct (Left vs Right) so localized damage STATE (breach, repeated-face)
        /// does not bleed across to the opposite, intact flank (CD-COMBAT-BREACH-LOCALITY).
        /// The penetration-gate face tier stays 3-way (<see cref="ArmorFace"/>); this is for state tracking only.
        /// </summary>
        /// <returns>0 = Front, 1 = Left, 2 = Right, 3 = Rear.</returns>
        public static int ArmorPlate(int attackAxis, int targetFacing)
        {
            int hitFaceDir = (attackAxis + 3) % 6;
            int diff = (hitFaceDir - targetFacing + 6) % 6;
            return diff switch
            {
                0      => 0, // Front
                1 or 2 => 1, // Left  flank (incl. left oblique-rear)
                3      => 3, // Rear
                4 or 5 => 2, // Right flank (incl. right oblique-rear)
                _      => 1,
            };
        }

        /// <summary>
        /// Computes the axis (0–5) a deflected AP round travels along after ricocheting off a tank
        /// (CD-COMBAT-RICOCHET, GDD §3.4). The incoming travel direction is mirrored across the
        /// target's HULL FACING line (the hull's longitudinal axis), modelling the round skidding
        /// along the angled side plate:
        /// <code>reflected = 2·targetFacing − incomingAxis   (mod 6)</code>
        /// A side/oblique hit deflects the round forward-and-to-one-side (toward the slope) so it can
        /// reach a tank off the original fire axis — the corner-bounce. A hit aligned with the facing
        /// line (head-on front / dead-rear) skips straight onward along the incoming axis.
        /// <para>
        /// Example: a West-bound round (axis 3) striking a tank facing SE (axis 1) reflects to
        /// <c>(2·1 − 3) mod 6 = 5</c> (NE).
        /// </para>
        /// <para>
        /// NOTE — this is a deliberate game-rule simplification, not rigorous physics: true per-face
        /// specular reflection off a hex-occupying tank degenerates to "straight back" (the entry-face
        /// normal is always antiparallel to travel), and VS walls carry no orientation. The facing-mirror
        /// gives a deterministic, facing-dependent deflection suitable for the prototype.
        /// </para>
        /// <para>
        /// REGRESSION: an earlier body <c>(2·((a+3)%6) − a + 12) % 6</c> algebraically collapses to
        /// <c>a</c> (a no-op that ignored facing); a later <c>… + 3</c> variant mirrored to the WRONG
        /// side (deflecting a side-struck round backward instead of skidding it forward). The formula
        /// below is the plain line-mirror across the facing axis.
        /// </para>
        /// </summary>
        public static int ReflectAxis(int incomingAxis, int targetFacing)
            => WrapAxis(2 * targetFacing - incomingAxis);

        /// <summary>
        /// Returns all hexes in a ring at exact <paramref name="radius"/> from <paramref name="center"/>.
        /// </summary>
        public static IReadOnlyList<HexCoord> Ring(HexCoord center, int radius)
        {
            if (radius <= 0) return Array.Empty<HexCoord>();
            var result = new List<HexCoord>(6 * radius);
            // Start from the hex in direction 4 (NW) at distance radius from center, then walk the
            // six sides. Each side i is traversed by stepping in direction i (canonical cube-ring
            // walk). NOTE: the step axis is i, NOT (i+2)%6 — the latter walks off the ring and emits
            // cells at the wrong radius (e.g. Ring(c,1) leaking a distance-2 hex).
            HexCoord h = center + new HexCoord(Directions[4].Q * radius,
                                               Directions[4].R * radius,
                                               Directions[4].S * radius);
            for (int i = 0; i < 6; i++)
            {
                for (int j = 0; j < radius; j++)
                {
                    result.Add(h);
                    h = Neighbor(h, i);
                }
            }
            return result;
        }

        /// <summary>
        /// Returns all hexes within <paramref name="radius"/> of <paramref name="center"/>,
        /// inclusive of center.
        /// </summary>
        public static IReadOnlyList<HexCoord> Disk(HexCoord center, int radius)
        {
            var result = new List<HexCoord>();
            for (int q = -radius; q <= radius; q++)
            {
                int r1 = Math.Max(-radius, -q - radius);
                int r2 = Math.Min(radius, -q + radius);
                for (int r = r1; r <= r2; r++)
                {
                    result.Add(new HexCoord(center.Q + q, center.R + r, center.S - q - r));
                }
            }
            return result;
        }

        /// <summary>
        /// Returns all hexes on the line from <paramref name="a"/> to <paramref name="b"/>
        /// using linear interpolation rounding — does NOT require an axis-aligned line.
        /// For axis-aligned fire rays, use AxisBetween + explicit hex stepping instead.
        /// </summary>
        public static IReadOnlyList<HexCoord> Line(HexCoord a, HexCoord b)
        {
            int n = Distance(a, b);
            if (n == 0) return new[] { a };
            var result = new List<HexCoord>(n + 1);
            for (int i = 0; i <= n; i++)
            {
                double t = (double)i / n;
                double fq = a.Q + (b.Q - a.Q) * t + 1e-6;
                double fr = a.R + (b.R - a.R) * t + 1e-6;
                double fs = a.S + (b.S - a.S) * t - 2e-6;
                result.Add(RoundCube(fq, fr, fs));
            }
            return result;
        }

        private static HexCoord RoundCube(double fq, double fr, double fs)
        {
            int q = (int)Math.Round(fq);
            int r = (int)Math.Round(fr);
            int s = (int)Math.Round(fs);
            double dq = Math.Abs(q - fq);
            double dr = Math.Abs(r - fr);
            double ds = Math.Abs(s - fs);
            if (dq > dr && dq > ds) q = -r - s;
            else if (dr > ds)       r = -q - s;
            else                    s = -q - r;
            return new HexCoord(q, r, s);
        }
    }
}
