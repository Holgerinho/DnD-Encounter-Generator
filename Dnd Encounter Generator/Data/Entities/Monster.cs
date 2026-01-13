using System.ComponentModel.DataAnnotations.Schema;
using Dnd_Encounter_Generator.Data.Junctions;

namespace Dnd_Encounter_Generator.Data.Entities;

public class Monster
{
    // === Database Properties ===
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public int XP { get; set; }
    public int AC { get; set; }
    public int HP { get; set; }
    public string? Description { get; set; }
    public bool IsOfficial { get; set; } = true;

    // === Navigation Properties (EF Core) ===
    public ICollection<MonsterEnvironmentJT> Environments { get; set; } = new List<MonsterEnvironmentJT>();
    public ICollection<MonsterTypeJT> Types { get; set; } = new List<MonsterTypeJT>();

    // === Computed Bool Properties för Environment Tags ===
    // Dessa är INTE kolumner i databasen - de läser/skriver till navigation collections

    [NotMapped]
    public bool EnvArctic
    {
        get => Environments.Any(e => e.EnvironmentTag?.Name == "Arctic");
        set => UpdateEnvironment("Arctic", value);
    }

    [NotMapped]
    public bool EnvCoast
    {
        get => Environments.Any(e => e.EnvironmentTag?.Name == "Coast");
        set => UpdateEnvironment("Coast", value);
    }

    [NotMapped]
    public bool EnvDesert
    {
        get => Environments.Any(e => e.EnvironmentTag?.Name == "Desert");
        set => UpdateEnvironment("Desert", value);
    }

    [NotMapped]
    public bool EnvForest
    {
        get => Environments.Any(e => e.EnvironmentTag?.Name == "Forest");
        set => UpdateEnvironment("Forest", value);
    }

    [NotMapped]
    public bool EnvGrassland
    {
        get => Environments.Any(e => e.EnvironmentTag?.Name == "Grassland");
        set => UpdateEnvironment("Grassland", value);
    }

    [NotMapped]
    public bool EnvHill
    {
        get => Environments.Any(e => e.EnvironmentTag?.Name == "Hill");
        set => UpdateEnvironment("Hill", value);
    }

    [NotMapped]
    public bool EnvMountain
    {
        get => Environments.Any(e => e.EnvironmentTag?.Name == "Mountain");
        set => UpdateEnvironment("Mountain", value);
    }

    [NotMapped]
    public bool EnvSwamp
    {
        get => Environments.Any(e => e.EnvironmentTag?.Name == "Swamp");
        set => UpdateEnvironment("Swamp", value);
    }

    [NotMapped]
    public bool EnvUnderdark
    {
        get => Environments.Any(e => e.EnvironmentTag?.Name == "Underdark");
        set => UpdateEnvironment("Underdark", value);
    }

    [NotMapped]
    public bool EnvUnderwater
    {
        get => Environments.Any(e => e.EnvironmentTag?.Name == "Underwater");
        set => UpdateEnvironment("Underwater", value);
    }

    [NotMapped]
    public bool EnvUrban
    {
        get => Environments.Any(e => e.EnvironmentTag?.Name == "Urban");
        set => UpdateEnvironment("Urban", value);
    }

    // === Computed Bool Properties för Monster Type Tags ===

    [NotMapped]
    public bool TagAberration
    {
        get => Types.Any(t => t.MonsterTypeTag?.Name == "Aberration");
        set => UpdateMonsterType("Aberration", value);
    }

    [NotMapped]
    public bool TagBeast
    {
        get => Types.Any(t => t.MonsterTypeTag?.Name == "Beast");
        set => UpdateMonsterType("Beast", value);
    }

    [NotMapped]
    public bool TagCelestial
    {
        get => Types.Any(t => t.MonsterTypeTag?.Name == "Celestial");
        set => UpdateMonsterType("Celestial", value);
    }

    [NotMapped]
    public bool TagConstruct
    {
        get => Types.Any(t => t.MonsterTypeTag?.Name == "Construct");
        set => UpdateMonsterType("Construct", value);
    }

    [NotMapped]
    public bool TagDragon
    {
        get => Types.Any(t => t.MonsterTypeTag?.Name == "Dragon");
        set => UpdateMonsterType("Dragon", value);
    }

    [NotMapped]
    public bool TagElemental
    {
        get => Types.Any(t => t.MonsterTypeTag?.Name == "Elemental");
        set => UpdateMonsterType("Elemental", value);
    }

    [NotMapped]
    public bool TagFey
    {
        get => Types.Any(t => t.MonsterTypeTag?.Name == "Fey");
        set => UpdateMonsterType("Fey", value);
    }

    [NotMapped]
    public bool TagFiend
    {
        get => Types.Any(t => t.MonsterTypeTag?.Name == "Fiend");
        set => UpdateMonsterType("Fiend", value);
    }

    [NotMapped]
    public bool TagGiant
    {
        get => Types.Any(t => t.MonsterTypeTag?.Name == "Giant");
        set => UpdateMonsterType("Giant", value);
    }

    [NotMapped]
    public bool TagHumanoid
    {
        get => Types.Any(t => t.MonsterTypeTag?.Name == "Humanoid");
        set => UpdateMonsterType("Humanoid", value);
    }

    [NotMapped]
    public bool TagMonstrosity
    {
        get => Types.Any(t => t.MonsterTypeTag?.Name == "Monstrosity");
        set => UpdateMonsterType("Monstrosity", value);
    }

    [NotMapped]
    public bool TagOoze
    {
        get => Types.Any(t => t.MonsterTypeTag?.Name == "Ooze");
        set => UpdateMonsterType("Ooze", value);
    }

    [NotMapped]
    public bool TagPlant
    {
        get => Types.Any(t => t.MonsterTypeTag?.Name == "Plant");
        set => UpdateMonsterType("Plant", value);
    }

    [NotMapped]
    public bool TagUndead
    {
        get => Types.Any(t => t.MonsterTypeTag?.Name == "Undead");
        set => UpdateMonsterType("Undead", value);
    }

    // === Helper Methods ===

    private void UpdateEnvironment(string environmentName, bool shouldAdd)
    {
        var existing = Environments.FirstOrDefault(e => e.EnvironmentTag?.Name == environmentName);

        if (shouldAdd && existing == null)
        {
            var envTag = new EnvironmentTag { Name = environmentName };
            Environments.Add(new MonsterEnvironmentJT
            {
                Monster = this,
                EnvironmentTag = envTag
            });
        }
        else if (!shouldAdd && existing != null)
        {
            Environments.Remove(existing);
        }
    }

    private void UpdateMonsterType(string typeName, bool shouldAdd)
    {
        var existing = Types.FirstOrDefault(t => t.MonsterTypeTag?.Name == typeName);

        if (shouldAdd && existing == null)
        {
            var typeTag = new MonsterTypeTag { Name = typeName };
            Types.Add(new MonsterTypeJT
            {
                Monster = this,
                MonsterTypeTag = typeTag
            });
        }
        else if (!shouldAdd && existing != null)
        {
            Types.Remove(existing);
        }
    }
}