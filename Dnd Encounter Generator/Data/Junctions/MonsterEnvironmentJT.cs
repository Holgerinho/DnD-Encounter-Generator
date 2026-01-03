using Dnd_Encounter_Generator.Data.Entities;

namespace Dnd_Encounter_Generator.Data.Junctions;

public class MonsterEnvironmentJT
{
    public int MonsterId { get; set; }
    public Monster Monster { get; set; } = null!;

    public int EnvironmentTagId { get; set; }
    public EnvironmentTag EnvironmentTag { get; set; } = null!;
}
