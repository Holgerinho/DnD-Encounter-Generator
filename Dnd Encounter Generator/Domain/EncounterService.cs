using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.EntityFrameworkCore;
using Dnd_Encounter_Generator.Data;
using Dnd_Encounter_Generator.Data.Entities;
using Dnd_Encounter_Generator.Domain;

namespace Dnd_Encounter_Generator.Services
{
    public class EncounterService
    {
        private readonly AppDbContextFactory _factory = new();

        // STEP 1: Budget type (nested)
        private readonly record struct XpBudget(int TargetXp, int MinAdjustedXp, int MaxAdjustedXp);

        // =========================================================
        // STEP 2: Helper methods (budget + window)  (NO DB HERE)
        // =========================================================
        private int GetPerPlayerThreshold(int partyLevel, string difficulty)
        {
            var diff = (difficulty ?? "Easy").Trim().ToLowerInvariant();

            return partyLevel switch
            {
                1 => diff switch { "easy" => 25, "medium" => 50, "hard" => 75, "deadly" => 100, _ => 50 },
                2 => diff switch { "easy" => 50, "medium" => 100, "hard" => 150, "deadly" => 200, _ => 100 },
                3 => diff switch { "easy" => 75, "medium" => 150, "hard" => 225, "deadly" => 400, _ => 150 },
                _ => diff switch { "easy" => 25, "medium" => 50, "hard" => 75, "deadly" => 100, _ => 50 }
            };
        }

        private XpBudget GetXpBudget(int partySize, int partyLevel, string difficulty)
        {
            partySize = Math.Clamp(partySize, 1, 10);
            partyLevel = Math.Clamp(partyLevel, 1, 3);

            var perPlayer = GetPerPlayerThreshold(partyLevel, difficulty);
            var target = perPlayer * partySize;

            var min = (int)Math.Floor(target * 0.85);
            var max = (int)Math.Ceiling(target * 1.15);

            return new XpBudget(target, min, max);
        }

        // =========================================================
        // STEP 3: Monster count multiplier + Adjusted XP (NO DB HERE)
        // =========================================================
        private double GetMonsterCountMultiplier(int monsterCount)
        {
            if (monsterCount <= 1) return 1.0;
            if (monsterCount == 2) return 1.5;
            if (monsterCount >= 3 && monsterCount <= 6) return 2.0;
            if (monsterCount >= 7 && monsterCount <= 10) return 2.5;
            if (monsterCount >= 11 && monsterCount <= 14) return 3.0;
            return 4.0; // 15+
        }

        private int CalculateAdjustedXp(int baseXpSum, int monsterCount)
        {
            var mult = GetMonsterCountMultiplier(monsterCount);
            return (int)Math.Round(baseXpSum * mult);
        }

        // =========================================================
        // STEP 3 (continued): Monster selection method (DB + loop)
        // =========================================================

        /// <summary>
        /// Prio 2 monsters: pick monsters until Adjusted XP lands inside target ±15% window.
        /// - TotalXpReward = base XP sum (reward)
        /// - adjusted XP is used only for balancing (you can print it in the UI later)
        /// </summary>
        public Encounter CreateEncounterMonstersByBudget(
            int partySize,
            int partyLevel,
            string difficulty,
            string lootMode = "No loot",
            bool magicItemsAllowed = false)
        {
            var budget = GetXpBudget(partySize, partyLevel, difficulty);

            using var db = _factory.CreateDbContext();

            // Pool: ALL monsters for now (filters later)
            var pool = db.Monsters
                .AsNoTracking()
                .ToList();

            if (pool.Count == 0)
                throw new InvalidOperationException("No monsters found in database.");

            var selected = PickMonstersToMatchBudget(pool, budget, out var baseXp, out var adjustedXp);

            // Build encounter (store base XP reward; adjusted XP can be shown in ResultText for debug)
            return new Encounter
            {
                PartySize = partySize,
                PartyLevel = partyLevel,
                Difficulty = difficulty,
                LootMode = lootMode,
                MagicItemsAllowed = magicItemsAllowed,
                Monsters = selected,
                TotalXpReward = baseXp,
                Gold = 0
            };
        }

        /// <summary>
        /// Core selection loop:
        /// - keep adding monsters while adjusted XP <= Max
        /// - stop when adjusted XP is within [Min, Max]
        /// - safety: limited attempts; fallback to best-so-far under Max
        /// </summary>
        private List<Monster> PickMonstersToMatchBudget(
            List<Monster> pool,
            XpBudget budget,
            out int baseXp,
            out int adjustedXp)
        {
            var rng = new Random();

            var chosen = new List<Monster>();
            var bestSoFar = new List<Monster>();
            var bestAdjusted = 0;
            var bestBase = 0;

            baseXp = 0;
            adjustedXp = 0;

            const int maxAttempts = 500;
            var attempts = 0;

            while (attempts < maxAttempts)
            {
                attempts++;

                var pick = pool[rng.Next(pool.Count)];

                // Tentative add
                var newBase = baseXp + pick.XP;
                var newCount = chosen.Count + 1;
                var newAdjusted = CalculateAdjustedXp(newBase, newCount);

                // If we bust the max, reject and try another monster
                if (newAdjusted > budget.MaxAdjustedXp)
                    continue;

                // Accept the pick
                chosen.Add(pick);
                baseXp = newBase;
                adjustedXp = newAdjusted;

                // Track best-so-far (highest adjusted XP <= max)
                if (adjustedXp > bestAdjusted)
                {
                    bestAdjusted = adjustedXp;
                    bestBase = baseXp;
                    bestSoFar = new List<Monster>(chosen);
                }

                // Success: inside window
                if (adjustedXp >= budget.MinAdjustedXp && adjustedXp <= budget.MaxAdjustedXp)
                    return chosen;

                // Otherwise we’re still below min → keep building
            }

            // Fallback: return best-so-far under max
            baseXp = bestBase;
            adjustedXp = bestAdjusted;
            return bestSoFar.Count > 0 ? bestSoFar : new List<Monster> { pool[rng.Next(pool.Count)] };
        }

        // =========================================================
        // Existing Prio 1 methods (unchanged)
        // =========================================================
        public Encounter CreateTestEncounterWithRandomMonsters(
            int partySize,
            int partyLevel,
            string difficulty,
            string lootMode,
            bool magicItemsAllowed,
            int monsterCount = 3)
        {
            using var db = _factory.CreateDbContext();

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
                TotalXpReward = 0
            };
        }
    }
}
