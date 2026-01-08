using System;
using System.Collections.Generic;
using System.Linq;
using Core.Board;
using Core.Players;
using Core.Rules;

namespace Core.Turn
{
    public class TurnManager
    {
        public Core.Game.GameState State { get; private set; }
        
        private int _initialPlacementTurn = 0; 
        private bool _secondRound = false; 
        
        public TurnManager(int seed, List<string> playerNames)
        {
            var board = new BoardGraph();
            board.Generate(2); 
            AssignRandomBoardData(board, seed);

            var players = new List<Player>();
            for(int i=0; i<playerNames.Count; i++)
            {
                players.Add(new Player(i, playerNames[i]));
            }

            State = new Core.Game.GameState(players, board, seed);
            State.CurrentPhase = GamePhase.InitialPlacement;
            InitializeDevDeck(seed);
            AssignPorts(State.Board);
        }

        private void AssignRandomBoardData(BoardGraph board, int seed)
        {
            var rng = new Random(seed);
            
            // 1. Define Tile Counts
            // 3x Hills, 4x Forest, 4x Pastures, 4x Fields, 3x Mountains, 1x Desert
            var tileDeck = new List<TileType>();
            for(int i=0; i<3; i++) tileDeck.Add(TileType.Hills);
            for(int i=0; i<4; i++) tileDeck.Add(TileType.Forest);
            for(int i=0; i<4; i++) tileDeck.Add(TileType.Pasture);
            for(int i=0; i<4; i++) tileDeck.Add(TileType.Field);
            for(int i=0; i<3; i++) tileDeck.Add(TileType.Mountain);
            tileDeck.Add(TileType.Desert);
            
            // Shuffle
            int n = tileDeck.Count;
            while (n > 1) 
            {
                n--;
                int k = rng.Next(n + 1);
                var value = tileDeck[k];
                tileDeck[k] = tileDeck[n];
                tileDeck[n] = value;
            }

            // 2. Define Number Tokens
            // 1x2, 2x3, 2x4, 2x5, 2x6, 2x8, 2x9, 2x10, 2x11, 1x12
            // Total 18 tokens. Desert gets 7.
            var numberDeck = new List<int>();
            numberDeck.Add(2);
            numberDeck.Add(12);
            for(int i=3; i<=11; i++)
            {
                if (i == 7) continue;
                numberDeck.Add(i);
                numberDeck.Add(i);
            }
            
            // Shuffle Numbers
            n = numberDeck.Count;
            while (n > 1) 
            {
                n--;
                int k = rng.Next(n + 1);
                var value = numberDeck[k];
                numberDeck[k] = numberDeck[n];
                numberDeck[n] = value;
            }

            // Assign to Tiles
            int tileIndex = 0;
            int numIndex = 0;
            
            // Fixed Iteration order
            var sortedTiles = board.Tiles.OrderBy(kvp => kvp.Key).Select(kvp => kvp.Value).ToList();

            foreach(var tile in sortedTiles)
            {
                if (tileIndex >= tileDeck.Count) break; 
                
                var type = tileDeck[tileIndex++];
                tile.Type = type;
                tile.Resource = GetResourceForMinTile(type);
                
                if (type == TileType.Desert)
                {
                    tile.NumberToken = 7;
                }
                else
                {
                    if (numIndex < numberDeck.Count)
                    {
                        tile.NumberToken = numberDeck[numIndex++];
                    }
                    else
                    {
                         // Fallback just in case, though math says 18 numbers for 18 value tiles
                         tile.NumberToken = 0;
                    }
                }
            }
        }

