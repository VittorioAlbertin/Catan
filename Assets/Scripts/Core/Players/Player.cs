using System.Collections.Generic;
using Core.Rules;

namespace Core.Players
{
    public class Player
    {
        public int Id { get; }
        public string Name { get; }
        public Dictionary<ResourceType, int> Resources { get; } = new Dictionary<ResourceType, int>();
        public List<DevCardType> HandDevCards { get; } = new List<DevCardType>();
        public List<DevCardType> PlayedDevCards { get; } = new List<DevCardType>();
        public int KnightsPlayed { get; set; } = 0;
        public int ArmySize => KnightsPlayed;

        // Piece Limits
        public int SettlementsRemaining { get; set; } = 5;
        public int CitiesRemaining { get; set; } = 4;
        public int RoadsRemaining { get; set; } = 15;
        
        // Ports
        public HashSet<Core.Rules.PortType> OwnedPorts { get; } = new HashSet<Core.Rules.PortType>();
        
        public int GetTradeRatio(Core.Rules.ResourceType type)
        {
             // Check Specific 2:1
             if (type == Core.Rules.ResourceType.Brick && OwnedPorts.Contains(Core.Rules.PortType.Brick2to1)) return 2;
             if (type == Core.Rules.ResourceType.Wood && OwnedPorts.Contains(Core.Rules.PortType.Wood2to1)) return 2;
             if (type == Core.Rules.ResourceType.Wheat && OwnedPorts.Contains(Core.Rules.PortType.Wheat2to1)) return 2;
             if (type == Core.Rules.ResourceType.Ore && OwnedPorts.Contains(Core.Rules.PortType.Ore2to1)) return 2;
             if (type == Core.Rules.ResourceType.Sheep && OwnedPorts.Contains(Core.Rules.PortType.Sheep2to1)) return 2;
             
             // Check Generic 3:1
             if (OwnedPorts.Contains(Core.Rules.PortType.Generic3to1)) return 3;
             
             // Default
             return 4;
        }

        public Player(int id, string name)
        {
            Id = id;
            Name = name;
            Resources[ResourceType.Wood] = 0;
            Resources[ResourceType.Brick] = 0;
            Resources[ResourceType.Sheep] = 0;
            Resources[ResourceType.Wheat] = 0;
            Resources[ResourceType.Ore] = 0;
        }

        public void AddResource(ResourceType type, int amount)
        {
            if (type == ResourceType.None) return;
            Resources[type] += amount;
        }

        public bool HasResource(ResourceType type, int amount)
        {
             if (type == ResourceType.None) return true;
             return Resources[type] >= amount;
        }

        public void RemoveResource(ResourceType type, int amount)
        {
            if (type == ResourceType.None) return;
            Resources[type] -= amount;
        }

        public int GetResourceCount(ResourceType type)
        {
            if (Resources.TryGetValue(type, out int count)) return count;
            return 0;
        }

        public int ResourceCount()
        {
            int total = 0;
            foreach (var kvp in Resources)
            {
                total += kvp.Value;
            }
            return total;
        }
    }
}
