using Dnd_Encounter_Generator.Data.Junctions;

namespace Dnd_Encounter_Generator.Data.Entities;

public class EnvironmentTag
{
    public int Id { get; set; }
    public string Name { get; set; } = "";

    public ICollection<MonsterEnvironmentJT> Monsters { get; set; } = new List<MonsterEnvironmentJT>();
}
