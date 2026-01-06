using Dnd_Encounter_Generator.Data.Junctions;

namespace Dnd_Encounter_Generator.Data.Entities;

public class Monster
{
    public int Id { get; set; }                 // PK, auto-inc (EF convention)

    public string Name { get; set; } = "";      // nvarchar
    public int XP { get; set; }                 // int
    public int AC { get; set; }     // eller int? om du vill kunna vara tom
    public int HP { get; set; }

    // EF Core navigation (inte kolumner)
    public ICollection<MonsterEnvironmentJT> Environments { get; set; } = new List<MonsterEnvironmentJT>();
    public ICollection<MonsterTypeJT> Types { get; set; } = new List<MonsterTypeJT>();
}
