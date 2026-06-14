using System;

namespace IronHex.Foundation
{
    /// <summary>
    /// Deterministic, seedable pseudo-random number generator — the <b>only</b> source of
    /// randomness permitted in the Iron Hex simulation (ADR-0002). Implements the canonical
    /// PCG-XSH-RR 64/32 variant: 64-bit internal state advanced by a linear congruential step,
    /// output-permuted to a 32-bit result.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Forbidden alternatives: <c>System.Random</c> and any <c>System.Math</c>-based randomness are
    /// banned in the simulation core because they are not guaranteed reproducible across runtimes or
    /// platforms. Two <see cref="Pcg32"/> instances constructed with the same
    /// <c>(seed, sequence)</c> pair produce byte-identical output streams — the foundation of replay
    /// determinism and seed-based tests.
    /// </para>
    /// <para>This type is engine-independent (no Godot dependency) and not thread-safe.</para>
    /// </remarks>
    public sealed class Pcg32
    {
        private const ulong Multiplier = 6364136223846793005UL;

        private ulong _state;
        private ulong _increment; // stream selector; always odd (enforced at construction)

        /// <summary>
        /// Creates a generator seeded deterministically.
        /// </summary>
        /// <param name="seed">Seed value. The same seed (with the same <paramref name="sequence"/>)
        /// always yields the same output stream.</param>
        /// <param name="sequence">Stream selector. Distinct sequences produce distinct,
        /// non-overlapping streams from the same seed. Defaults to 0.</param>
        public Pcg32(ulong seed, ulong sequence = 0UL)
        {
            _state = 0UL;
            _increment = (sequence << 1) | 1UL; // force odd
            NextUInt();
            _state += seed;
            NextUInt();
        }

        /// <summary>
        /// Returns the next pseudo-random 32-bit unsigned integer and advances the state.
        /// </summary>
        public uint NextUInt()
        {
            ulong oldState = _state;
            _state = unchecked(oldState * Multiplier + _increment);

            // XSH-RR output permutation.
            uint xorShifted = (uint)(((oldState >> 18) ^ oldState) >> 27);
            int rot = (int)(oldState >> 59);
            return (xorShifted >> rot) | (xorShifted << ((-rot) & 31));
        }

        /// <summary>
        /// Returns a pseudo-random integer in the range <c>[0, maxExclusive)</c> with no modulo bias
        /// (uses rejection sampling, so the result is uniform).
        /// </summary>
        /// <param name="maxExclusive">Exclusive upper bound; must be greater than 0.</param>
        /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="maxExclusive"/> is 0.</exception>
        public uint NextUInt(uint maxExclusive)
        {
            if (maxExclusive == 0U)
            {
                throw new ArgumentOutOfRangeException(nameof(maxExclusive), "maxExclusive must be greater than 0.");
            }

            // Threshold discards the low end so the surviving range is an exact multiple of maxExclusive.
            uint threshold = (uint)((0x1_0000_0000UL - maxExclusive) % maxExclusive);
            while (true)
            {
                uint r = NextUInt();
                if (r >= threshold)
                {
                    return r % maxExclusive;
                }
            }
        }

        /// <summary>
        /// Returns a pseudo-random integer in the range <c>[minInclusive, maxExclusive)</c>.
        /// </summary>
        /// <param name="minInclusive">Inclusive lower bound.</param>
        /// <param name="maxExclusive">Exclusive upper bound; must be greater than <paramref name="minInclusive"/>.</param>
        /// <exception cref="ArgumentOutOfRangeException">Thrown when the range is empty or negative.</exception>
        public int NextInt(int minInclusive, int maxExclusive)
        {
            if (maxExclusive <= minInclusive)
            {
                throw new ArgumentOutOfRangeException(nameof(maxExclusive), "maxExclusive must be greater than minInclusive.");
            }

            uint span = (uint)((long)maxExclusive - minInclusive);
            return minInclusive + (int)NextUInt(span);
        }

        /// <summary>
        /// Rolls a six-sided die, returning a value in <c>[1, 6]</c>. The single RNG primitive used by
        /// the combat critical-hit table (ADR-0007).
        /// </summary>
        public int RollD6() => (int)NextUInt(6U) + 1;

        /// <summary>
        /// Creates an independent copy of this generator at its current state. The clone produces an
        /// identical future stream from this point — required by ADR-0008 for AI forward-projection
        /// sandbox states that must not advance the real game RNG stream.
        /// </summary>
        public Pcg32 Clone() => new Pcg32(_state, _increment, cloneDirect: true);

        // Direct-state constructor for Clone — does NOT run the two-step seed init.
        private Pcg32(ulong state, ulong increment, bool cloneDirect)
        {
            _state     = state;
            _increment = increment; // already odd from the original construction
        }
    }
}
