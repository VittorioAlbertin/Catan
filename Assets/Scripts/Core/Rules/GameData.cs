using System;
using System.Collections.Generic;

namespace Core.Rules
{
    public enum ResourceType
    {
        None,
        Wood,
        Brick,
        Sheep,
        Wheat,
        Ore
    }

    public enum BuildingType
    {
        None,
        Settlement,
        City
    }

    public enum GamePhase
    {
        InitialPlacement,
        DiceRoll,
        Discarding,
        Action,
        RobberPlacement,
        RoadBuilding,
        EndTurn,
        GameOver
    }

    public enum TileType
    {
        Desert,
        Hills,
        Forest,
        Pasture,
        Field,
        Mountain
    }

    public enum DevCardType
    {
        Knight,
        VictoryPoint,
        RoadBuilding,
        YearOfPlenty,
        Monopoly
    }

    public enum PortType
    {
        None,
        Generic3to1,
        Brick2to1,
        Wood2to1,
        Wheat2to1,
        Ore2to1,
        Sheep2to1
    }
}
