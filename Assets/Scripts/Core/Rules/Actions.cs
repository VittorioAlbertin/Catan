using System;
using System.Collections.Generic;
using System.Linq;
using Core.Board;
using Core.Players;

namespace Core.Rules
{
    public abstract class GameAction
    {
        public int PlayerId { get; }
        protected GameAction(int playerId)
        {
            PlayerId = playerId;
        }

        public abstract bool IsValid(Core.Game.GameState state); // Circular dependency? GameState is in Core.Game
        public abstract void Apply(Core.Game.GameState state);
    }

    public class BuildSettlementAction : GameAction
    {
        public VertexKey Location { get; }

        public BuildSettlementAction(int playerId, VertexKey location) : base(playerId)
        {
            Location = location;
        }

        public override bool IsValid(Core.Game.GameState state)
        {
            if (!state.Board.Vertices.TryGetValue(Location, out Vertex vertex)) return false;
            if (vertex.OwnerID != -1) return false;
            
            foreach (var edge in vertex.Edges)
            {
                foreach (var neighbor in edge.Vertices)
                {
                    if (neighbor == vertex) continue;
                    if (neighbor.OwnerID != -1) return false;
                }
            }

            if (state.CurrentPhase == GamePhase.InitialPlacement) 
            {
                if (state.InitialPlacementStep != 0) return false;
                return true;
            }

            // Standard Action Phase Validation
            if (state.CurrentPhase == GamePhase.Action)
            {
                var player = state.Players.First(p => p.Id == PlayerId);
                if (!player.HasResource(ResourceType.Wood, 1)) return false;
                if (!player.HasResource(ResourceType.Brick, 1)) return false;
                if (!player.HasResource(ResourceType.Wheat, 1)) return false;
                if (!player.HasResource(ResourceType.Sheep, 1)) return false;
                
                // Piece Limit Check
                if (player.SettlementsRemaining <= 0) return false;
            }
            else
            {
                 return false;
            }

            bool connectedToRoad = false;
            foreach (var edge in vertex.Edges)
            {
                if (edge.OwnerID == PlayerId && edge.HasRoad)
                {
                    connectedToRoad = true;
                    break;
                }
            }
            return connectedToRoad;
        }

        public override void Apply(Core.Game.GameState state)
        {
            var vertex = state.Board.Vertices[Location];
            vertex.OwnerID = PlayerId;
            vertex.Building = BuildingType.Settlement;
            
            var player = state.Players.First(p => p.Id == PlayerId);
            
            // Remove Piece
            player.SettlementsRemaining--;
            
            // Add Port if applicable
            if (vertex.Port != Core.Rules.PortType.None)
            {
                player.OwnedPorts.Add(vertex.Port);
                Console.WriteLine($"{player.Name} gained access to {vertex.Port} port!");
            }

            if (state.CurrentPhase == GamePhase.Action)
            {
                 player.RemoveResource(ResourceType.Wood, 1);
                 player.RemoveResource(ResourceType.Brick, 1);
                 player.RemoveResource(ResourceType.Wheat, 1);
                 player.RemoveResource(ResourceType.Sheep, 1);
            }
        }
    }

    public class BuildCityAction : GameAction
    {
        public VertexKey Location { get; }

        public BuildCityAction(int playerId, VertexKey location) : base(playerId)
        {
            Location = location;
        }

        public override bool IsValid(Core.Game.GameState state)
        {
            if (!state.Board.Vertices.TryGetValue(Location, out Vertex vertex)) return false;
            if (vertex.OwnerID != PlayerId) return false;
            if (vertex.Building != BuildingType.Settlement) return false;

             if (state.CurrentPhase == GamePhase.Action)
            {
                var player = state.Players.First(p => p.Id == PlayerId);
                if (!player.HasResource(ResourceType.Wheat, 2)) return false;
                if (!player.HasResource(ResourceType.Ore, 3)) return false;
                
                // Piece Limit Check
                if (player.CitiesRemaining <= 0) return false;
            }
            else
            {
                return false;
            }
            return true;
        }

        public override void Apply(Core.Game.GameState state)
        {
            var vertex = state.Board.Vertices[Location];
            vertex.Building = BuildingType.City;
            
            var player = state.Players.First(p => p.Id == PlayerId);
            player.CitiesRemaining--;
            player.SettlementsRemaining++; // Recycle settlement

             if (state.CurrentPhase == GamePhase.Action)
            {
                 player.RemoveResource(ResourceType.Wheat, 2);
                 player.RemoveResource(ResourceType.Ore, 3);
            }
        }
    }

    public class BuildRoadAction : GameAction
    {
        public EdgeKey Location { get; }

