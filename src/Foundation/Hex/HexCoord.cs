// Production-quality Foundation type (not VS-only — ships to production)
// ADR-0001: HexCoord is the sole type for hex positions in IronHex.
// Date: 2026-06-01

using System;

namespace IronHex.Foundation
{
    /// <summary>
    /// Immutable cube-coordinate hex position. Enforces q+r+s=0 invariant at construction.
    /// Flat-top hexagon orientation; 12-byte stack-allocated struct — GC-free for temporaries.
    /// This is the ONLY permitted hex position type in the simulation (ADR-0001).
    /// </summary>
    public readonly record struct HexCoord
    {
        /// <summary>Q axis (East–West).</summary>
        public int Q { get; }
        /// <summary>R axis (SE–NW).</summary>
        public int R { get; }
        /// <summary>S axis (SW–NE). Always equals −Q−R.</summary>
        public int S { get; }

        /// <summary>Constructs a HexCoord. Throws if q+r+s ≠ 0.</summary>
        public HexCoord(int q, int r, int s)
        {
            if (q + r + s != 0)
                throw new ArgumentException($"Cube-coordinate invariant violated: q+r+s = {q+r+s}, must be 0.");
            Q = q; R = r; S = s;
        }

        /// <summary>Convenient two-argument constructor — computes s = −q−r.</summary>
        public HexCoord(int q, int r) : this(q, r, -q - r) { }

        /// <summary>Origin (0,0,0).</summary>
        public static readonly HexCoord Zero = new(0, 0, 0);

        // ── Arithmetic operators ──────────────────────────────────────────────
        /// <inheritdoc cref="HexCoord"/>
        public static HexCoord operator +(HexCoord a, HexCoord b) => new(a.Q + b.Q, a.R + b.R, a.S + b.S);
        /// <inheritdoc cref="HexCoord"/>
        public static HexCoord operator -(HexCoord a, HexCoord b) => new(a.Q - b.Q, a.R - b.R, a.S - b.S);
        /// <inheritdoc cref="HexCoord"/>
        public static HexCoord operator *(HexCoord a, int k)      => new(a.Q * k,   a.R * k,   a.S * k);
        /// <inheritdoc cref="HexCoord"/>
        public static HexCoord operator *(int k, HexCoord a)      => a * k;

        // ── Comparison ────────────────────────────────────────────────────────
        /// <summary>
        /// Natural order for deterministic iteration: Q ascending, then R ascending.
        /// Used by TerrainBoard and TurnOrchestrator to guarantee ordered traversal.
        /// </summary>
        public int CompareTo(HexCoord other)
        {
            int cq = Q.CompareTo(other.Q);
            return cq != 0 ? cq : R.CompareTo(other.R);
        }

        /// <inheritdoc/>
        public override string ToString() => $"({Q},{R},{S})";
    }
}
