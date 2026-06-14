using GdUnit4;
using IronHex.Foundation;
using static GdUnit4.Assertions;

namespace IronHex.Tests.Unit.Foundation
{
    /// <summary>
    /// Determinism guarantees for <see cref="Pcg32"/> — the simulation's only RNG (ADR-0002).
    /// Replay determinism (a re-seeded generator reproducing an earlier stream exactly) is the
    /// central correctness property the whole deterministic-simulation pillar rests on.
    /// </summary>
    [TestSuite]
    public class Pcg32DeterminismTest
    {
        private const ulong Seed = 0xDEADBEEFUL;
        private const ulong Stream = 42UL;

        private static uint[] DrawSequence(Pcg32 rng, int count)
        {
            var values = new uint[count];
            for (int i = 0; i < count; i++)
            {
                values[i] = rng.NextUInt();
            }

            return values;
        }

        [TestCase]
        public void Test_SameSeed_ProducesIdenticalSequence()
        {
            var a = new Pcg32(Seed, Stream);
            var b = new Pcg32(Seed, Stream);

            AssertArray(DrawSequence(a, 64)).IsEqual(DrawSequence(b, 64));
        }

        [TestCase]
        public void Test_SameSeed_ProducesIdenticalD6Sequence()
        {
            var a = new Pcg32(Seed, Stream);
            var b = new Pcg32(Seed, Stream);

            var seqA = new int[100];
            var seqB = new int[100];
            for (int i = 0; i < 100; i++)
            {
                seqA[i] = a.RollD6();
                seqB[i] = b.RollD6();
            }

            AssertArray(seqA).IsEqual(seqB);
        }

        [TestCase]
        public void Test_ReseededGenerator_ReproducesSequence_ReplayDeterminism()
        {
            // Arrange: capture an original stream.
            var original = new Pcg32(Seed, Stream);
            uint[] firstRun = DrawSequence(original, 32);

            // Act: reconstruct a fresh generator from the identical seed (a "replay").
            var replay = new Pcg32(Seed, Stream);
            uint[] secondRun = DrawSequence(replay, 32);

            // Assert: byte-identical — the replay-determinism contract.
            AssertArray(secondRun).IsEqual(firstRun);
        }

        [TestCase]
        public void Test_DifferentSeed_ProducesDifferentSequence()
        {
            var a = new Pcg32(Seed, Stream);
            var b = new Pcg32(Seed + 1UL, Stream);

            AssertArray(DrawSequence(a, 32)).IsNotEqual(DrawSequence(b, 32));
        }

        [TestCase]
        public void Test_DifferentStream_ProducesDifferentSequence()
        {
            var a = new Pcg32(Seed, Stream);
            var b = new Pcg32(Seed, Stream + 1UL);

            AssertArray(DrawSequence(a, 32)).IsNotEqual(DrawSequence(b, 32));
        }

        [TestCase]
        public void Test_RollD6_StaysWithinInclusiveRange()
        {
            var rng = new Pcg32(Seed, Stream);
            for (int i = 0; i < 1000; i++)
            {
                AssertInt(rng.RollD6()).IsBetween(1, 6);
            }
        }

        [TestCase]
        public void Test_NextUIntBounded_NeverReachesMax()
        {
            var rng = new Pcg32(Seed, Stream);
            for (int i = 0; i < 1000; i++)
            {
                AssertThat(rng.NextUInt(10U) < 10U).IsTrue();
            }
        }
    }
}
