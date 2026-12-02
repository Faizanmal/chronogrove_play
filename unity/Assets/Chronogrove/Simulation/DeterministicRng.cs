using System;

namespace Chronogrove.Simulation
{
    /// <summary>
    /// Deterministic Mulberry32 PRNG using exact unsigned 32-bit wraparound arithmetic.
    /// Intentional uint32 wraparound is strictly isolated to this type.
    /// </summary>
    public struct DeterministicRng
    {
        public uint State { get; private set; }

        public DeterministicRng(uint seed)
        {
            State = seed;
        }

        public DeterministicRng Clone() => new DeterministicRng(State);

        public uint NextUInt32()
        {
            State = unchecked(State + 0x6D2B79F5u);
            uint t = State;
            t = unchecked((t ^ (t >> 15)) * (t | 1u));
            t ^= unchecked(t + unchecked((t ^ (t >> 7)) * (t | 61u)));
            return t ^ (t >> 14);
        }

        public int NextInt(int maxExclusive)
        {
            if (maxExclusive <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(maxExclusive), $"maxExclusive must be > 0, received {maxExclusive}");
            }
            uint raw = NextUInt32();
            if (maxExclusive == 1)
            {
                return 0;
            }
            return (int)(raw % (uint)maxExclusive);
        }
    }
}