        private void InitializeDevDeck(int seed)
        {
            var rng = new Random(seed + 1); // Use different seed or just offset
             // 14 Knights, 5 VP, 2 Road, 2 Plenty, 2 Mono
            var devDeck = new List<DevCardType>();
            for(int i=0; i<14; i++) devDeck.Add(DevCardType.Knight);
            for(int i=0; i<5; i++) devDeck.Add(DevCardType.VictoryPoint);
            for(int i=0; i<2; i++) devDeck.Add(DevCardType.RoadBuilding);
            for(int i=0; i<2; i++) devDeck.Add(DevCardType.YearOfPlenty);
            for(int i=0; i<2; i++) devDeck.Add(DevCardType.Monopoly);

            // Shuffle Dev Deck
            int n = devDeck.Count;
            while (n > 1) 
            {
                n--;
                int k = rng.Next(n + 1);
                var value = devDeck[k];
                devDeck[k] = devDeck[n];
                devDeck[n] = value;
            }

            // Push to Stack
            State.DevCardDeck.Clear();
            foreach(var card in devDeck)
            {
                State.DevCardDeck.Push(card);
            }
        }

        private void AssignPorts(BoardGraph board)
        {
            // 1. Identify Boundary Vertices
            var boundaryVertices = board.Vertices.Values.Where(v => v.IsBoundary).ToList();

            // 2. Sort Clockwise
            // We need world positions to sort. Replicating the hex layout math:
            // Pointy Top: x = sqrt(3) * (q + r/2), z = 3/2 * r
            // Note: Use float for precision. 
            // We want to sort by ANGLE.
            // Center is 0,0.
            // Atan2(z, x) gives angle from X axis (East). 
            // North is 90 deg (PI/2). 
            // We want to start from "Top Right of North Tile".
            // North Tile (0, 2) (if Z is North). Top Right vertex is roughly 60-70 degrees?
            
            var sortedVertices = boundaryVertices.OrderByDescending(v => 
            {
                // Calculate Average Position of vertex (average of touching tiles would be safer?)
                // Or just use the VertexKey logic.
                // VertexKey stores 3 HexCoords. For boundary, 1 or 2 are valid.
                // Let's use the average of the valid tiles' centers? No, vertex is at the corner.
                // A vertex `v` is shared by tiles t1, t2, (t3-ghost).
                // Position of vertex is average of centers of t1, t2, t3.
                // Even if t3 is ghost, its coordinate is valid mathematically.
                
                var c1 = v.Key.A;
                var c2 = v.Key.B;
                var c3 = v.Key.C;
                
                // Average q and r
                float q = (c1.q + c2.q + c3.q) / 3.0f;
                float r = (c1.r + c2.r + c3.r) / 3.0f;
                
                float x = (float)(Math.Sqrt(3) * (q + r/2.0f));
                float z = (float)(1.5f * r);
                
                return Math.Atan2(z, x); // -PI to PI
            }).ToList();

            // 3. Find Start Index
            // We want to start just "after" North (PI/2).
            // "Top Right" is to the right of North. Angle < 90.
            // "Top Left" is to the left of North. Angle > 90.
            // So we want the first vertex with Angle <= roughly PI/2 + epsilon?
            // Actually simplest is: Angles go PI ... 0 ... -PI.
            // North is PI/2 (1.57).
            // Top Right is ~ 60 deg (1.04).
            // So we look for the list element that is closest to 60 degrees?
            // Or since we sorted Descending, the list walks CW: 180 -> 90 -> 0 -> -90 -> -180.
            // We want to start at "Top Right of North Tile".
            // North Tile is (0,2). Center is at Z=3, X=0.
            // Its vertices: 
            // N (shared with (0,3)? Ghost), NE (shared with (1,2)?), SE...
            // "Top Right" usually means the vertex between North and NorthEast.
            // That vertex has angle ~ 75 degrees?
            // Let's find the vertex with the angle closest to 75 degrees (1.3 radians) and make it the start.

            int bestIndex = 0;
            double bestDist = double.MaxValue;
            double targetAngle = 75.0 * Math.PI / 180.0; // 75 degrees

            for(int i=0; i<sortedVertices.Count; i++)
            {
                // Re-calc angle
                 var c1 = sortedVertices[i].Key.A;
                 var c2 = sortedVertices[i].Key.B;
                 var c3 = sortedVertices[i].Key.C;
                 float q = (c1.q + c2.q + c3.q) / 3.0f;
                 float r = (c1.r + c2.r + c3.r) / 3.0f;
                 float x = (float)(Math.Sqrt(3) * (q + r/2.0f));
                 float z = (float)(1.5f * r);
                 double ang = Math.Atan2(z, x);
                 
                 double dist = Math.Abs(ang - targetAngle);
                 if (dist < bestDist)
                 {
                     bestDist = dist;
                     bestIndex = i;
                 }
            }
            
            // Shift Clockwise by 3 steps
            bestIndex = (bestIndex + 3) % sortedVertices.Count;

            // Rotate list so bestIndex is 0
            var finalOrder = new List<Vertex>();
            for(int i=0; i<sortedVertices.Count; i++)
            {
                finalOrder.Add(sortedVertices[(bestIndex + i) % sortedVertices.Count]);
            }

            // 4. Assign Ports
            // Pattern: null - 3:1 - 3:1 - null - 3:1 - 3:1 - null - brick 2:1 - brick 2:1 - null - null - wood 2:1 - wood 2:1 ...
            var pattern = new PortType[]
            {
                PortType.None, PortType.Generic3to1, PortType.Generic3to1, 
                PortType.None, PortType.Generic3to1, PortType.Generic3to1, 
                PortType.None, PortType.Brick2to1, PortType.Brick2to1,
                PortType.None, PortType.None, PortType.Wood2to1, PortType.Wood2to1, // Extra null? User said "null - null - wood"
                PortType.None, PortType.Generic3to1, PortType.Generic3to1,
                PortType.None, PortType.Wheat2to1, PortType.Wheat2to1,
                PortType.None, PortType.None, PortType.Ore2to1, PortType.Ore2to1,
                PortType.None, PortType.Generic3to1, PortType.Generic3to1,
                PortType.None, PortType.Sheep2to1, PortType.Sheep2to1,
                PortType.None // Trailing null to match 30
            };
            
            // User sequence length check?
            // "null - 3:1 - 3:1 - null - 3:1 - 3:1 - null - brick 2:1 - brick 2:1 - null- null - wood 2:1 - wood 2:1 - null - 3:1 - 3:1 - null - wheat 2:1 - wheat 2:1 - null - null - ore 2:1 - ore 2:1 - null - 3:1 - 3:1 - null - sheep 2:1 - sheep 2:1 - null"
            // Let's count again.
            // 1. None
            // 2. 3:1
            // 3. 3:1
            // 4. None
            // 5. 3:1
            // 6. 3:1
            // 7. None
            // 8. Brick
            // 9. Brick
            // 10. None
            // 11. None
            // 12. Wood
            // 13. Wood
            // 14. None
            // 15. 3:1
            // 16. 3:1
            // 17. None
            // 18. Wheat
            // 19. Wheat
            // 20. None
            // 21. None
            // 22. Ore
            // 23. Ore
            // 24. None
            // 25. 3:1
            // 26. 3:1
            // 27. None
            // 28. Sheep
            // 29. Sheep
            // 30. None
            // Total 30. Matches.

            for(int i=0; i<Math.Min(finalOrder.Count, pattern.Length); i++)
            {
                finalOrder[i].Port = pattern[i];
            }
        }
        
