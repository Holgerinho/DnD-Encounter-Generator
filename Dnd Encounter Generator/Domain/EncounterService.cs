// File: Services/EncounterService.cs
// PRIO 3: Monster filters (env/type) + Loot restriction (MagicItemsAllowed => only Non-magical)
// This version is your file with ONLY safe MVP fixes applied:
// - Loot debug now says the truth (magic filter applied)
// - Loot empty fallback message distinguishes "DB empty" vs "empty after magic filter"
// - maxTagTries set back to 100 (per your spec) (you can keep 200 if you want, but 100 was the requirement)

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
        // STEP 4/5/6: LOOT
        // Model: 1 XP = 1 sp
        // - Gold only  => all coins
        // - Normal loot => random 50..100% items, rest coins
        // PRIO 3: If MagicItemsAllowed == false => only pick items where Rarity == "Non-magical"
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
                var value = pick.Value; // treat as "sp"

                if (value <= 0) continue;
                if (value > leftoverSilver) continue;

                chosen.Add(pick);
                usedSilver += value;
                leftoverSilver -= value;
            }

            stopReason = $"Max attempts reached ({maxAttempts}). Returning best effort.";
            return chosen;
        }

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
                return;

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
                dbg.AppendLine("=== LOOT (PRIO 3) ===");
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

            // PRIO 3: magic restriction => only Non-magical items
            var magicFilterApplied = false;
            if (!encounter.MagicItemsAllowed)
            {
                magicFilterApplied = true;
                lootPool = lootPool
                    .Where(l => string.Equals(l.Rarity, "Non-magical", StringComparison.OrdinalIgnoreCase))
                    .ToList();
            }

            // Empty pool => fallback coins (also covers "empty after magic filter")
            if (lootPool.Count == 0)
            {
                ConvertSilverToGoldSilver(totalSilverBudget, out var gp, out var sp);
                encounter.Gold = gp;
                encounter.Silver = sp;

                var dbg = new StringBuilder();
                dbg.AppendLine();
                dbg.AppendLine("=== LOOT (PRIO 3) ===");
                dbg.AppendLine("LootMode: Normal loot");
                dbg.AppendLine("Model: 1 XP = 1 sp (simplified MVP)");
                dbg.AppendLine($"MagicItemsAllowed: {encounter.MagicItemsAllowed}");

                if (magicFilterApplied)
                    dbg.AppendLine("Loot pool empty after magic filter (only 'Non-magical' allowed) -> all coins.");
                else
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
            sb.AppendLine("=== LOOT (PRIO 3) ===");
            sb.AppendLine("LootMode: Normal loot");
            sb.AppendLine("Model: 1 XP = 1 sp (simplified MVP)");
            sb.AppendLine($"Total base XP reward: {encounter.TotalXpReward} => Total silver budget: {totalSilverBudget} sp");
            sb.AppendLine($"MagicItemsAllowed: {encounter.MagicItemsAllowed}");

            if (!encounter.MagicItemsAllowed)
                sb.AppendLine("Rule applied: only items with Rarity = 'Non-magical'");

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

            // Preload junctions once (cheap + avoids spamming DB inside loop)
            var envJt = db.Set<MonsterEnvironmentJT>()
                .AsNoTracking()
                .ToList();

            var typeJt = db.Set<MonsterTypeJT>()
                .AsNoTracking()
                .ToList();

            // Early fail if user picked nothing (or names don't exist in DB)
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
                sb.AppendLine("=== FILTERS (PRIO 3) ===");
                sb.AppendLine($"Selected Environments (names): {(envNames.Count == 0 ? "(none)" : string.Join(", ", envNames))}");
                sb.AppendLine($"Selected Types (names): {(typeNames.Count == 0 ? "(none)" : string.Join(", ", typeNames))}");
                sb.AppendLine($"Resolved EnvironmentTagIds: {(selectedEnvTagIds.Count == 0 ? "(none)" : string.Join(", ", selectedEnvTagIds))}");
                sb.AppendLine($"Resolved MonsterTypeTagIds: {(selectedTypeTagIds.Count == 0 ? "(none)" : string.Join(", ", selectedTypeTagIds))}");
                sb.AppendLine();
                sb.AppendLine("ERROR: NO MATCHING PARAMETERS (env/type filters) - selection impossible.");
                sb.AppendLine();
                sb.AppendLine("Tip: You must select at least 1 Environment AND at least 1 Monster Type.");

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

            var dbgHeader = new StringBuilder();
            dbgHeader.Append(BuildDebugHeader(partySize, partyLevel, difficulty, budget));
            dbgHeader.AppendLine("=== FILTERS (PRIO 3) ===");
            dbgHeader.AppendLine($"Selected Environments (names): {(envNames.Count == 0 ? "(none)" : string.Join(", ", envNames))}");
            dbgHeader.AppendLine($"Selected Types (names): {(typeNames.Count == 0 ? "(none)" : string.Join(", ", typeNames))}");
            dbgHeader.AppendLine($"Resolved EnvironmentTagIds: {(selectedEnvTagIds.Count == 0 ? "(none)" : string.Join(", ", selectedEnvTagIds))}");
            dbgHeader.AppendLine($"Resolved MonsterTypeTagIds: {(selectedTypeTagIds.Count == 0 ? "(none)" : string.Join(", ", selectedTypeTagIds))}");
            dbgHeader.AppendLine();

            encounter.DebugLog =
                dbgHeader.ToString() +
                BuildDebugFooter(selected, baseXp, adjustedXp, stopReason);

            ApplyLootFromXpBudget(encounter);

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

            // Spec said 100 tries. Keeping 100 for MVP consistency.
            const int maxTagTries = 100;

            while (attempts < maxAttempts)
            {
                attempts++;

                // reroll until tag-valid (max 100 tries)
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
                        stopReason = "ERROR: NO MATCHING PARAMETERS (env/type filters) - max tag tries reached. Returning best-so-far.";
                        return bestSoFar;
                    }

                    stopReason = "ERROR: NO MATCHING PARAMETERS (env/type filters) - max tag tries reached. No valid monster found.";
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
