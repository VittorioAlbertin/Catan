using System;
using System.Collections.Generic;

namespace Core.Board
{
    public struct HexCoord : IEquatable<HexCoord>, IComparable<HexCoord>
    {
        public readonly int q;
        public readonly int r;

        public int s => -q - r;

        public HexCoord(int q, int r)
        {
            this.q = q;
            this.r = r;
        }

        // Neighbors in standard order (starting East, going CCW or CW? Standard is usually:
        // E, NE, NW, W, SW, SE or similar.
        // Directions: (1,0), (1,-1), (0,-1), (-1,0), (-1,1), (0,1)
        private static readonly int[] dq = { 1, 1, 0, -1, -1, 0 };
        private static readonly int[] dr = { 0, -1, -1, 0, 1, 1 };

        public static IEnumerable<HexCoord> Directions
        {
            get
            {
                for (int i = 0; i < 6; i++)
                {
                    yield return new HexCoord(dq[i], dr[i]);
                }
            }
        }

        public HexCoord Neighbor(int directionIndex)
        {
            int i = directionIndex % 6;
            if (i < 0) i += 6;
            return new HexCoord(q + dq[i], r + dr[i]);
        }
        
        public IEnumerable<HexCoord> Neighbors
        {
            get
            {
                for (int i = 0; i < 6; i++)
                {
                    yield return new HexCoord(q + dq[i], r + dr[i]);
                }
            }
        }

        public bool Equals(HexCoord other)
        {
            return q == other.q && r == other.r;
        }

        public override bool Equals(object obj)
        {
            return obj is HexCoord other && Equals(other);
        }

        public override int GetHashCode()
        {
            // Cantor pairing or simple shift
            return (q * 397) ^ r;
        }

        public int CompareTo(HexCoord other)
        {
            int qComparison = q.CompareTo(other.q);
            if (qComparison != 0) return qComparison;
            return r.CompareTo(other.r);
        }

        public override string ToString() => $"({q}, {r})";

        public static bool operator ==(HexCoord left, HexCoord right) => left.Equals(right);
        public static bool operator !=(HexCoord left, HexCoord right) => !left.Equals(right);
        public static HexCoord operator +(HexCoord a, HexCoord b) => new HexCoord(a.q + b.q, a.r + b.r);
        public static HexCoord operator -(HexCoord a, HexCoord b) => new HexCoord(a.q - b.q, a.r - b.r);
    }
}