        private ResourceType GetResourceForMinTile(TileType type)
        {
            switch (type)
            {
                case TileType.Hills: return ResourceType.Brick;
                case TileType.Forest: return ResourceType.Wood;
                case TileType.Pasture: return ResourceType.Sheep;
                case TileType.Field: return ResourceType.Wheat;
                case TileType.Mountain: return ResourceType.Ore;
                default: return ResourceType.None;
            }
        }

        public bool PerformAction(GameAction action)
        {
            bool isTurnOwner = action.PlayerId == State.CurrentPlayer.Id;
            bool isDiscardPhase = State.CurrentPhase == GamePhase.Discarding && action is DiscardResourcesAction;

            if (!isTurnOwner && !isDiscardPhase)
            {
                Console.WriteLine($"Error: Not Player {action.PlayerId}'s turn.");
                return false;
            }

            if (action.IsValid(State))
            {
                action.Apply(State);
                Console.WriteLine($"Player {State.CurrentPlayer.Name} performed {action.GetType().Name}.");
                
                if (State.CurrentPhase == GamePhase.InitialPlacement)
                {
                    HandleInitialPlacementProgress(action); 
                }
                else if (State.CurrentPhase == GamePhase.RoadBuilding)
                {
                    if (action is BuildRoadAction)
                    {
                        State.RoadBuildingRoadsPlaced++;
                        if (State.RoadBuildingRoadsPlaced >= 2)
                        {
                            State.CurrentPhase = GamePhase.Action;
                             Console.WriteLine("Road Building Complete.");
                        }
                    }
                }
                return true;
            }
            else
            {
                Console.WriteLine($"Action {action.GetType().Name} invalid.");
                return false;
            }
        }