        public BuildRoadAction(int playerId, EdgeKey location) : base(playerId)
        {
            Location = location;
        }

        public override bool IsValid(Core.Game.GameState state)
        {
            if (!state.Board.Edges.TryGetValue(Location, out Edge edge)) return false;
            if (edge.OwnerID != -1) return false;

            if (state.CurrentPhase == GamePhase.InitialPlacement)
            {
                 if (state.InitialPlacementStep != 1) return false;
                 
                 // RAMIFICATION: Must connect to the settlement just placed
                 bool connectsToLastSettlement = false;
                 foreach(var v in edge.Vertices)
                 {
                     if (v.Key.Equals(state.InitialPlacementSettlement))
                     {
                         connectsToLastSettlement = true;
                         break;
                     }
                 }
                 return connectsToLastSettlement;
            }

            if (state.CurrentPhase == GamePhase.Action)
            {
                 var player = state.Players.First(p => p.Id == PlayerId);
                 if (!player.HasResource(ResourceType.Wood, 1)) return false;
                 if (!player.HasResource(ResourceType.Brick, 1)) return false;
                 
                 // Piece Limit Check
                 if (player.RoadsRemaining <= 0) return false;
            }
            else if (state.CurrentPhase == GamePhase.RoadBuilding)
            {
                // Free!
                var player = state.Players.First(p => p.Id == PlayerId);
                if (player.RoadsRemaining <= 0) return false;
            }
            else if (state.CurrentPhase == GamePhase.InitialPlacement)
            {
                 // Piece Limit Check (Should be handled, but safe to check)
                 var player = state.Players.First(p => p.Id == PlayerId);
                 if (player.RoadsRemaining <= 0) return false;
            }
            else
            {
                return false;
            }

            bool connected = false;
            foreach (var vertex in edge.Vertices)
            {
                if (vertex.OwnerID == PlayerId) 
                {
                    connected = true;
                    break;
                }
                
                foreach (var vEdge in vertex.Edges)
                {
                    if (vEdge == edge) continue;
                    if (vEdge.OwnerID == PlayerId)
                    {
                        connected = true;
                        break;
                    }
                }
                if (connected) break;
            }

            return connected;
        }

        public override void Apply(Core.Game.GameState state)
        {
            var edge = state.Board.Edges[Location];
            edge.OwnerID = PlayerId;
            edge.HasRoad = true;
            
            var player = state.Players.First(p => p.Id == PlayerId);
            player.RoadsRemaining--;

            if (state.CurrentPhase == GamePhase.Action)
            {
                 player.RemoveResource(ResourceType.Wood, 1);
                 player.RemoveResource(ResourceType.Brick, 1);
            }
        }
    }
    public class TradeBankAction : GameAction
    {
        public ResourceType GiveType { get; }
        public ResourceType GetType { get; }

        public TradeBankAction(int playerId, ResourceType giveType, ResourceType getType) : base(playerId)
        {
            GiveType = giveType;
            GetType = getType;
        }

        public override bool IsValid(Core.Game.GameState state)
        {
            if (state.CurrentPhase != GamePhase.Action) return false;
            
            var player = state.Players.First(p => p.Id == PlayerId);
            int cost = player.GetTradeRatio(GiveType);
            
            if (!player.HasResource(GiveType, cost)) return false;
            
            return true;
        }

        public override void Apply(Core.Game.GameState state)
        {
            var player = state.Players.First(p => p.Id == PlayerId);
            int cost = player.GetTradeRatio(GiveType);
            
            player.RemoveResource(GiveType, cost);
            player.AddResource(GetType, 1);
            Console.WriteLine($"{player.Name} traded {cost} {GiveType} for 1 {GetType} (Port Rate)");
        }
    }

    public class TradePlayerAction : GameAction
    {
        public int TargetPlayerId { get; }
        public Dictionary<ResourceType, int> Offer { get; }
        public Dictionary<ResourceType, int> Request { get; }

        public TradePlayerAction(int playerId, int targetPlayerId, Dictionary<ResourceType, int> offer, Dictionary<ResourceType, int> request) : base(playerId)
        {
            TargetPlayerId = targetPlayerId;
            Offer = offer;
            Request = request;
        }

