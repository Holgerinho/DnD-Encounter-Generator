using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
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
        // DEBUG helpers
        // =========================================================
        private string BuildDebugHeader(int partySize, int partyLevel, string difficulty, XpBudget budget)
        {
            return
                "=== XP BUDGET ===\n" +
                $"Party: {partySize} players @ level {partyLevel}\n" +
                $"Difficulty: {difficulty}\n" +
                $"Base XP target: {budget.TargetXp}\n" +
                $"Accepted window: {budget.MinAdjustedXp} - {budget.MaxAdjustedXp} (±15%)\n\n";
        }

        private string BuildDebugFooter(List<Monster> chosen, int baseXp, int adjustedXp, string stopReason)
        {
            var mult = GetMonsterCountMultiplier(chosen.Count);

            var sb = new StringBuilder();
            sb.AppendLine("=== RESULT ===");
            sb.AppendLine($"Monsters picked: {chosen.Count}");
            sb.AppendLine($"Multiplier applied: x{mult:0.0}");
            sb.AppendLine($"Base XP total (reward): {baseXp}");
            sb.AppendLine($"Adjusted XP total (difficulty): {adjustedXp}");
            sb.AppendLine($"STOP: {stopReason}");
            sb.AppendLine();

            sb.AppendLine("=== MONSTERS ===");
            if (chosen.Count == 0)
            {
                sb.AppendLine("(none)");
            }
            else
            {
                foreach (var m in chosen)
                    sb.AppendLine($"- {m.Name} (XP {m.XP})");
            }

            return sb.ToString();
        }

        // =========================================================
        // STEP 3 (continued): Monster selection method (DB + loop)
        // =========================================================

        /// <summary>
        /// Prio 2 monsters: pick monsters until Adjusted XP lands inside target ±15% window.
        /// - TotalXpReward = base XP sum (reward)
        /// - Encounter.DebugLog = human-readable explanation of what happened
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

            var selected = PickMonstersToMatchBudget(pool, budget, out var baseXp, out var adjustedXp, out var stopReason);

            // Build encounter
            var encounter = new Encounter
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

            // DEBUG LOG (you added DebugLog in Encounter.cs in step 1)
            encounter.DebugLog =
                BuildDebugHeader(partySize, partyLevel, difficulty, budget) +
                BuildDebugFooter(selected, baseXp, adjustedXp, stopReason);

            return encounter;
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
            out int adjustedXp,
            out string stopReason)
        {
            var rng = new Random();

            var chosen = new List<Monster>();
            var bestSoFar = new List<Monster>();
            var bestAdjusted = 0;
            var bestBase = 0;

            baseXp = 0;
            adjustedXp = 0;
            stopReason = "Not started";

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
                {
                    stopReason = $"Adjusted XP within window after {attempts} attempts ✔";
                    return chosen;
                }

                // Otherwise we’re still below min → keep building
            }

            // Fallback: return best-so-far under max
            baseXp = bestBase;
            adjustedXp = bestAdjusted;

            if (bestSoFar.Count > 0)
            {
                stopReason = $"Fallback: max attempts reached ({maxAttempts}). Returning best-so-far under Max.";
                return bestSoFar;
            }

            // Super edge fallback (should basically never happen)
            var single = new List<Monster> { pool[rng.Next(pool.Count)] };
            baseXp = single[0].XP;
            adjustedXp = CalculateAdjustedXp(baseXp, 1);
            stopReason = $"Fallback: no valid combo found, returning 1 random monster.";
            return single;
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
