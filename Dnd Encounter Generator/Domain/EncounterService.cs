// File: Services/EncounterService.cs
// PRIO 3: Monster filters (env/type) + Loot restriction (MagicItemsAllowed => only Non-magical)
//
// CHANGE (UI polish):
// - Remove "=== FILTERS (PRIO 3) ===" from the output
// - Make RESULT come directly after XP BUDGET
// - Show MONSTERS first, then LOOT
// - Put the "explanation/breakdown" AFTER monsters+loot (moved from RESULT/LOOT sections)

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Dnd_Encounter_Generator.Data;
using Dnd_Encounter_Generator.Data.Entities;
using Dnd_Encounter_Generator.Data.Junctions;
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
        // DEBUG helpers (budget)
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

        // NEW: Monsters list first (clean)
        private static string BuildMonstersSection(List<Monster> chosen)
        {
            var sb = new StringBuilder();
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

            sb.AppendLine();
            return sb.ToString();
        }

        // NEW: Simple result section (comes right after budget)
        private string BuildResultSection(List<Monster> chosen, int baseXp, int adjustedXp)
        {
            var mult = GetMonsterCountMultiplier(chosen.Count);

            var sb = new StringBuilder();
            sb.AppendLine("=== RESULT ===");
            sb.AppendLine($"Monsters picked: {chosen.Count}");
            sb.AppendLine($"Base XP total (reward): {baseXp}");
            sb.AppendLine($"Adjusted XP total (difficulty): {adjustedXp}");
            sb.AppendLine($"Multiplier applied: x{mult:0.0}");
            sb.AppendLine();
            return sb.ToString();
        }

        // NEW: Put the "explanation/breakdown" LAST
        private static string BuildBreakdownSection(string stopReason)
        {
            var sb = new StringBuilder();
            sb.AppendLine("=== BREAKDOWN ===");
            sb.AppendLine(stopReason);
            sb.AppendLine();
            return sb.ToString();
        }

        // =========================================================
        // STEP 4/5/6: LOOT
        // Model: 1 XP = 1 sp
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

                if (leftoverSilver <= windowSilver)
                {
                    stopReason = $"Within item window (<= {windowSilver} sp) after {attempts} attempts ✔";
                    return chosen;
                }

                var pick = pool[rng.Next(pool.Count)];

                // FIX: LootItem.Value is treated as GOLD (gp) in your dataset/UI.
                // Budget is SILVER (sp) (1 XP = 1 sp). So convert gp -> sp when spending.
                var valueGp = pick.Value;
                var costSp = valueGp * 10;

                if (costSp <= 0) continue;
                if (costSp > leftoverSilver) continue;

                chosen.Add(pick);
                usedSilver += costSp;
                leftoverSilver -= costSp;
            }

            stopReason = $"Max attempts reached ({maxAttempts}). Returning best effort.";
            return chosen;
        }


        // CHANGED: return the explanation string instead of appending debug directly
        private string ApplyLootFromXpBudget(Encounter encounter)
        {
            // reset so regenerating doesn't stack
            encounter.Loot ??= new List<LootItem>();
            encounter.Loot.Clear();
            encounter.Gold = 0;
            encounter.Silver = 0;

            var lootMode = (encounter.LootMode ?? "No loot").Trim();

            if (lootMode.Equals("No loot", StringComparison.OrdinalIgnoreCase))
            {
                return "LootMode: No loot (skipped).";
            }

            var totalSilverBudget = Math.Max(0, encounter.TotalXpReward);

            if (lootMode.Equals("Gold only", StringComparison.OrdinalIgnoreCase))
            {
                ConvertSilverToGoldSilver(totalSilverBudget, out var gp, out var sp);
                encounter.Gold = gp;
                encounter.Silver = sp;

                var expl = new StringBuilder();
                expl.AppendLine("LootMode: Gold only");
                expl.AppendLine("Model: 1 XP = 1 sp (simplified MVP)");
                expl.AppendLine($"Total base XP reward: {encounter.TotalXpReward} => {totalSilverBudget} sp");
                expl.AppendLine($"Coins: {encounter.Gold} gp {encounter.Silver} sp");
                return expl.ToString().TrimEnd();
            }

            using var db = _factory.CreateDbContext();

            var lootPoolAll = db.LootItems
                .AsNoTracking()
                .ToList();

            var lootPool = lootPoolAll;
            var magicFilterApplied = false;

            if (!encounter.MagicItemsAllowed)
            {
                magicFilterApplied = true;
                lootPool = lootPool
                    .Where(l => string.Equals(l.Rarity, "Non-magical", StringComparison.OrdinalIgnoreCase))
                    .ToList();
            }

            if (lootPool.Count == 0)
            {
                ConvertSilverToGoldSilver(totalSilverBudget, out var gp, out var sp);
                encounter.Gold = gp;
                encounter.Silver = sp;

                var expl = new StringBuilder();
                expl.AppendLine("LootMode: Normal loot");
                expl.AppendLine("Model: 1 XP = 1 sp (simplified MVP)");
                expl.AppendLine($"MagicItemsAllowed: {encounter.MagicItemsAllowed}");

                if (magicFilterApplied)
                    expl.AppendLine("Loot pool empty after magic filter (only 'Non-magical' allowed) -> all coins.");
                else
                    expl.AppendLine("Loot pool empty -> all coins.");

                expl.AppendLine($"Total base XP reward: {encounter.TotalXpReward} => {totalSilverBudget} sp");
                expl.AppendLine($"Coins: {encounter.Gold} gp {encounter.Silver} sp");
                return expl.ToString().TrimEnd();
            }

            var rng = new Random();
            var itemPercent = RollItemPercent(rng);

            var itemsBudget = (int)Math.Round(totalSilverBudget * (itemPercent / 100.0));
            var coinsBudget = totalSilverBudget - itemsBudget;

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

            var expl2 = new StringBuilder();
            expl2.AppendLine("LootMode: Normal loot");
            expl2.AppendLine("Model: 1 XP = 1 sp (simplified MVP)");
            expl2.AppendLine($"Total base XP reward: {encounter.TotalXpReward} => Total silver budget: {totalSilverBudget} sp");
            expl2.AppendLine($"MagicItemsAllowed: {encounter.MagicItemsAllowed}");

            if (!encounter.MagicItemsAllowed)
                expl2.AppendLine("Rule applied: only items with Rarity = 'Non-magical'");

            expl2.AppendLine();
            expl2.AppendLine($"Item share roll: {itemPercent}%");
            expl2.AppendLine($"Items budget: {itemsBudget} sp");
            expl2.AppendLine($"Items used: {usedSilver} sp");
            expl2.AppendLine($"Items leftover -> coins: {leftoverSilver} sp");
            expl2.AppendLine($"Item stop reason: {itemStopReason}");
            expl2.AppendLine($"Coins budget (after spill): {coinsBudget} sp => {encounter.Gold} gp {encounter.Silver} sp");

            // tiny extra: show how many were available
            expl2.AppendLine();
            var poolInfo = magicFilterApplied
                            ? $"Loot pool size used: {lootPool.Count} (filtered from {lootPoolAll.Count})"
                            : $"Loot pool size used: {lootPool.Count} (from {lootPoolAll.Count})";

            expl2.AppendLine(poolInfo);


            return expl2.ToString().TrimEnd();
        }

        // NEW: Loot section (clean)
        private static string BuildLootSection(Encounter encounter)
        {
            var sb = new StringBuilder();
            sb.AppendLine("=== LOOT ===");
            sb.AppendLine($"LootMode: {encounter.LootMode}");
            sb.AppendLine($"Coins: {encounter.Gold} gp {encounter.Silver} sp");
            sb.AppendLine();

            sb.AppendLine("=== LOOT ITEMS ===");
            if (encounter.Loot == null || encounter.Loot.Count == 0)
            {
                sb.AppendLine("(none)");
            }
            else
            {
                foreach (var it in encounter.Loot)
                    sb.AppendLine($"- {it.Name} ({it.Rarity}) Value {it.Value} sp");
            }

            sb.AppendLine();
            return sb.ToString();
        }

        // =========================================================
        // PRIO 3 (Step C): Resolve selected tag NAMES -> TagIds
        // =========================================================
        private static List<int> ResolveEnvironmentTagIds(AppDbContext db, List<string> selectedEnvironmentNames)
        {
            if (selectedEnvironmentNames == null || selectedEnvironmentNames.Count == 0)
                return new List<int>();

            var normalized = selectedEnvironmentNames
                .Where(n => !string.IsNullOrWhiteSpace(n))
                .Select(n => n.Trim())
                .ToList();

            if (normalized.Count == 0)
                return new List<int>();

            return db.EnvironmentTags
                .AsNoTracking()
                .Where(t => normalized.Contains(t.Name))
                .Select(t => t.Id)
                .ToList();
        }

        private static List<int> ResolveMonsterTypeTagIds(AppDbContext db, List<string> selectedMonsterTypeNames)
        {
            if (selectedMonsterTypeNames == null || selectedMonsterTypeNames.Count == 0)
                return new List<int>();

            var normalized = selectedMonsterTypeNames
                .Where(n => !string.IsNullOrWhiteSpace(n))
                .Select(n => n.Trim())
                .ToList();

            if (normalized.Count == 0)
                return new List<int>();

            return db.MonsterTypeTags
                .AsNoTracking()
                .Where(t => normalized.Contains(t.Name))
                .Select(t => t.Id)
                .ToList();
        }

        // =========================================================
        // Monsters by budget (DB + loop) + applies loot at the end
        // PRIO 3: now accepts selected tag names (from VM)
        // =========================================================
        public Encounter CreateEncounterMonstersByBudget(
            int partySize,
            int partyLevel,
            string difficulty,
            string lootMode = "No loot",
            bool magicItemsAllowed = false,
            List<string>? selectedEnvironmentNames = null,
            List<string>? selectedMonsterTypeNames = null)
        {
            var budget = GetXpBudget(partySize, partyLevel, difficulty);

            using var db = _factory.CreateDbContext();

            var pool = db.Monsters
                .AsNoTracking()
                .ToList();

            if (pool.Count == 0)
                throw new InvalidOperationException("No monsters found in database.");

            // STEP C: Resolve selected tag names -> TagIds
            var envNames = selectedEnvironmentNames ?? new List<string>();
            var typeNames = selectedMonsterTypeNames ?? new List<string>();

            var selectedEnvTagIds = ResolveEnvironmentTagIds(db, envNames);
            var selectedTypeTagIds = ResolveMonsterTypeTagIds(db, typeNames);

            // Preload junctions once
            var envJt = db.Set<MonsterEnvironmentJT>()
                .AsNoTracking()
                .ToList();

            var typeJt = db.Set<MonsterTypeJT>()
                .AsNoTracking()
                .ToList();

            // Early fail if impossible selection (we keep the fail, just without printing filters)
            var filterActive = envNames.Count > 0 || typeNames.Count > 0;
            var impossible =
                (envNames.Count == 0) ||
                (typeNames.Count == 0) ||
                (selectedEnvTagIds.Count == 0) ||
                (selectedTypeTagIds.Count == 0);

            if (filterActive && impossible)
            {
                var encounterFail = new Encounter
                {
                    PartySize = partySize,
                    PartyLevel = partyLevel,
                    Difficulty = difficulty,
                    LootMode = lootMode,
                    MagicItemsAllowed = magicItemsAllowed,
                    Monsters = new List<Monster>(),
                    TotalXpReward = 0,
                    Gold = 0,
                    Silver = 0
                };

                var sb = new StringBuilder();
                sb.Append(BuildDebugHeader(partySize, partyLevel, difficulty, budget));
                sb.AppendLine("=== RESULT ===");
                sb.AppendLine("ERROR: Selection impossible (you must select at least 1 Environment AND at least 1 Monster Type).");
                sb.AppendLine();
                encounterFail.DebugLog = sb.ToString();
                return encounterFail;
            }

            var selected = PickMonstersToMatchBudget(
                pool: pool,
                budget: budget,
                selectedEnvironmentTagIds: selectedEnvTagIds,
                selectedMonsterTypeTagIds: selectedTypeTagIds,
                envJt: envJt,
                typeJt: typeJt,
                out var baseXp,
                out var adjustedXp,
                out var stopReason);

            var encounter = new Encounter
            {
                PartySize = partySize,
                PartyLevel = partyLevel,
                Difficulty = difficulty,
                LootMode = lootMode,
                MagicItemsAllowed = magicItemsAllowed,
                Monsters = selected,
                TotalXpReward = baseXp,
                Gold = 0,
                Silver = 0
            };

            // Build output in the new order:
            // Budget -> Result -> Monsters -> Loot -> Breakdown (explanation)
            var sbOut = new StringBuilder();
            sbOut.Append(BuildDebugHeader(partySize, partyLevel, difficulty, budget));
            sbOut.Append(BuildResultSection(selected, baseXp, adjustedXp));
            sbOut.Append(BuildMonstersSection(selected));

            // Apply loot (mutates encounter) and get the explanation text
            var lootExplanation = ApplyLootFromXpBudget(encounter);

            // Loot summary
            sbOut.Append(BuildLootSection(encounter));

            // Explanation / breakdown LAST
            sbOut.Append(BuildBreakdownSection(stopReason));
            sbOut.AppendLine("=== LOOT BREAKDOWN ===");
            sbOut.AppendLine(lootExplanation);
            sbOut.AppendLine();

            encounter.DebugLog = sbOut.ToString();
            return encounter;
        }

        private static bool MatchesEnvAndTypeFilters(
            int monsterId,
            List<int> selectedEnvironmentTagIds,
            List<int> selectedMonsterTypeTagIds,
            List<MonsterEnvironmentJT> envJt,
            List<MonsterTypeJT> typeJt)
        {
            var hasEnv = envJt.Any(j =>
                j.MonsterId == monsterId &&
                selectedEnvironmentTagIds.Contains(j.EnvironmentTagId));

            if (!hasEnv) return false;

            var hasType = typeJt.Any(j =>
                j.MonsterId == monsterId &&
                selectedMonsterTypeTagIds.Contains(j.MonsterTypeTagId));

            return hasType;
        }

        private List<Monster> PickMonstersToMatchBudget(
            List<Monster> pool,
            XpBudget budget,
            List<int> selectedEnvironmentTagIds,
            List<int> selectedMonsterTypeTagIds,
            List<MonsterEnvironmentJT> envJt,
            List<MonsterTypeJT> typeJt,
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

            const int maxTagTries = 100;

            while (attempts < maxAttempts)
            {
                attempts++;

                Monster? pick = null;
                var tagTries = 0;

                while (tagTries < maxTagTries)
                {
                    tagTries++;
                    var candidate = pool[rng.Next(pool.Count)];

                    if (MatchesEnvAndTypeFilters(
                        monsterId: candidate.Id,
                        selectedEnvironmentTagIds: selectedEnvironmentTagIds,
                        selectedMonsterTypeTagIds: selectedMonsterTypeTagIds,
                        envJt: envJt,
                        typeJt: typeJt))
                    {
                        pick = candidate;
                        break;
                    }
                }

                if (pick == null)
                {
                    baseXp = bestBase;
                    adjustedXp = bestAdjusted;

                    if (bestSoFar.Count > 0)
                    {
                        stopReason = "ERROR: No matching monsters for chosen env/type (max tag tries reached). Returning best-so-far.";
                        return bestSoFar;
                    }

                    stopReason = "ERROR: No matching monsters for chosen env/type (max tag tries reached). No valid monster found.";
                    return new List<Monster>();
                }

                var newBase = baseXp + pick.XP;
                var newCount = chosen.Count + 1;
                var newAdjusted = CalculateAdjustedXp(newBase, newCount);

                if (newAdjusted > budget.MaxAdjustedXp)
                    continue;

                chosen.Add(pick);
                baseXp = newBase;
                adjustedXp = newAdjusted;

                if (adjustedXp > bestAdjusted)
                {
                    bestAdjusted = adjustedXp;
                    bestBase = baseXp;
                    bestSoFar = new List<Monster>(chosen);
                }

                if (adjustedXp >= budget.MinAdjustedXp && adjustedXp <= budget.MaxAdjustedXp)
                {
                    stopReason = $"Adjusted XP within window after {attempts} attempts ✔";
                    return chosen;
                }
            }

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
