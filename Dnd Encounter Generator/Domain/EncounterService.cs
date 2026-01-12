using System;
using System.Linq;
using Microsoft.EntityFrameworkCore;
using Dnd_Encounter_Generator.Data;
using Dnd_Encounter_Generator.Domain;

namespace Dnd_Encounter_Generator.Services
{
    public class EncounterService
    {
        private readonly AppDbContextFactory _factory = new();

        public Encounter CreateTestEncounterWithRandomMonsters(
            int partySize,
            int partyLevel,
            string difficulty,
            string lootMode,
            bool magicItemsAllowed,
            int monsterCount = 3)
        {
            using var db = _factory.CreateDbContext();

            // SQL Server: OrderBy(Guid.NewGuid()) translates to ORDER BY NEWID()
            var monsters = db.Monsters
                 .AsNoTracking()
                 .OrderBy(_ => Guid.NewGuid())
                 .Take(monsterCount)
                 .ToList();

            var totalXp = monsters.Sum(m => m.XP);

            return new Encounter
            {
                PartySize = partySize,
                PartyLevel = partyLevel,
                Difficulty = difficulty,
                LootMode = lootMode,
                MagicItemsAllowed = magicItemsAllowed,
                Monsters = monsters,
                TotalXpReward = totalXp,
                Gold = 0
            };
        }

        public Encounter CreateTestEncounterWithRandomLoot(
            int partySize,
            int partyLevel,
            string difficulty,
            string lootMode,
            bool magicItemsAllowed,
            int lootCount = 3)
        {
            using var db = _factory.CreateDbContext();

            var loot = db.LootItems
                .AsNoTracking()
                .OrderBy(_ => Guid.NewGuid())
                .Take(lootCount)
                .ToList();

            return new Encounter
            {
                PartySize = partySize,
                PartyLevel = partyLevel,
                Difficulty = difficulty,
                LootMode = lootMode,
                MagicItemsAllowed = magicItemsAllowed,
                Loot = loot,
                Gold = 0,
                TotalXpReward = 0 // loot-only test
            };
        }

    }
}
