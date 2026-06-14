using System.Collections.Generic;
using GdUnit4;
using IronHex.Foundation;
using static GdUnit4.Assertions;

namespace IronHex.Tests.Unit.Foundation
{
    /// <summary>
    /// Correctness of <see cref="HexGrid.Neighbor"/> / <see cref="HexGrid.Direction"/> for all six axes.
    /// <para>
    /// REGRESSION: the original implementation indexed the direction table with <c>axis &amp; 5</c>
    /// (a bitmask) instead of <c>axis % 6</c>. A bitmask only wraps correctly for 2ⁿ−1, so axes
    /// 2 (SW) and 3 (W) collapsed onto 0 (E) and 1 (SE): <c>2&amp;5==0</c>, <c>3&amp;5==1</c>.
    /// Units could never move/look to the south-west or west. These tests would have caught it.
    /// </para>
    /// </summary>
    [TestSuite]
    public class HexGridNeighborTest
    {
        // Canonical flat-top cube direction vectors, axis 0..5 (E, SE, SW, W, NW, NE).
        private static readonly (int q, int r, int s)[] Expected =
        {
            ( 1,  0, -1), // 0 E
            ( 0,  1, -1), // 1 SE
            (-1,  1,  0), // 2 SW
            (-1,  0,  1), // 3 W
            ( 0, -1,  1), // 4 NW
            ( 1, -1,  0), // 5 NE
        };

        private static void AssertHex(HexCoord actual, int q, int r, int s)
        {
            AssertInt(actual.Q).IsEqual(q);
            AssertInt(actual.R).IsEqual(r);
            AssertInt(actual.S).IsEqual(s);
        }

        [TestCase]
        public void Test_Neighbor_AllSixAxes_AreDistinctCells()
        {
            // Arrange
            var center = HexCoord.Zero;

            // Act
            var neighbors = new HashSet<HexCoord>();
            for (int axis = 0; axis < 6; axis++)
            {
                neighbors.Add(HexGrid.Neighbor(center, axis));
            }

            // Assert — the bitmask bug collapsed 6 axes into 4 distinct cells.
            AssertInt(neighbors.Count).IsEqual(6);
        }

        [TestCase]
        public void Test_Direction_EachAxis_MatchesCanonicalVector()
        {
            for (int axis = 0; axis < 6; axis++)
            {
                // Act
                HexCoord d = HexGrid.Direction(axis);

                // Assert
                var (q, r, s) = Expected[axis];
                AssertHex(d, q, r, s);
            }
        }

        [TestCase]
        public void Test_Neighbor_WestAndSouthWest_FromOffsetCell_AreCorrect()
        {
            // Arrange — the exact cell from the bug report (a Light at (-2,2,0)).
            var origin = new HexCoord(-2, 2, 0);

            // Act
            HexCoord sw = HexGrid.Neighbor(origin, 2); // SW
            HexCoord w  = HexGrid.Neighbor(origin, 3); // W

            // Assert — these were unreachable before the fix (collapsed onto E/SE).
            AssertHex(sw, -3, 3, 0);
            AssertHex(w, -3, 2, 1);
        }

        [TestCase]
        public void Test_Neighbor_EveryAxis_IsDistanceOneFromCenter()
        {
            var center = HexCoord.Zero;
            for (int axis = 0; axis < 6; axis++)
            {
                AssertInt(HexGrid.Distance(center, HexGrid.Neighbor(center, axis))).IsEqual(1);
            }
        }

        [TestCase]
        public void Test_Direction_AxisIndex_WrapsModuloSix()
        {
            // -1 wraps to 5, 6 wraps to 0, 8 wraps to 2 — the cases a bitmask gets wrong.
            AssertHex(HexGrid.Direction(-1), Expected[5].q, Expected[5].r, Expected[5].s);
            AssertHex(HexGrid.Direction(6),  Expected[0].q, Expected[0].r, Expected[0].s);
            AssertHex(HexGrid.Direction(8),  Expected[2].q, Expected[2].r, Expected[2].s);
        }

