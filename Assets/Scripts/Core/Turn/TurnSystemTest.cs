using UnityEngine;
using System.Collections.Generic;
using System.Linq;
using Core.Board;
using Core.Rules;

namespace Core.Turn
{
    public class TurnSystemTest : MonoBehaviour
    {
        [ContextMenu("Run Turn System Test")]
        public void RunTest()
        {
            Debug.Log("--- Starting Turn System Test ---");
            
            var players = new List<string> { "Alice", "Bob" };
            var manager = new TurnManager(12345, players); 
            
            Debug.Log($"Phase: {manager.State.CurrentPhase}, Player: {manager.State.CurrentPlayer.Name}");

            // Debug Tile Info
            int hills=0, forest=0, pasture=0, field=0, mountain=0, desert=0;
            Debug.Log("Board Layout:");
            foreach(var t in manager.State.Board.Tiles.Values.OrderBy(t => t.Coord.ToString())) 
            {
               Debug.Log($"Tile {t.Coord}: {t.Type} -> {t.Resource} (#{t.NumberToken})");
               if(t.Type == TileType.Hills) hills++;
               if(t.Type == TileType.Forest) forest++;
               if(t.Type == TileType.Pasture) pasture++;
               if(t.Type == TileType.Field) field++;
               if(t.Type == TileType.Mountain) mountain++;
               if(t.Type == TileType.Desert) desert++;
            }
            Debug.Log($"Tile Counts: H:{hills} F:{forest} P:{pasture} W:{field} M:{mountain} D:{desert}");

            // Deterministic keys
            var vs = manager.State.Board.Vertices.Keys.OrderBy(k => k.ToString()).ToList();
            
            // 1. Alice (P0) places Settlement + Road
            Debug.Log($"Turn 1: {manager.State.CurrentPlayer.Name}");
            var a1_loc = vs[0];
            PerformMove(manager, new BuildSettlementAction(0, a1_loc));
            
            var v0 = manager.State.Board.Vertices[a1_loc];
            var e0Key = v0.Edges[0].Key;
            PerformMove(manager, new BuildRoadAction(0, e0Key));
            
            manager.EndTurn(); // Pass to Bob
            
            // 2. Bob (P1) places Settlement + Road
            Debug.Log($"Turn 2: {manager.State.CurrentPlayer.Name}");
            var b1_loc = vs[10];
            PerformMove(manager, new BuildSettlementAction(1, b1_loc));
            
            var v1 = manager.State.Board.Vertices[b1_loc];
            var e1Key = v1.Edges[0].Key;
            PerformMove(manager, new BuildRoadAction(1, e1Key));
            
            manager.EndTurn(); // Pass to Bob (Snake draft: 0 -> 1 ... 1 -> 0)
            
            // 3. Bob (P1) Second Sett + Road
            Debug.Log($"Turn 3: {manager.State.CurrentPlayer.Name}");
            // Ensure distinct location far enough
            var b2_loc = vs[20];
            PerformMove(manager, new BuildSettlementAction(1, b2_loc));
            
            var v2 = manager.State.Board.Vertices[b2_loc];
            var e2Key = v2.Edges[0].Key;
            PerformMove(manager, new BuildRoadAction(1, e2Key));
            
            manager.EndTurn(); // Pass to Alice
            
            // 4. Alice (P0) Second Sett + Road
            Debug.Log($"Turn 4: {manager.State.CurrentPlayer.Name}");
            var a2_loc = vs[30];
            PerformMove(manager, new BuildSettlementAction(0, a2_loc));
            
            var v3 = manager.State.Board.Vertices[a2_loc];
            var e3Key = v3.Edges[0].Key;
            PerformMove(manager, new BuildRoadAction(0, e3Key));
            
            manager.EndTurn(); // End Initial Phase
            
            Debug.Log($"Initial Phase Done. Current Phase: {manager.State.CurrentPhase}");
            
            if (manager.State.CurrentPhase == GamePhase.DiceRoll)
            {
                manager.RollDice();
                // Check Alice Resource (P0)
                // Just log total resources
                int totalRes = 0;
                foreach(ResourceType r in System.Enum.GetValues(typeof(ResourceType))) totalRes += manager.State.Players[0].GetResourceCount(r);
                Debug.Log($"Alice Total Resources: {totalRes}");
                
                manager.EndTurn();
            }
            else
            {
                Debug.LogError($"Failed to transition to Game Phase. Current: {manager.State.CurrentPhase} Player: {manager.State.CurrentPlayer.Name}");
            }
        }

        private void PerformMove(TurnManager manager, GameAction action)
        {
            if (action.IsValid(manager.State))
            {
                manager.PerformAction(action);
            }
            else
            {
                Debug.LogError($"Invalid Action: {action.GetType().Name} for {manager.State.CurrentPlayer.Name}");
            }
        }
    }
}
