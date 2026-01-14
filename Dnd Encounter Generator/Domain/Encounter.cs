using System.Collections.Generic;
using Dnd_Encounter_Generator.Data.Entities;

namespace Dnd_Encounter_Generator.Domain
{
    public class Encounter
    {
        // Params user chose (for printing + later logic)
        public int PartySize { get; set; }
        public int PartyLevel { get; set; }
        public string Difficulty { get; set; } = "Easy";
        public int TotalXpReward { get; set; }
        
        public string DebugLog { get; set; } = "";


        // Loot settings (MVP)
        public string LootMode { get; set; } = "No loot"; // "No loot" | "Normal loot" | "Gold only"
        public bool MagicItemsAllowed { get; set; }

        // Results
        public List<Monster> Monsters { get; set; } = new();
        public List<LootItem> Loot { get; set; } = new();
        public int Gold { get; set; } = 0;
        public int Silver { get; set; } = 0;
    }
}
