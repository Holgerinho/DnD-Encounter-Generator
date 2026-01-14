// File: Services/EncounterService.cs
// PRIO 2: Monsters by XP budget (adjusted XP) + Loot from base XP reward (1 XP = 1 sp)
// - Loot modes:
//   - "No loot"   => none
//   - "Gold only" => all coins (converted to gp/sp)
//   - "Normal loot" => 50..100% items + rest coins, leftover item budget spills to coins
// - DebugLog gets appended with both monsters + loot explanation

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
        // STEP 2.5: Currency helpers (NO DB HERE)
        // 1 XP = 1 Silver (sp)
        // 1 Gold (gp) = 10 Silver (sp)
        // =========================================================
        private void ConvertSilverToGoldSilver(int totalSilver, out int gold, out int silver)
        {
            if (totalSilver < 0) totalSilver = 0;
            gold = totalSilver / 10;
            silver = totalSilver % 10;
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
        // DEBUG helpers (monsters)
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
        // STEP 4/5/6: LOOT (PRIO 2) - Option A
        // Model: 1 XP = 1 sp
        // - Gold only  => all coins
        // - Normal loot => random 50..100% items, rest coins
        // - Item picking uses a window (default 10 sp). Leftover spills to coins.
        // =========================================================

        private const int ItemWindowSilver = 10;

        private int RollItemPercent(Random rng) => rng.Next(50, 101); // inclusive 50..100

        private List<LootItem> PickLootItemsBySilverBudget(
            List<LootItem> pool,
            int targetSilver,
            int windowSilver,
            out int usedSilver,
            out int leftoverSilver,
            out string stopReason)
        {
            usedSilver = 0;
            leftoverSilver = Math.Max(0, targetSilver);
            stopReason = "Not started";

            var chosen = new List<LootItem>();
            if (targetSilver <= 0 || pool.Count == 0)
            {
                stopReason = "No items budget or empty loot pool.";
                return chosen;
            }

            var rng = new Random();
            const int maxAttempts = 500;
            var attempts = 0;

            while (attempts < maxAttempts)
            {
                attempts++;

                // Close enough => stop; leftover becomes coins
                if (leftoverSilver <= windowSilver)
                {
                    stopReason = $"Within item window (<= {windowSilver} sp) after {attempts} attempts ✔";
                    return chosen;
                }

                var pick = pool[rng.Next(pool.Count)];
                var value = pick.Value; // treat as "sp"

                // Skip invalid/non-positive values
                if (value <= 0) continue;

                // Too expensive => try again
                if (value > leftoverSilver) continue;

                // Accept
                chosen.Add(pick);
                usedSilver += value;
                leftoverSilver -= value;
            }

            stopReason = $"Max attempts reached ({maxAttempts}). Returning best effort.";
            return chosen;
        }

        /// <summary>
        /// Applies loot onto an encounter, using base XP reward as currency (1 XP = 1 sp).
        /// Writes (Gold, Silver) where 1 gp = 10 sp, and fills Encounter.Loot list.
        /// Also appends loot debug info to Encounter.DebugLog.
        /// </summary>
        private void ApplyLootFromXpBudget(Encounter encounter)
        {
            // reset so regenerating doesn't stack
            encounter.Loot ??= new List<LootItem>();
            encounter.Loot.Clear();
            encounter.Gold = 0;
            encounter.Silver = 0;

            var lootMode = (encounter.LootMode ?? "No loot").Trim();

            // No loot
            if (lootMode.Equals("No loot", StringComparison.OrdinalIgnoreCase))
            {
                // keep DebugLog as-is
                return;
            }

            // Total silver budget is BASE XP reward (1 xp = 1 sp)
            var totalSilverBudget = Math.Max(0, encounter.TotalXpReward);

            // Gold only => all coins
            if (lootMode.Equals("Gold only", StringComparison.OrdinalIgnoreCase))
            {
                ConvertSilverToGoldSilver(totalSilverBudget, out var gp, out var sp);
                encounter.Gold = gp;
                encounter.Silver = sp;

                var dbg = new StringBuilder();
                dbg.AppendLine();
                dbg.AppendLine("=== LOOT (PRIO 2) ===");
                dbg.AppendLine("LootMode: Gold only");
                dbg.AppendLine("Model: 1 XP = 1 sp (simplified MVP)");
                dbg.AppendLine($"Total base XP reward: {encounter.TotalXpReward} => {totalSilverBudget} sp");
                dbg.AppendLine($"Coins: {encounter.Gold} gp {encounter.Silver} sp");
                encounter.DebugLog = (encounter.DebugLog ?? "") + dbg.ToString();
                return;
            }

            // Normal loot
            using var db = _factory.CreateDbContext();

            var lootPool = db.LootItems
                .AsNoTracking()
                .ToList();

            // No loot in DB => fallback coins
            if (lootPool.Count == 0)
            {
                ConvertSilverToGoldSilver(totalSilverBudget, out var gp, out var sp);
                encounter.Gold = gp;
                encounter.Silver = sp;

                var dbg = new StringBuilder();
                dbg.AppendLine();
                dbg.AppendLine("=== LOOT (PRIO 2) ===");
                dbg.AppendLine("LootMode: Normal loot");
                dbg.AppendLine("Model: 1 XP = 1 sp (simplified MVP)");
                dbg.AppendLine("Loot pool empty -> all coins.");
                dbg.AppendLine($"Total base XP reward: {encounter.TotalXpReward} => {totalSilverBudget} sp");
                dbg.AppendLine($"Coins: {encounter.Gold} gp {encounter.Silver} sp");
                encounter.DebugLog = (encounter.DebugLog ?? "") + dbg.ToString();
                return;
            }

            var rng = new Random();
            var itemPercent = RollItemPercent(rng);

            var itemsBudget = (int)Math.Round(totalSilverBudget * (itemPercent / 100.0));
            var coinsBudget = totalSilverBudget - itemsBudget;

            // Pick items; leftover spills to coins
            var items = PickLootItemsBySilverBudget(
                pool: lootPool,
                targetSilver: itemsBudget,
                windowSilver: ItemWindowSilver,
                out var usedSilver,
                out var leftoverSilver,
                out var itemStopReason);

            coinsBudget += leftoverSilver;

            ConvertSilverToGoldSilver(coinsBudget, out var gold, out var silver);

            encounter.Loot = items;
            encounter.Gold = gold;
            encounter.Silver = silver;

            // Append loot debug
            var sb = new StringBuilder();
            sb.AppendLine();
            sb.AppendLine("=== LOOT (PRIO 2) ===");
            sb.AppendLine("LootMode: Normal loot");
            sb.AppendLine("Model: 1 XP = 1 sp (simplified MVP)");
            sb.AppendLine($"Total base XP reward: {encounter.TotalXpReward} => Total silver budget: {totalSilverBudget} sp");
            sb.AppendLine($"MagicItemsAllowed: {encounter.MagicItemsAllowed} (not applied yet)");
            sb.AppendLine();
            sb.AppendLine($"Item share roll: {itemPercent}%");
            sb.AppendLine($"Items budget: {itemsBudget} sp");
            sb.AppendLine($"Items used: {usedSilver} sp");
            sb.AppendLine($"Items leftover -> coins: {leftoverSilver} sp");
            sb.AppendLine($"Item stop reason: {itemStopReason}");
            sb.AppendLine();
            sb.AppendLine($"Coins budget (after spill): {coinsBudget} sp => {encounter.Gold} gp {encounter.Silver} sp");
            sb.AppendLine();
            sb.AppendLine("=== LOOT ITEMS ===");

            if (items.Count == 0)
            {
                sb.AppendLine("(none)");
            }
            else
            {
                foreach (var it in items)
                    sb.AppendLine($"- {it.Name} ({it.Rarity}) Value {it.Value} sp");
            }

            encounter.DebugLog = (encounter.DebugLog ?? "") + sb.ToString();
        }

        // =========================================================
        // Monsters by budget (DB + loop) + applies loot at the end
        // =========================================================
        public Encounter CreateEncounterMonstersByBudget(
            int partySize,
            int partyLevel,
            string difficulty,
            string lootMode = "No loot",
            bool magicItemsAllowed = false)
        {
            var budget = GetXpBudget(partySize, partyLevel, difficulty);

            using var db = _factory.CreateDbContext();

            var pool = db.Monsters
                .AsNoTracking()
                .ToList();

            if (pool.Count == 0)
                throw new InvalidOperationException("No monsters found in database.");

            var selected = PickMonstersToMatchBudget(pool, budget, out var baseXp, out var adjustedXp, out var stopReason);

            var encounter = new Encounter
            {
                PartySize = partySize,
                PartyLevel = partyLevel,
                Difficulty = difficulty,
                LootMode = lootMode,
                MagicItemsAllowed = magicItemsAllowed,
                Monsters = selected,
                TotalXpReward = baseXp, // base XP reward
                Gold = 0,
                Silver = 0
            };

            encounter.DebugLog =
                BuildDebugHeader(partySize, partyLevel, difficulty, budget) +
                BuildDebugFooter(selected, baseXp, adjustedXp, stopReason);

            // Loot piggybacks on base XP reward + LootMode
            ApplyLootFromXpBudget(encounter);

            return encounter;
        }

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

                var newBase = baseXp + pick.XP;
                var newCount = chosen.Count + 1;
                var newAdjusted = CalculateAdjustedXp(newBase, newCount);

                // Bust max => reject
                if (newAdjusted > budget.MaxAdjustedXp)
                    continue;

                // Accept
                chosen.Add(pick);
                baseXp = newBase;
                adjustedXp = newAdjusted;

                // Best so far under max
                if (adjustedXp > bestAdjusted)
                {
                    bestAdjusted = adjustedXp;
                    bestBase = baseXp;
                    bestSoFar = new List<Monster>(chosen);
                }

                // Inside window => done
                if (adjustedXp >= budget.MinAdjustedXp && adjustedXp <= budget.MaxAdjustedXp)
                {
                    stopReason = $"Adjusted XP within window after {attempts} attempts ✔";
                    return chosen;
                }
            }

            // fallback
            baseXp = bestBase;
            adjustedXp = bestAdjusted;

            if (bestSoFar.Count > 0)
            {
                stopReason = $"Fallback: max attempts reached ({maxAttempts}). Returning best-so-far under Max.";
                return bestSoFar;
            }

            var single = new List<Monster> { pool[rng.Next(pool.Count)] };
            baseXp = single[0].XP;
            adjustedXp = CalculateAdjustedXp(baseXp, 1);
            stopReason = "Fallback: no valid combo found, returning 1 random monster.";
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
                Gold = 0,
                Silver = 0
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
                Silver = 0,
                TotalXpReward = 0
            };
        }
    }
}