        private void HandleInitialPlacementProgress(GameAction action)
        {
            if (action is BuildSettlementAction settlementAction)
            {
                State.InitialPlacementSettlement = settlementAction.Location;
                State.InitialPlacementStep = 1; // Now expecting Road
                Console.WriteLine($"Initial Placement: Step 1 (Place Road connected to {settlementAction.Location})");
            }
            else if (action is BuildRoadAction)
            {
                // Turn Complete
                AdvanceInitialPlacement();
            }
        }

        public void RollDice()
        {
            if (State.CurrentPhase != GamePhase.DiceRoll) return;

            int roll = State.Dice.Roll();
            State.LastRoll = roll;
            Console.WriteLine($"Rolled {roll}");

            if (roll == 7)
            {
                Console.WriteLine("Rolled 7! Check Hand Limits...");
                
                State.PendingDiscards.Clear();
                foreach(var p in State.Players)
                {
                    if (p.ResourceCount() > 7)
                    {
                        State.PendingDiscards.Add(p.Id);
                        Console.WriteLine($"Player {p.Name} has > 7 cards ({p.ResourceCount()}) and must discard.");
                    }
                }

                if (State.PendingDiscards.Count > 0)
                {
                     State.CurrentPhase = GamePhase.Discarding;
                     Console.WriteLine("Phase -> Discarding");
                }
                else
                {
                     State.CurrentPhase = GamePhase.RobberPlacement;
                     Console.WriteLine("Phase -> RobberPlacement");
                }
                return;
            }

            // 1. Calculate Production Needs
            var productionCalls = new Dictionary<Core.Rules.ResourceType, Dictionary<int, int>>(); 
            // Type -> PlayerID -> Amount

            foreach (var tile in State.Board.Tiles.Values)
            {
                if (tile.NumberToken == roll)
                {
                    // ROBBER BLOCK CHECK
                    if (tile.Coord.Equals(State.RobberPosition))
                    {
                        Console.WriteLine($"Tile {tile.Coord} blocked by Robber. No resources distributed.");
                        continue;
                    }
                    
                    if (tile.Resource == ResourceType.None) continue; // Desert or non-resource

                    foreach (var vertex in tile.Vertices)
                    {
                        if (vertex.OwnerID != -1 && vertex.Building != BuildingType.None)
                        {
                            if (!productionCalls.ContainsKey(tile.Resource))
                                productionCalls[tile.Resource] = new Dictionary<int, int>();
                            
                            var typeNeeds = productionCalls[tile.Resource];
                            int currentAmount = typeNeeds.ContainsKey(vertex.OwnerID) ? typeNeeds[vertex.OwnerID] : 0;
                            int production = (vertex.Building == BuildingType.City) ? 2 : 1;
                            
                            typeNeeds[vertex.OwnerID] = currentAmount + production;
                        }
                    }
                }
            }

            // 2. Enforce Bank Limits and Distribute
            foreach(var kvp in productionCalls)
            {
                ResourceType type = kvp.Key;
                var playerNeeds = kvp.Value;
                
                int totalNeeded = playerNeeds.Values.Sum();
                int bankAvailable = State.Bank.ContainsKey(type) ? State.Bank[type] : 0;
                
                if (totalNeeded <= bankAvailable)
                {
                    // Enough for everyone
                    State.Bank[type] -= totalNeeded;
                    foreach(var pReq in playerNeeds)
                    {
                         var player = State.Players.First(p => p.Id == pReq.Key);
                         player.AddResource(type, pReq.Value);
                         Console.WriteLine($"{player.Name} collected {pReq.Value} {type}");
                    }
                }
                else
                {
                    // Shortage
                    if (playerNeeds.Count == 1)
                    {
                        // Single player takes all remaining
                        int give = bankAvailable;
                        State.Bank[type] = 0;
                        var pReq = playerNeeds.First();
                        var player = State.Players.First(p => p.Id == pReq.Key);
                        player.AddResource(type, give);
                         Console.WriteLine($"{player.Name} collected {give} {type} (Bank Empty!)");
                    }
                    else
                    {
                        // Multiple players need it, not enough -> No one gets it
                        Console.WriteLine($"Bank Shortage for {type}! Needed {totalNeeded}, Available {bankAvailable}. No production.");
                    }
                }
            }

            State.CurrentPhase = GamePhase.Action;
        }