        public override bool IsValid(Core.Game.GameState state)
        {
            if (state.CurrentPhase != GamePhase.Action) return false;
            if (PlayerId == TargetPlayerId) return false;

            // Validate Offer (Sender has resources)
            var sender = state.Players.First(p => p.Id == PlayerId);
            bool offerEmpty = true;
            foreach(var kvp in Offer)
            {
                if (kvp.Value > 0)
                {
                    offerEmpty = false;
                    if (!sender.HasResource(kvp.Key, kvp.Value)) return false;
                }
            }
            if (offerEmpty) return false;

            // Validate Request (Receiver has resources)
            var receiver = state.Players.FirstOrDefault(p => p.Id == TargetPlayerId);
            if (receiver == null) return false;

            bool requestEmpty = true;
            foreach(var kvp in Request)
            {
                if (kvp.Value > 0)
                {
                    requestEmpty = false;
                    if (!receiver.HasResource(kvp.Key, kvp.Value)) return false;
                }
            }
            if (requestEmpty) return false;

            return true;
        }

        public override void Apply(Core.Game.GameState state)
        {
            var sender = state.Players.First(p => p.Id == PlayerId);
            var receiver = state.Players.First(p => p.Id == TargetPlayerId);

            // Execute Trade
            foreach(var kvp in Offer)
            {
                if (kvp.Value > 0)
                {
                    sender.RemoveResource(kvp.Key, kvp.Value);
                    receiver.AddResource(kvp.Key, kvp.Value);
                }
            }

            foreach(var kvp in Request)
            {
                if (kvp.Value > 0)
                {
                    receiver.RemoveResource(kvp.Key, kvp.Value);
                    sender.AddResource(kvp.Key, kvp.Value);
                }
            }
        }
    }

    public class MoveRobberAction : GameAction
    {
        public HexCoord NewPosition { get; }
        public int StealTargetPlayerId { get; }

        public MoveRobberAction(int playerId, HexCoord newPosition, int stealTargetPlayerId) : base(playerId)
        {
            NewPosition = newPosition;
            StealTargetPlayerId = stealTargetPlayerId;
        }

        public override bool IsValid(Core.Game.GameState state)
        {
            if (state.CurrentPhase != GamePhase.RobberPlacement) return false;
            
            // Cannot move to same spot
            if (state.RobberPosition.Equals(NewPosition)) return false;

            // Target must be valid
            if (StealTargetPlayerId != -1)
            {
                // Verify target has a building on this tile
                if (StealTargetPlayerId == PlayerId) return false; // Can't steal from self
                
                var board = state.Board;
                if (!board.Tiles.ContainsKey(NewPosition)) return false;
                var tile = board.Tiles[NewPosition];
                
                bool hasBuilding = false;
                foreach(var v in tile.Vertices)
                {
                    if (v.OwnerID == StealTargetPlayerId)
                    {
                        hasBuilding = true;
                        break;
                    }
                }
                if (!hasBuilding) return false;

                // Verify target has Request
                var target = state.Players.FirstOrDefault(p => p.Id == StealTargetPlayerId);
                if (target == null) return false;
                if (target.ResourceCount() == 0) return false;
            }

            return true;
        }

        public override void Apply(Core.Game.GameState state)
        {
            state.RobberPosition = NewPosition;
            
            if (StealTargetPlayerId != -1)
            {
                var target = state.Players.First(p => p.Id == StealTargetPlayerId);
                var thief = state.Players.First(p => p.Id == PlayerId);
                
                // Steal Random
                // Get all resources in a flat list
                List<ResourceType> pool = new List<ResourceType>();
                foreach(var kvp in target.Resources)
                {
                    for(int i=0; i<kvp.Value; i++) pool.Add(kvp.Key);
                }
                
                if (pool.Count > 0)
                {
                    // Use a simple random here (GameState doesn't expose random, maybe add to Dice or pass in?)
                    // For now use System.Random
                    int idx = new Random().Next(pool.Count);
                    ResourceType stolen = pool[idx];
                    
                    target.RemoveResource(stolen, 1);
                    thief.AddResource(stolen, 1);
                    Console.WriteLine($"Stole {stolen} from {target.Name}");
                }
            }
            
            // End Phase -> Back to Action? Or just proceed.
            // Usually after 7 you move robber then continue turn.
            state.CurrentPhase = GamePhase.Action;
        }
    }


    public class BuyDevCardAction : GameAction
    {
        public BuyDevCardAction(int playerId) : base(playerId) { }

        public override bool IsValid(Core.Game.GameState state)
        {
            if (state.CurrentPhase != GamePhase.Action) return false;
            
            // Check Resources: 1 Ore, 1 Wool (Sheep), 1 Wheat
            var player = state.Players.First(p => p.Id == PlayerId);
            if (!player.HasResource(ResourceType.Ore, 1)) return false;
            if (!player.HasResource(ResourceType.Sheep, 1)) return false;
            if (!player.HasResource(ResourceType.Wheat, 1)) return false;

            // Check Deck
            if (state.DevCardDeck.Count == 0) return false;

            return true;
        }

