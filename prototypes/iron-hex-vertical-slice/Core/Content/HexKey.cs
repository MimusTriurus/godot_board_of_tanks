// VERTICAL SLICE - NOT FOR PRODUCTION
// Map/scenario content schema — hex coordinates as JSON object keys.
// Date: 2026-07-30

using System;
using System.Globalization;
using IronHex.Foundation;

namespace IronHex.VS.Core.Content
{
    /// <summary>
    /// Converts a <see cref="HexCoord"/> to and from the <c>"q,r"</c> string used as the KEY in the
    /// sparse foundation/cover dictionaries and as the position of a unit.
    ///
    /// Only q and r are stored: cube coordinates are constrained by q + r + s = 0, so s is derived.
    /// Writing it would create a second source of truth that a hand-edited file could contradict.
    /// </summary>
    public static class HexKey
    {
        /// <summary>Formats a coordinate as <c>"q,r"</c>. Always round-trips through <see cref="TryParse"/>.</summary>
        public static string Format(HexCoord c) => string.Create(
            CultureInfo.InvariantCulture, $"{c.Q},{c.R}");

        /// <summary>Parses <c>"q,r"</c>. Tolerates surrounding and inner whitespace; rejects everything else,
        /// including a three-component <c>"q,r,s"</c> (which would invite an inconsistent s).</summary>
        public static bool TryParse(string? key, out HexCoord coord)
        {
            coord = default;
            if (string.IsNullOrWhiteSpace(key)) return false;

            int comma = key.IndexOf(',');
            if (comma < 0) return false;
            if (key.IndexOf(',', comma + 1) >= 0) return false; // "q,r,s" — s must be derived, not stored

            var qSpan = key.AsSpan(0, comma).Trim();
            var rSpan = key.AsSpan(comma + 1).Trim();

            if (!int.TryParse(qSpan, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out int q)) return false;
            if (!int.TryParse(rSpan, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out int r)) return false;

            coord = new HexCoord(q, r);
            return true;
        }

        /// <summary>Parses or throws — for call sites that have already validated the document.</summary>
        public static HexCoord Parse(string key)
            => TryParse(key, out var c) ? c : throw new System.FormatException($"Not a 'q,r' hex key: '{key}'");
    }
}