        public void EndTurn()
        {
            if (State.CurrentPhase == GamePhase.InitialPlacement)
            {
                AdvanceInitialPlacement();
            }
            else if (State.CurrentPhase == GamePhase.Action)
            {
                // Check Victory before passing turn
                CheckVictory();
                if (State.CurrentPhase == GamePhase.GameOver) return;

                State.CurrentPlayerIndex = (State.CurrentPlayerIndex + 1) % State.Players.Count;
                State.TurnNumber++;
                State.CurrentPhase = GamePhase.DiceRoll;
                State.DevCardPlayedThisTurn = false;
                Console.WriteLine($"Turn Ended. Next Player: {State.CurrentPlayer.Name}");
            }
        }

        private void CheckVictory()
        {
            // Update Longest Road and Largest Army first
            UpdateLongestRoad();
            UpdateLargestArmy();

            foreach(var player in State.Players)
            {
                int vp = CalculateVictoryPoints(player);
                if (vp >= 10)
                {
                    Console.WriteLine($"GAME OVER! Winner: {player.Name} with {vp} VP!");
                    State.CurrentPhase = GamePhase.GameOver;
                    // In a real game, you'd store the winner somewhere
                    return;
                }
            }
        }

        public int CalculateVictoryPoints(Player player)
        {
            int vp = 0;
            // 1. Settlements (1 VP) and Cities (2 VP)
            foreach(var v in State.Board.Vertices.Values)
            {
                if (v.OwnerID == player.Id)
                {
                    if (v.Building == BuildingType.Settlement) vp += 1;
                    if (v.Building == BuildingType.City) vp += 2;
                }
            }
            
            // 2. VP Cards
            // 2. VP Cards (User Rule: Must be played to count)
            foreach(var c in player.PlayedDevCards)
            {
                if (c == DevCardType.VictoryPoint) vp += 1;
            }

            // 3. Special Cards
            if (State.LongestRoadOwnerId == player.Id) vp += 2;
            if (State.LargestArmyOwnerId == player.Id) vp += 2;

            return vp;
        }

        private void UpdateLargestArmy()
        {
            // Rule: Need at least 3 knights. Must exceed current holder.
            int currentHolder = State.LargestArmyOwnerId;
            int maxKnights = (currentHolder != -1) ? State.Players[currentHolder].KnightsPlayed : 2;

            foreach(var p in State.Players)
            {
                if (p.KnightsPlayed > maxKnights)
                {
                    if (State.LargestArmyOwnerId != p.Id)
                    {
                        State.LargestArmyOwnerId = p.Id;
                        Console.WriteLine($"Stats Update: {p.Name} takes Largest Army! ({p.KnightsPlayed} Knights)");
                    }
                }
            }
        }

