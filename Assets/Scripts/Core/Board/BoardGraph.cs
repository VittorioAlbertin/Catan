using System;
using System.Collections.Generic;
using System.Linq;

namespace Core.Board
{
    // KEYS

    public struct EdgeKey : IEquatable<EdgeKey>
    {
        public readonly HexCoord A;
        public readonly HexCoord B;

        public EdgeKey(HexCoord c1, HexCoord c2)
        {
            // Canonical order to ensure uniqueness logic (Edge 1-2 is same as Edge 2-1)
            if (c1.CompareTo(c2) < 0)
            {
                A = c1;
                B = c2;
            }
            else
            {
                A = c2;
                B = c1;
            }
        }

        public bool Equals(EdgeKey other) => A.Equals(other.A) && B.Equals(other.B);
        public override bool Equals(object obj) => obj is EdgeKey other && Equals(other);
        public override int GetHashCode() => (A.GetHashCode() * 397) ^ B.GetHashCode();
        public override string ToString() => $"Edge[{A}-{B}]";

        public static bool operator ==(EdgeKey left, EdgeKey right) => left.Equals(right);
        public static bool operator !=(EdgeKey left, EdgeKey right) => !left.Equals(right);
    }

    public struct VertexKey : IEquatable<VertexKey>
    {
        public readonly HexCoord A;
        public readonly HexCoord B;
        public readonly HexCoord C;

        public VertexKey(HexCoord c1, HexCoord c2, HexCoord c3)
        {
            // Sort to ensure canonical order
            var list = new[] { c1, c2, c3 };
            Array.Sort(list);
            A = list[0];
            B = list[1];
            C = list[2];
        }

        public bool Equals(VertexKey other) => A.Equals(other.A) && B.Equals(other.B) && C.Equals(other.C);
        public override bool Equals(object obj) => obj is VertexKey other && Equals(other);
        public override int GetHashCode()
        {
            unchecked
            {
                int hashCode = A.GetHashCode();
                hashCode = (hashCode * 397) ^ B.GetHashCode();
                hashCode = (hashCode * 397) ^ C.GetHashCode();
                return hashCode;
            }
        }
        public override string ToString() => $"Vertex[{A}-{B}-{C}]";

        public static bool operator ==(VertexKey left, VertexKey right) => left.Equals(right);
        public static bool operator !=(VertexKey left, VertexKey right) => !left.Equals(right);
    }

    // NODES

    public class Tile
    {
        public HexCoord Coord { get; }
        public List<Edge> Edges { get; } = new List<Edge>();
        public List<Vertex> Vertices { get; } = new List<Vertex>();
        
        // Game State
        public int NumberToken { get; set; }
        public Core.Rules.ResourceType Resource { get; set; }
        public Core.Rules.TileType Type { get; set; }

        public Tile(HexCoord coord)
        {
            Coord = coord;
        }
    }

    public class Edge
    {
        public EdgeKey Key { get; }
        public List<Tile> Tiles { get; } = new List<Tile>();
        public List<Vertex> Vertices { get; } = new List<Vertex>();
        
        // Game State
        public int OwnerID { get; set; } = -1;
        public bool HasRoad { get; set; }

        public Edge(EdgeKey key)
        {
            Key = key;
        }
    }

    public class Vertex
    {
        public VertexKey Key { get; }
        public List<Tile> Tiles { get; } = new List<Tile>();
        public List<Edge> Edges { get; } = new List<Edge>();
        
        // Game State
        public int OwnerID { get; set; } = -1;
        public Core.Rules.BuildingType Building { get; set; }
        public Core.Rules.PortType Port { get; set; } = Core.Rules.PortType.None;

        // For boundary logic: A boundary vertex connects to < 3 tiles (in the board)
        // or connects to < 3 edges (if we only keep valid edges).
        // Actually, in a hex grid, a vertices are adjacent to 3 hexes. 
        // If one hex is missing (out of bounds), it's a boundary vertex.
        public bool IsBoundary => Tiles.Count < 3; 

        public Vertex(VertexKey key)
        {
            Key = key;
        }
    }

    // GRAPH

