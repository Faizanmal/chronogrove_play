using System;

namespace Chronogrove.Shared
{
    [Serializable]
    public class InitialEnvironmentDto
    {
        public int baseTemperature;
        public int windDirection;
        public int windSpeed;
        public int sunlight;
        public int precipitation;
        public int evaporationRate;
        public int ashDensity;
    }

    [Serializable]
    public class InventoryEntryDto
    {
        public int structureType;
        public int count;
    }

    [Serializable]
    public class InitialTileDto
    {
        public int q;
        public int r;
        public int elevation;
        public int biome;
        public int structureType;
        public int structureOwnership;
        public int structureRotation;
        public int water;
        public int moisture;
        public int fertility;
        public int temperature;
        public int fire;
        public int blight;
        public int biodiversity;
        public int storedWater;
        public int stability;
    }

    [Serializable]
    public class ScheduledEventDto
    {
        public string id;
        public int tick;
        public int eventType;
        public int tileIndex;
        public int paramA;
        public int paramB;
        public int duration;
    }

    [Serializable]
    public class VictoryObjectiveDto
    {
        public string id;
        public int objectiveType;
        public int targetTileIndex;
        public int threshold;
    }

    [Serializable]
    public class PuzzleDefinition
    {
        public int schemaVersion;
        public string rulesVersion;
        public string puzzleId;
        public int radius;
        public int totalTicks;
        public int maxAP;
        public long seed;
        public InitialEnvironmentDto initialEnvironment;
        public InventoryEntryDto[] inventory;
        public InitialTileDto[] tiles;
        public ScheduledEventDto[] events;
        public VictoryObjectiveDto[] objectives;
    }

    [Serializable]
    public class PlayerAction
    {
        public string type;
        public int tileIndex;
        public int structureType;
        public int rotation;

        public static PlayerAction Place(int tileIndex, StructureType structureType, int rotation) =>
            new PlayerAction { type = "place", tileIndex = tileIndex, structureType = (int)structureType, rotation = rotation };

        public static PlayerAction Remove(int tileIndex) =>
            new PlayerAction { type = "remove", tileIndex = tileIndex };

        public static PlayerAction Rotate(int tileIndex, int rotation) =>
            new PlayerAction { type = "rotate", tileIndex = tileIndex, rotation = rotation };

        public static PlayerAction Carve(int tileIndex) =>
            new PlayerAction { type = "carve", tileIndex = tileIndex };
    }

    [Serializable]
    public class ActionSequence
    {
        public int schemaVersion;
        public string rulesVersion;
        public string puzzleId;
        public PlayerAction[] actions;
    }

    [Serializable]
    public class ScoreBreakdown
    {
        public int baseVictory;
        public int efficiency;
        public int biodiversity;
        public int vegetation;
        public int infrastructure;
        public int synergy;
    }
}
