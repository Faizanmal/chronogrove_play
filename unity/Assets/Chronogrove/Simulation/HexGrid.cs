using System;
using System.Collections.Generic;

namespace Chronogrove.Simulation
{
    public enum HexDirection
    {
        East = 0,
        Southeast = 1,
        Southwest = 2,
        West = 3,
        Northwest = 4,
        Northeast = 5
    }

    public readonly struct HexCoord : IEquatable<HexCoord>, IComparable<HexCoord>
    {
        public int Q { get; }
        public int R { get; }
        public int S => -(Q + R);

        public HexCoord(int q, int r)
        {
            Q = q;
            R = r;
        }

        public static int Distance(HexCoord a, HexCoord b)
        {
            int dq = FixedPointMath.Abs(a.Q - b.Q);
            int dr = FixedPointMath.Abs(a.R - b.R);
            int ds = FixedPointMath.Abs(a.S - b.S);
            return (dq + dr + ds) / 2;
        }

        public int CompareTo(HexCoord other)
        {
            int rCmp = R.CompareTo(other.R);
            return rCmp != 0 ? rCmp : Q.CompareTo(other.Q);
        }

        public bool Equals(HexCoord other) => Q == other.Q && R == other.R;
        public override bool Equals(object obj) => obj is HexCoord other && Equals(other);
        public override int GetHashCode() => HashCode.Combine(Q, R);
        public static bool operator ==(HexCoord a, HexCoord b) => a.Equals(b);
        public static bool operator !=(HexCoord a, HexCoord b) => !a.Equals(b);
    }

    public sealed class HexGrid
    {
        public const int MIN_RADIUS = 1;
        public const int MAX_RADIUS = 5;

        private static readonly HexCoord[] DIRECTION_DELTAS =
        {
            new HexCoord(1, 0),   // 0: E
            new HexCoord(0, 1),   // 1: SE
            new HexCoord(-1, 1),  // 2: SW
            new HexCoord(-1, 0),  // 3: W
            new HexCoord(0, -1),  // 4: NW
            new HexCoord(1, -1)   // 5: NE
        };

        public int Radius { get; }
        public int CellCount { get; }
        private readonly HexCoord[] _coords;
        private readonly Dictionary<HexCoord, int> _coordToIndex;

        public HexGrid(int radius)
        {
            CellCount = CellCountForRadius(radius);
            Radius = radius;
            _coords = new HexCoord[CellCount];
            _coordToIndex = new Dictionary<HexCoord, int>(CellCount);

            int idx = 0;
            for (int r = -radius; r <= radius; r++)
            {
                int qMin = Math.Max(-radius, -r - radius);
                int qMax = Math.Min(radius, -r + radius);
                for (int q = qMin; q <= qMax; q++)
                {
                    var coord = new HexCoord(q, r);
                    _coords[idx] = coord;
                    _coordToIndex[coord] = idx;
                    idx++;
                }
            }
        }

        public static int CellCountForRadius(int radius)
        {
            if (radius < MIN_RADIUS || radius > MAX_RADIUS)
            {
                throw new ArgumentOutOfRangeException(nameof(radius), $"Board radius must be in [{MIN_RADIUS}, {MAX_RADIUS}]");
            }
            return 1 + 3 * radius * (radius + 1);
        }

        public static bool IsValidDirection(int dir) => dir >= 0 && dir <= 5;

        public static HexDirection OppositeDirection(HexDirection dir) => (HexDirection)(((int)dir + 3) % 6);

        public static HexCoord Neighbor(HexCoord coord, HexDirection dir)
        {
            HexCoord d = DIRECTION_DELTAS[(int)dir];
            return new HexCoord(coord.Q + d.Q, coord.R + d.R);
        }

        public bool IsValidIndex(int index) => index >= 0 && index < CellCount;

        public HexCoord GetCoord(int index)
        {
            if (!IsValidIndex(index))
            {
                throw new ArgumentOutOfRangeException(nameof(index));
            }
            return _coords[index];
        }

        public int GetIndex(HexCoord coord) => _coordToIndex.TryGetValue(coord, out int idx) ? idx : -1;

        public int GetNeighborIndex(int index, HexDirection dir)
        {
            HexCoord coord = GetCoord(index);
            return GetIndex(Neighbor(coord, dir));
        }

        public int[] GetNeighbors(int index)
        {
            var list = new List<int>(6);
            for (int d = 0; d < 6; d++)
            {
                int n = GetNeighborIndex(index, (HexDirection)d);
                if (n >= 0) list.Add(n);
            }
            return list.ToArray();
        }

        public int[] GetRingIndices(int centerIndex, int ringRadius)
        {
            if (ringRadius < 0) throw new ArgumentOutOfRangeException(nameof(ringRadius));
            HexCoord center = GetCoord(centerIndex);
            if (ringRadius == 0) return new[] { centerIndex };
            var list = new List<int>();
            for (int i = 0; i < CellCount; i++)
            {
                if (HexCoord.Distance(center, _coords[i]) == ringRadius) list.Add(i);
            }
            return list.ToArray();
        }

        public int[] GetWithinRadiusIndices(int centerIndex, int maxDist)
        {
            if (maxDist < 0) throw new ArgumentOutOfRangeException(nameof(maxDist));
            HexCoord center = GetCoord(centerIndex);
            var list = new List<int>();
            for (int i = 0; i < CellCount; i++)
            {
                if (HexCoord.Distance(center, _coords[i]) <= maxDist) list.Add(i);
            }
            return list.ToArray();
        }

        public List<int[]> GetConnectedComponents(
            Func<int, bool> isIncluded,
            Func<int, int, HexDirection, bool> canTraverseEdge = null)
        {
            var visited = new bool[CellCount];
            var components = new List<int[]>();
            var queue = new Queue<int>();

            for (int start = 0; start < CellCount; start++)
            {
                if (visited[start] || !isIncluded(start)) continue;

                var comp = new List<int>();
                visited[start] = true;
                queue.Enqueue(start);

                while (queue.Count > 0)
                {
                    int current = queue.Dequeue();
                    comp.Add(current);

                    for (int d = 0; d < 6; d++)
                    {
                        var dir = (HexDirection)d;
                        int next = GetNeighborIndex(current, dir);
                        if (next < 0 || visited[next] || !isIncluded(next)) continue;
                        if (canTraverseEdge != null && !canTraverseEdge(current, next, dir)) continue;
                        visited[next] = true;
                        queue.Enqueue(next);
                    }
                }

                comp.Sort();
                components.Add(comp.ToArray());
            }

            return components;
        }
    }
}
