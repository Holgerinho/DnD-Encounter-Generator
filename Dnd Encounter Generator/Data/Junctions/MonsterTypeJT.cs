using Dnd_Encounter_Generator.Data.Entities;

namespace Dnd_Encounter_Generator.Data.Junctions;

public class MonsterTypeJT
{
    public int MonsterId { get; set; }
    public Monster Monster { get; set; } = null!;

    public int MonsterTypeTagId { get; set; }
    public MonsterTypeTag MonsterTypeTag { get; set; } = null!;
}
