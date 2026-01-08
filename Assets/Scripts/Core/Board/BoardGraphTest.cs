using UnityEngine;
using System.Text;
using System.IO;

namespace Core.Board
{
    public class BoardGraphTest : MonoBehaviour
    {
        // Run this by attaching to a GameObject and clicking "Run Test" in the context menu of the component
        [ContextMenu("Run Test")]
        public void RunTest()
        {
            var graph = new BoardGraph();
            graph.Generate(2); // Radius 2

            var sb = new StringBuilder();
            sb.AppendLine($"--- Board Graph Test (Radius 2) ---");
            sb.AppendLine($"Tiles: {graph.Tiles.Count} (Expected 19)");
            sb.AppendLine($"Vertices: {graph.Vertices.Count} (Expected 54)");
            sb.AppendLine($"Edges: {graph.Edges.Count} (Expected 72)");

            // Euler Characteristic Check: V - E + F = 1 (for planar graph disklike)
            // F = Tiles.Count
            // 54 - 72 + 19 = 1. Correct.
            int euler = graph.Vertices.Count - graph.Edges.Count + graph.Tiles.Count;
            sb.AppendLine($"Euler Characteristic (V - E + F): {euler} (Expected 1)");

            if (euler == 1 && graph.Tiles.Count == 19)
            {
                sb.AppendLine("RESULT: PASS");
            }
            else
            {
                sb.AppendLine("RESULT: FAIL");
            }

            Debug.Log(sb.ToString());
            
            // Optional: Write to file
            // File.WriteAllText("board_graph_test.txt", sb.ToString());
        }
    }
}