        // ── Ring ────────────────────────────────────────────────────────────────
        // REGRESSION: the ring walk stepped Neighbor(h, (i+2)%6) instead of Neighbor(h, i), so it
        // wandered off the ring — Ring(c,1) dropped one true neighbour and leaked a distance-2 hex.
        // The cell COUNT stayed correct (6 / 12), so a count-only assertion never caught it; these
        // tests pin the actual cells (every cell at exactly `radius`, and all six neighbours present).

        [TestCase]
        public void Test_Ring_Radius1_IsExactlyTheSixNeighbours()
        {
            var center = HexCoord.Zero;

            // The six true neighbours.
            var expected = new HashSet<HexCoord>();
            for (int axis = 0; axis < 6; axis++)
                expected.Add(HexGrid.Neighbor(center, axis));

            var actual = new HashSet<HexCoord>(HexGrid.Ring(center, 1));

            AssertInt(actual.Count).IsEqual(6);
            AssertThat(actual.SetEquals(expected)).IsTrue(); // same cells, no distance-2 leak
        }

        [TestCase]
        public void Test_Ring_AllCells_AreAtExactRadius()
        {
            var center = new HexCoord(2, -1, -1); // off-origin centre
            foreach (int radius in new[] { 1, 2, 3 })
                foreach (HexCoord c in HexGrid.Ring(center, radius))
                    AssertInt(HexGrid.Distance(center, c)).IsEqual(radius);
        }

        [TestCase]
        public void Test_Ring_CellCount_IsSixTimesRadius()
        {
            var center = HexCoord.Zero;
            AssertInt(HexGrid.Ring(center, 1).Count).IsEqual(6);
            AssertInt(HexGrid.Ring(center, 2).Count).IsEqual(12);
            AssertInt(HexGrid.Ring(center, 3).Count).IsEqual(18);
        }

        // ── ReflectAxis (ricochet bounce, CD-COMBAT-RICOCHET) ─────────────────────
        // The bounce axis mirrors the incoming travel direction across the target's facing line:
        // reflected = (2*facing − incomingAxis) mod 6.
        // REGRESSION 1: an early body (2*((a+3)%6) − a + 12) % 6 collapsed algebraically to `a` (a
        // no-op that ignored facing). REGRESSION 2: a (… + 3) variant mirrored to the WRONG side,
        // deflecting a side-struck round backward instead of skidding it forward toward the slope.

        [TestCase]
        public void Test_ReflectAxis_MirrorsAcrossFacing_DependsOnFacing()
        {
            // Same incoming axis (0, East), different facings → different reflected axes.
            // A no-op implementation would return 0 for all of them.
            AssertInt(HexGrid.ReflectAxis(0, 2)).IsEqual(4); // oblique → deflects NW
            AssertInt(HexGrid.ReflectAxis(0, 4)).IsEqual(2); // oblique (mirror) → deflects SW
            AssertInt(HexGrid.ReflectAxis(0, 1)).IsEqual(2); // facing SE → SW
            AssertThat(HexGrid.ReflectAxis(0, 2) != 0).IsTrue(); // genuinely turned off the incoming axis
        }

        [TestCase]
        public void Test_ReflectAxis_WestRoundOffSEFacingTank_DeflectsNE()
        {
            // The exact geometry from the field report: a West-bound round (axis 3) striking a tank
            // facing SE (axis 1) must deflect NE (axis 5) — toward a tank one hex NE of the target.
            AssertInt(HexGrid.ReflectAxis(3, 1)).IsEqual(5);
        }

        [TestCase]
        public void Test_ReflectAxis_AlwaysReturnsValidAxis()
        {
            for (int a = 0; a < 6; a++)
                for (int f = 0; f < 6; f++)
                {
                    int ra = HexGrid.ReflectAxis(a, f);
                    AssertThat(ra >= 0 && ra < 6).IsTrue();
                }
        }
    }
}