        public override void Apply(Core.Game.GameState state)
        {
            var player = state.Players.First(p => p.Id == PlayerId);
            
            // Pay
            player.RemoveResource(ResourceType.Ore, 1);
            player.RemoveResource(ResourceType.Sheep, 1);
            player.RemoveResource(ResourceType.Wheat, 1);
            
            // Draw
            var card = state.DevCardDeck.Pop();
            player.HandDevCards.Add(card);
            
            Console.WriteLine($"{player.Name} bought a Development Card ({card})");
        }
    }

    public class PlayKnightAction : GameAction
    {
        public PlayKnightAction(int playerId) : base(playerId) { }

        public override bool IsValid(Core.Game.GameState state)
        {
            if (state.CurrentPhase != GamePhase.Action) return false;
            if (state.DevCardPlayedThisTurn) return false;
            
            var player = state.Players.First(p => p.Id == PlayerId);
            if (!player.HandDevCards.Contains(DevCardType.Knight)) return false;
            return true;
        }

        public override void Apply(Core.Game.GameState state)
        {
            var player = state.Players.First(p => p.Id == PlayerId);
            player.HandDevCards.Remove(DevCardType.Knight);
            player.KnightsPlayed++;
            
            state.DevCardPlayedThisTurn = true;
            
            // Trigger Robber Phase
            state.CurrentPhase = GamePhase.RobberPlacement;
            Console.WriteLine($"{player.Name} played Knight! Move the Robber. (Army Size: {player.ArmySize})");
        }
    }

    public class PlayYearOfPlentyAction : GameAction
    {
        public ResourceType R1 { get; }
        public ResourceType R2 { get; }

        public PlayYearOfPlentyAction(int playerId, ResourceType r1, ResourceType r2) : base(playerId) 
        {
            R1 = r1;
            R2 = r2;
        }

        public override bool IsValid(Core.Game.GameState state)
        {
            if (state.CurrentPhase != GamePhase.Action) return false;
            if (state.DevCardPlayedThisTurn) return false;
            
            var player = state.Players.First(p => p.Id == PlayerId);
            if (!player.HandDevCards.Contains(DevCardType.YearOfPlenty)) return false;
            return true;
        }

        public override void Apply(Core.Game.GameState state)
        {
            var player = state.Players.First(p => p.Id == PlayerId);
            player.HandDevCards.Remove(DevCardType.YearOfPlenty);
            player.AddResource(R1, 1);
            player.AddResource(R2, 1);
            state.DevCardPlayedThisTurn = true;
            Console.WriteLine($"{player.Name} played Year of Plenty (+{R1}, +{R2})");
        }
    }

    public class PlayMonopolyAction : GameAction
    {
        public ResourceType TargetResource { get; }

        public PlayMonopolyAction(int playerId, ResourceType targetResource) : base(playerId)
        {
            TargetResource = targetResource;
        }

        public override bool IsValid(Core.Game.GameState state)
        {
            if (state.CurrentPhase != GamePhase.Action) return false;
            if (state.DevCardPlayedThisTurn) return false;
            var player = state.Players.First(p => p.Id == PlayerId);
            if (!player.HandDevCards.Contains(DevCardType.Monopoly)) return false;
            return true;
        }

        public override void Apply(Core.Game.GameState state)
        {
            var player = state.Players.First(p => p.Id == PlayerId);
            player.HandDevCards.Remove(DevCardType.Monopoly);
            
            int totalStolen = 0;
            foreach(var victim in state.Players)
            {
                if (victim.Id == PlayerId) continue;
                int count = victim.GetResourceCount(TargetResource);
                if (count > 0)
                {
                    victim.RemoveResource(TargetResource, count);
                    totalStolen += count;
                }
            }
            player.AddResource(TargetResource, totalStolen);
            state.DevCardPlayedThisTurn = true;
            Console.WriteLine($"{player.Name} played Monopoly on {TargetResource} (Stole {totalStolen})");
        }
    }
    public class PlayRoadBuildingAction : GameAction
    {
        public PlayRoadBuildingAction(int playerId) : base(playerId) { }

        public override bool IsValid(Core.Game.GameState state)
        {
            if (state.CurrentPhase != GamePhase.Action) return false;
            var player = state.Players.First(p => p.Id == PlayerId);
            if (state.DevCardPlayedThisTurn) return false;
            if (!player.HandDevCards.Contains(DevCardType.RoadBuilding)) return false;
            return true;
        }

