using System;

namespace Chronogrove.Shared
{
    public enum BiomeType
    {
        Void = 0,
        Bedrock = 1,
        AridSoil = 2,
        FertileSoil = 3,
        LushMeadow = 4,
        Forest = 5,
        Wetland = 6,
        Scorched = 7,
        Permafrost = 8,
        VolcanicBasalt = 9,
        AncientRuins = 10
    }

    public enum StructureType
    {
        None = 0,
        Aqueduct = 1,
        Cistern = 2,
        Waterwheel = 3,
        SunSpire = 4,
        WindTurbine = 5,
        RelayPylon = 6,
        SeedShrine = 7,
        MistCondenser = 8,
        ThermalSpire = 9,
        StoneBarrier = 10,
        SkyBridge = 11,
        AncientSpring = 100,
        Settlement = 101,
        AncientMonolith = 102,
        WildlifeHabitat = 103,
        VolcanicVent = 104
    }

    public enum StructureOwnership
    {
        None = 0,
        PuzzleImmutable = 1,
        PuzzleRemovable = 2,
        PlayerOwned = 3
    }

    public enum ActionErrorCode
    {
        NONE = 0,
        ERR_ACTION_LIMIT_EXCEEDED = 1,
        ERR_INVALID_ACTION_TYPE = 2,
        ERR_INVALID_FIELD_VALUE = 3,
        ERR_TILE_OUT_OF_BOUNDS = 4,
        ERR_INVALID_ROTATION = 5,
        ERR_INVALID_STRUCTURE_TYPE = 6,
        ERR_TILE_OCCUPIED = 7,
        ERR_TILE_EMPTY = 8,
        ERR_VOID_PLACEMENT_FORBIDDEN = 9,
        ERR_SKYBRIDGE_REQUIRES_VOID = 10,
        ERR_INSUFFICIENT_INVENTORY = 11,
        ERR_INSUFFICIENT_AP = 12,
        ERR_STRUCTURE_NOT_REMOVABLE = 13,
        ERR_STRUCTURE_NOT_ROTATABLE = 14,
        ERR_VOID_TERRAFORM_FORBIDDEN = 15,
        ERR_ELEVATION_TOO_LOW = 16
    }

    public readonly struct RuleSetVersion : IEquatable<RuleSetVersion>
    {
        public const int CURRENT_SCHEMA_VERSION = 1;
        public const int CURRENT_HASH_VERSION = 1;
        public const string CURRENT_RULES_VERSION = "1.0.0";
        public const int MAX_ACTIONS = 64;

        public int Major { get; }
        public int Minor { get; }
        public int Patch { get; }
        public string Raw { get; }

        public RuleSetVersion(int major, int minor, int patch, string raw)
        {
            Major = major;
            Minor = minor;
            Patch = patch;
            Raw = raw;
        }

        public static bool TryParse(string raw, out RuleSetVersion version)
        {
            version = default;
            if (string.IsNullOrEmpty(raw)) return false;
            string[] parts = raw.Split('.');
            if (parts.Length != 3) return false;
            if (!int.TryParse(parts[0], out int maj) || maj < 0) return false;
            if (!int.TryParse(parts[1], out int min) || min < 0) return false;
            if (!int.TryParse(parts[2], out int pat) || pat < 0) return false;
            version = new RuleSetVersion(maj, min, pat, raw);
            return true;
        }

        public bool Equals(RuleSetVersion other) => Major == other.Major && Minor == other.Minor && Patch == other.Patch;
        public override bool Equals(object obj) => obj is RuleSetVersion other && Equals(other);
        public override int GetHashCode() => HashCode.Combine(Major, Minor, Patch);
    }

    public readonly struct StructureDefinition
    {
        public StructureType StructureType { get; }
        public string Name { get; }
        public int ApCost { get; }
        public bool PlayerPlaceable { get; }
        public bool RequiresVoid { get; }
        public bool ConductsEnergy { get; }
        public int EnergyDemand { get; }

        public StructureDefinition(
            StructureType structureType,
            string name,
            int apCost,
            bool playerPlaceable,
            bool requiresVoid,
            bool conductsEnergy,
            int energyDemand)
        {
            StructureType = structureType;
            Name = name;
            ApCost = apCost;
            PlayerPlaceable = playerPlaceable;
            RequiresVoid = requiresVoid;
            ConductsEnergy = conductsEnergy;
            EnergyDemand = energyDemand;
        }
    }
}
