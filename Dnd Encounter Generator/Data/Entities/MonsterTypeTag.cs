using Dnd_Encounter_Generator.Data.Junctions;

namespace Dnd_Encounter_Generator.Data.Entities;

public class MonsterTypeTag
{
    public int Id { get; set; }
    public string Name { get; set; } = "";

    public ICollection<MonsterTypeJT> Monsters { get; set; } = new List<MonsterTypeJT>();
}