        public override void Apply(Core.Game.GameState state)
        {
            var player = state.Players.First(p => p.Id == PlayerId);
            player.HandDevCards.Remove(DevCardType.RoadBuilding);
            
            state.CurrentPhase = GamePhase.RoadBuilding;
            state.RoadBuildingRoadsPlaced = 0;
            state.DevCardPlayedThisTurn = true;
            Console.WriteLine($"{player.Name} played Road Building! Place 2 roads.");
        }
    }

    public class DiscardResourcesAction : GameAction
    {
        public Dictionary<ResourceType, int> ToDiscard { get; }

        public DiscardResourcesAction(int playerId, Dictionary<ResourceType, int> toDiscard) : base(playerId)
        {
            ToDiscard = toDiscard;
        }

        public override bool IsValid(Core.Game.GameState state)
        {
            if (state.CurrentPhase != GamePhase.Discarding) 
            {
                UnityEngine.Debug.Log("DiscardAction Invalid: Wrong Phase " + state.CurrentPhase);
                return false;
            }
            if (!state.PendingDiscards.Contains(PlayerId))
            {
                UnityEngine.Debug.Log($"DiscardAction Invalid: Player {PlayerId} not in PendingDiscards");
                return false;
            }

            var player = state.Players.FirstOrDefault(p => p.Id == PlayerId);
            if (player == null) return false;

            // Check if player has the resources
            foreach (var kvp in ToDiscard)
            {
                if (player.Resources[kvp.Key] < kvp.Value)
                {
                     UnityEngine.Debug.Log($"DiscardAction Invalid: Player has {player.Resources[kvp.Key]} {kvp.Key}, trying to discard {kvp.Value}");
                     return false;
                }
            }

            // Check count
            int currentTotal = player.ResourceCount();
            int required = currentTotal / 2;
            int discarding = ToDiscard.Values.Sum();

            if (discarding != required)
            {
                UnityEngine.Debug.Log($"DiscardAction Invalid: Discarding {discarding}, Required {required} (Total: {currentTotal})");
                return false;
            }

            return true;
        }

        public override void Apply(Core.Game.GameState state)
        {
            var player = state.Players.First(p => p.Id == PlayerId);
            
            foreach (var kvp in ToDiscard)
            {
                player.RemoveResource(kvp.Key, kvp.Value);
                // Return to Bank
                if (state.Bank.ContainsKey(kvp.Key))
                    state.Bank[kvp.Key] += kvp.Value;
            }
            
            state.PendingDiscards.Remove(PlayerId);
            Console.WriteLine($"{player.Name} discarded {ToDiscard.Values.Sum()} cards.");
            
            // Check if all done
            if (state.PendingDiscards.Count == 0)
            {
                state.CurrentPhase = GamePhase.RobberPlacement;
                Console.WriteLine("All discards complete. Phase -> RobberPlacement");
            }
        }
    }

    public class PlayVictoryPointCardAction : GameAction
    {
        public PlayVictoryPointCardAction(int playerId) : base(playerId) { }

        public override bool IsValid(Core.Game.GameState state)
        {
            if (state.CurrentPhase != GamePhase.Action) return false;
            if (state.DevCardPlayedThisTurn) return false;
            
            var player = state.Players.First(p => p.Id == PlayerId);
            if (!player.HandDevCards.Contains(DevCardType.VictoryPoint)) return false;
            return true;
        }

        public override void Apply(Core.Game.GameState state)
        {
            var player = state.Players.First(p => p.Id == PlayerId);
            player.HandDevCards.Remove(DevCardType.VictoryPoint);
            // In a real game you move to "PlayedCards" or just count it. 
            // For now, removing it effectively "reveals" it if we change how VP is calculated.
            // But wait, if I remove it, CalculateVictoryPoints must know about it.
            // I'll add a temporary list or simply keep it in hand but mark as played? 
            // The user wants it "played".
            // Implementation: Remove from Hand, Add to a played list?
            // Since I haven't added PlayedDevCards to Player yet, I'll do a workaround:
            // I will NOT remove it from hand here, just mark the action. 
            // WAIT, if I don't remove it, they can play it again?
            // Correct approach: Add PlayedDevCards to Player.cs FIRST.
            
            // Reverting to Plan: Add PlayedDevCards to Player.cs
            // For now, I'll assume that exists or I'll add it in next step.
            // To make this valid code, I'll add the property to Player.cs immediately after this tool call.
             player.PlayedDevCards.Add(DevCardType.VictoryPoint);
             
             state.DevCardPlayedThisTurn = true;
             Console.WriteLine($"{player.Name} revealed a Victory Point Card!");
        }
    }
}
