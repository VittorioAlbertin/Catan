using System.Collections.Generic;
using Core.Board;
using Core.Players;
using Core.Rules;

namespace Core.Game
{
    public class GameState
    {
        public BoardGraph Board { get; }
        public List<Player> Players { get; }
        public int CurrentPlayerIndex { get; set; }
        public GamePhase CurrentPhase { get; set; }
        public int TurnNumber { get; set; }
        public Dice Dice { get; }
        public int LastRoll { get; set; }
        public bool DevCardPlayedThisTurn { get; set; }
        public Dictionary<Core.Rules.ResourceType, int> Bank { get; private set; }

        public Player CurrentPlayer => Players[CurrentPlayerIndex];

        public GameState(List<Player> players, BoardGraph board, int seed)
        {
            Players = players;
            Board = board;
            Dice = new Dice(seed);
            CurrentPlayerIndex = 0;
            CurrentPhase = GamePhase.InitialPlacement;
            TurnNumber = 1;
            InitialPlacementStep = 0; // 0 = Settlement, 1 = Road
            
            // Find Desert for initial Robber
            RobberPosition = new HexCoord(0,0);
            foreach(var t in board.Tiles.Values)
            {
                if (t.Type == TileType.Desert)
                {
                    RobberPosition = t.Coord;
                    break;
                }
            }
            
            // Initialize Bank (19 of each)
            Bank = new Dictionary<ResourceType, int>();
            Bank[ResourceType.Brick] = 19;
            Bank[ResourceType.Wood] = 19;
            Bank[ResourceType.Wheat] = 19;
            Bank[ResourceType.Sheep] = 19;
            Bank[ResourceType.Ore] = 19;
        }

        // Initial Placement Specific State
        public int InitialPlacementStep { get; set; } 
        public VertexKey InitialPlacementSettlement { get; set; }
        public HexCoord RobberPosition { get; set; }
        public int RoadBuildingRoadsPlaced { get; set; } // Tracks 0, 1, 2 for the dev card
        
        // Dev Cards
        public Stack<DevCardType> DevCardDeck { get; set; } = new Stack<DevCardType>();
        
        // Robber State
        public HashSet<int> PendingDiscards { get; set; } = new HashSet<int>();

        // Victory State
        public int LongestRoadOwnerId { get; set; } = -1;
        public int LargestArmyOwnerId { get; set; } = -1;
    }
}
