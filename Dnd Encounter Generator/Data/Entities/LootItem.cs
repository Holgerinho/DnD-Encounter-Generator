namespace Dnd_Encounter_Generator.Data.Entities;

public class LootItem
{
    public int Id { get; set; }

    public string Name { get; set; } = "";
    public string Description { get; set; } = "";
    public int Value { get; set; }
    public string Rarity { get; set; } = "";
    public bool AttunementRequired { get; set; }
    public bool IsOfficial { get; set; } = true;
}