    public class BoardGraph
    {
        public Dictionary<HexCoord, Tile> Tiles { get; } = new Dictionary<HexCoord, Tile>();
        public Dictionary<EdgeKey, Edge> Edges { get; } = new Dictionary<EdgeKey, Edge>();
        public Dictionary<VertexKey, Vertex> Vertices { get; } = new Dictionary<VertexKey, Vertex>();

        public void Generate(int radius)
        {
            Tiles.Clear();
            Edges.Clear();
            Vertices.Clear();

            // 1. Generate Tiles
            for (int q = -radius; q <= radius; q++)
            {
                int r1 = Math.Max(-radius, -q - radius);
                int r2 = Math.Min(radius, -q + radius);
                for (int r = r1; r <= r2; r++)
                {
                    var coord = new HexCoord(q, r);
                    Tiles[coord] = new Tile(coord);
                }
            }

            // 2. Derive Edges and Vertices from Tiles
            // We iterate every tile, and every direction for that tile.
            foreach (var tile in Tiles.Values)
            {
                for (int i = 0; i < 6; i++)
                {
                    HexCoord c1 = tile.Coord;
                    HexCoord c2 = c1.Neighbor(i);     // Neighbor i
                    HexCoord c3 = c1.Neighbor(i + 1); // Neighbor i+1 (CCW or CW next)

                    // Edge Definitions:
                    // An edge is shared by 2 tiles (or 1 if boundary).
                    // We define edge by the two hex coords (Current, Neighbor).
                    // This creates a unique key even if Neighbor is out of bounds (ghost).
                    
                    var edgeKey = new EdgeKey(c1, c2);
                    // Get or Create Vertex 1 (Forward: C, Ni, Ni+1)
                    var vertexKey1 = new VertexKey(c1, c2, c3);
                    if (!Vertices.TryGetValue(vertexKey1, out Vertex v1))
                    {
                        v1 = new Vertex(vertexKey1);
                        Vertices[vertexKey1] = v1;
                    }

                    // Get or Create Vertex 2 (Backward: C, Ni, Ni-1)
                    HexCoord cPrev = c1.Neighbor(i - 1);
                    var vertexKey2 = new VertexKey(c1, c2, cPrev);
                     if (!Vertices.TryGetValue(vertexKey2, out Vertex v2))
                    {
                        v2 = new Vertex(vertexKey2);
                        Vertices[vertexKey2] = v2;
                    }

                    // Connect Tile <-> Edge
                    if (!tile.Edges.Contains(edge)) tile.Edges.Add(edge);
                    if (!edge.Tiles.Contains(tile)) edge.Tiles.Add(tile);

                    // Connect Tile <-> Vertices
                    if (!tile.Vertices.Contains(v1)) tile.Vertices.Add(v1);
                    if (!v1.Tiles.Contains(tile)) v1.Tiles.Add(tile);
                    
                    if (!tile.Vertices.Contains(v2)) tile.Vertices.Add(v2);
                    if (!v2.Tiles.Contains(tile)) v2.Tiles.Add(tile);

                    // Connect Edge <-> Vertices
                    if (!edge.Vertices.Contains(v1)) edge.Vertices.Add(v1);
                    if (!v1.Edges.Contains(edge)) v1.Edges.Add(edge);
                    
                    if (!edge.Vertices.Contains(v2)) edge.Vertices.Add(v2);
                    if (!v2.Edges.Contains(edge)) v2.Edges.Add(edge);
                }
            }

            // At this point, we have generated edges/vertices for 'ghost' tiles too because
            // we generated keys using neighbors that might not exist in `Tiles`.
            // We should filter out components that are purely ghost (not connected to ANY valid tile).
            // However, the loops above started from `Tiles.Values`, so every edge/vertex created 
            // is connected to at least one valid tile.
            // 
            // Check connectivity cleanup:
            // Edges: connected to 1 or 2 tiles?
            // Vertices: connected to 1, 2, or 3 tiles?
            
            // Note: The problem description says "Edges may connect to 1 or 2 tiles."
            // "Vertices may connect to 1-3 tiles."
            // This implies we KEEP the boundary elements (which connect to < max tiles).
            
            // We might want to sort the lists for determinism, though they were added in deterministic order 
            // if iteration is deterministic. Dictionary values iteration order is not guaranteed in all .NET versions,
            // but for generation we iterated Tiles (depends on generation order) and then directions.
            // If strictly deterministic is required, might need to sort Tiles list first.
        }
    }
}