        private void UpdateLongestRoad()
        {
            // Rule: Need at least 5 segments. Must exceed current holder.
            int currentHolder = State.LongestRoadOwnerId;
            int maxRoad = (currentHolder != -1) ? GetLongestRoadForPlayer(currentHolder) : 4;
            // Note: recalculating holder's road is inefficient but safe if their road was broken.
            // For MVP, just checking challengers against threshold is ok, but proper way is calc all.

            int bestLen = 0;
            int bestPid = -1;

            foreach(var p in State.Players)
            {
                int len = GetLongestRoadForPlayer(p.Id);
                if (len > bestLen)
                {
                    bestLen = len;
                    bestPid = p.Id;
                }
            }

            if (bestLen > 4)
            {
                 // If best is better than current record (or tied with self/nobody, but rules say must EXCEED to steal)
                 // Rule: You must strictly exceed the current owner to take it.
                 int threshold = (currentHolder != -1) ? GetLongestRoadForPlayer(currentHolder) : 4; // Re-calc holder in case broken?
                 // Actually, Catan rules: "If you have a longer road than the current holder -> you take it. If tied, holder keeps."
                 
                 // If nobody holds it
                 if (currentHolder == -1 && bestLen >= 5)
                 {
                     State.LongestRoadOwnerId = bestPid;
                     Console.WriteLine($"Stats Update: {State.Players[bestPid].Name} takes Longest Road! ({bestLen} segments)");
                 }
                 // If someone holds it
                 else if (currentHolder != -1 && bestPid != currentHolder)
                 {
                     int holderLen = GetLongestRoadForPlayer(currentHolder);
                     if (bestLen > holderLen)
                     {
                         State.LongestRoadOwnerId = bestPid;
                         Console.WriteLine($"Stats Update: {State.Players[bestPid].Name} steals Longest Road! ({bestLen} segments)");
                     }
                 }
            }
        }

        private int GetLongestRoadForPlayer(int playerId)
        {
            // DFS to find longest path
            int maxLen = 0;
            var edges = State.Board.Edges.Values.Where(e => e.OwnerID == playerId).ToList();
            if (edges.Count == 0) return 0;

            var visited = new HashSet<EdgeKey>();

            foreach(var startEdge in edges)
            {
                // Try starting DFS from each edge (inefficient but works for small Catan maps)
                // Actually start from endpoints? 
                // Let's just do standard DFS with backtracking
                visited.Clear();
                int len = DFS_Road(startEdge, visited, playerId);
                if (len > maxLen) maxLen = len;
            }
            return maxLen;
        }

        private int DFS_Road(Edge current, HashSet<EdgeKey> visited, int playerId)
        {
            visited.Add(current.Key);
            int maxSub = 0;

            // Look at neighbors connected via vertices
            foreach(var v in current.Vertices)
            {
                // Check if road is broken by enemy settlement
                if (v.OwnerID != -1 && v.OwnerID != playerId) continue; 

                foreach(var nextEdge in v.Edges)
                {
                    if (nextEdge == current) continue;
                    if (nextEdge.OwnerID == playerId && !visited.Contains(nextEdge.Key))
                    {
                        var newVisited = new HashSet<EdgeKey>(visited); // Clone for backtracking
                        int sub = DFS_Road(nextEdge, newVisited, playerId);
                        if (sub > maxSub) maxSub = sub;
                    }
                }
            }
            return 1 + maxSub;
        }

        private void AdvanceInitialPlacement()
        {
            int playerCount = State.Players.Count;
            
            if (!_secondRound)
            {
                if (State.CurrentPlayerIndex < playerCount - 1)
                {
                    State.CurrentPlayerIndex++;
                }
                else
                {
                    _secondRound = true;
                }
            }
            else
            {
                if (State.CurrentPlayerIndex > 0)
                {
                    State.CurrentPlayerIndex--;
                }
                else
                {
                    Console.WriteLine("Initial Placement Finished. Game Starts!");
                    State.CurrentPhase = GamePhase.DiceRoll;
                    State.CurrentPlayerIndex = 0; 
                }
            }

            State.InitialPlacementStep = 0; // Reset for next player
            Console.WriteLine($"Initial Placement Turn. Player: {State.CurrentPlayer.Name}");
        }
    }
}
