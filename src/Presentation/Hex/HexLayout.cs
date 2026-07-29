using Godot;
using IronHex.Foundation;

namespace IronHex.Presentation.Hex
{
    /// <summary>
    /// Flat-top hex ↔ pixel conversion. Lives in Presentation only (ADR-0001): the
    /// simulation never knows about pixels.
    /// </summary>
    /// <remarks>
    /// Flat-top layout means neighbours sit due north/south plus four diagonals at
    /// ±30° from horizontal, so the six <see cref="HexGrid"/> axes land on screen
    /// angles 30° + 60°·k. That is exactly the direction set the ported unit atlases
    /// were drawn for — 12 body frames every 30°, 6 turret frames every 60°.
    /// </remarks>
    public sealed class HexLayout
    {
        private static readonly float Sqrt3 = Mathf.Sqrt(3f);

        /// <summary>Creates a layout with the given hex circumradius (centre → corner) and board origin.</summary>
        /// <param name="size">Distance from a hex centre to a corner, in pixels.</param>
        /// <param name="origin">Pixel position of <see cref="HexCoord.Zero"/>.</param>
        public HexLayout(float size, Vector2 origin = default)
        {
            Size = size;
            Origin = origin;
        }

        /// <summary>Hex circumradius in pixels (centre → corner). Hex width = 2·Size.</summary>
        public float Size { get; }

        /// <summary>Pixel position of <see cref="HexCoord.Zero"/>.</summary>
        public Vector2 Origin { get; }

        /// <summary>Hex width in pixels (corner to corner, horizontal).</summary>
        public float Width => 2f * Size;

        /// <summary>Hex height in pixels (flat edge to flat edge, vertical).</summary>
        public float Height => Sqrt3 * Size;

        /// <summary>Centre of <paramref name="hex"/> in pixels.</summary>
        public Vector2 ToPixel(HexCoord hex) => Origin + new Vector2(
            Size * 1.5f * hex.Q,
            Height * (hex.R + hex.Q * 0.5f));

        /// <summary>Nearest hex to a pixel position.</summary>
        public HexCoord FromPixel(Vector2 pixel)
        {
            var p = pixel - Origin;
            var q = 2f / 3f * p.X / Size;
            var r = (-p.X / 3f + Sqrt3 / 3f * p.Y) / Size;
            return CubeRound(q, r, -q - r);
        }

        /// <summary>
        /// The six corners of <paramref name="hex"/> in pixels, starting at the
        /// east vertex and going clockwise on screen.
        /// </summary>
        public Vector2[] Corners(HexCoord hex)
        {
            var centre = ToPixel(hex);
            var corners = new Vector2[6];
            for (var i = 0; i < 6; i++)
            {
                var angle = Mathf.DegToRad(60f * i);
                corners[i] = centre + new Vector2(Size * Mathf.Cos(angle), Size * Mathf.Sin(angle));
            }
            return corners;
        }

        /// <summary>
        /// Screen-space direction (unit vector) of hex axis <paramref name="axis"/> (0–5),
        /// derived from the layout so it stays correct if the layout ever changes.
        /// </summary>
        public Vector2 AxisDirection(int axis) =>
            (ToPixel(HexGrid.Neighbor(HexCoord.Zero, axis)) - ToPixel(HexCoord.Zero)).Normalized();

        private static HexCoord CubeRound(float q, float r, float s)
        {
            var rq = Mathf.RoundToInt(q);
            var rr = Mathf.RoundToInt(r);
            var rs = Mathf.RoundToInt(s);

            var dq = Mathf.Abs(rq - q);
            var dr = Mathf.Abs(rr - r);
            var ds = Mathf.Abs(rs - s);

            // Re-derive whichever component drifted most so q + r + s == 0 holds.
            if (dq > dr && dq > ds)
                rq = -rr - rs;
            else if (dr > ds)
                rr = -rq - rs;
            else
                rs = -rq - rr;

            return new HexCoord(rq, rr, rs);
        }
    }
}
